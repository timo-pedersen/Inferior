using System.Text;
using System.Text.Json;
using Inferior.Core.Math;
using Inferior.Game.Mcp;
using Inferior.Game.Ships;
using Inferior.Gameplay;
using Microsoft.AspNetCore.Http;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Xunit;

namespace Inferior.Game.Test;

public sealed class McpTests
{
    private static readonly PlayerInput Forward = PlayerInput.Zero with { ThrustForward = .5 };

    [Fact]
    public void RemoteInputRequiresEligibleNormalFlightAndExpiresEvenWithoutRendering()
    {
        var pilot = new McpPilotInput();
        Assert.Null(pilot.Request(Forward, 2000));
        Assert.Equal(PlayerInput.Zero, pilot.Select(PlayerInput.Zero, allowed: true));
        Assert.NotNull(pilot.Request(Forward, 2000));

        PlayerInput lease = pilot.Select(PlayerInput.Zero, allowed: true);
        Assert.Equal(.5, lease.ThrustForward);
        Assert.NotEqual(long.MaxValue, lease.ExpiresAtTimestamp);
        Assert.Same(lease, lease.AtTimestamp(lease.ExpiresAtTimestamp - 1));
        Assert.Same(PlayerInput.Zero, lease.AtTimestamp(lease.ExpiresAtTimestamp));
        Assert.Same(PlayerInput.Zero, PlayerInput.Zero.AtTimestamp(lease.ExpiresAtTimestamp));
    }

    [Fact]
    public void HumanInputAndLeavingFlightCancelRatherThanPauseRemoteLease()
    {
        var pilot = new McpPilotInput();
        pilot.Select(PlayerInput.Zero, allowed: true);
        var firstLease = Assert.IsType<PlayerInput>(pilot.Request(Forward, 2000));
        PlayerInput manual = PlayerInput.Zero with { YawInput = 1 };
        Assert.Same(manual, pilot.Select(manual, allowed: true));
        Assert.Same(PlayerInput.Zero, firstLease.AtTimestamp(firstLease.ExpiresAtTimestamp - 1));
        Assert.False(pilot.Available);
        Assert.Equal(PlayerInput.Zero, pilot.Select(PlayerInput.Zero, allowed: true));
        Assert.NotNull(pilot.Request(Forward, 2000));
        Assert.Equal(PlayerInput.Zero, pilot.Select(PlayerInput.Zero, allowed: false));
        Assert.Null(pilot.Request(Forward, 2000));
        Assert.Equal(PlayerInput.Zero, pilot.Select(PlayerInput.Zero, allowed: true));
        Assert.NotNull(pilot.Request(Forward, 2000));
        pilot.Release();
        Assert.Equal(PlayerInput.Zero, pilot.Select(PlayerInput.Zero, allowed: true));
        pilot.Suspend();
        Assert.False(pilot.Available);
    }

    [Fact]
    public void RemoteInputRejectsInvalidAxesAndDurationAndCannotTriggerToggles()
    {
        var pilot = new McpPilotInput();
        pilot.Select(PlayerInput.Zero, allowed: true);
        Assert.Throws<ArgumentException>(() => pilot.Request(Forward with { RollInput = double.NaN }, 500));
        Assert.Throws<ArgumentException>(() => pilot.Request(Forward with { RollInput = 1.01 }, 500));
        Assert.Throws<ArgumentOutOfRangeException>(() => pilot.Request(Forward, 2001));
        Assert.NotNull(pilot.Request(Forward with { XStopToggle = true, JumpRequested = true, XStopRequested = true,
            FlightAssistToggle = true, GearUp = true, FlightAssistRequested = true, NewtonianGearRequested = 1 }, 2000));
        var input = pilot.Select(PlayerInput.Zero, allowed: true);
        Assert.False(input.XStopToggle);
        Assert.False(input.JumpRequested);
        Assert.Null(input.XStopRequested);
        Assert.False(input.FlightAssistToggle);
        Assert.False(input.GearUp);
        Assert.Null(input.FlightAssistRequested);
        Assert.Null(input.NewtonianGearRequested);
    }

    [Fact]
    public async Task LegacyHandshakeAndToolDiscoveryReturnMcpJson()
    {
        using var server = new InferiorMcpServer(new McpGameBridge(new SpaceSimulation()));
        var init = await Send(server, """
            {"jsonrpc":"2.0","id":"init","method":"initialize","params":{"protocolVersion":"2025-06-18"}}
            """);
        Assert.Equal("init", init.GetProperty("id").GetString());
        Assert.Equal("2025-06-18", init.GetProperty("result").GetProperty("protocolVersion").GetString());
        var list = await Send(server, """{"jsonrpc":"2.0","id":2,"method":"tools/list"}""");
        var names = list.GetProperty("result").GetProperty("tools").EnumerateArray()
            .Select(tool => tool.GetProperty("name").GetString()).ToArray();
        Assert.Contains("get_screenshot", names);
        Assert.Contains("set_flight_controls", names);
        Assert.Contains("set_x_stop", names);
        Assert.Contains("set_flight_assist", names);
        Assert.Contains("set_gear", names);
        Assert.Contains("show_message", names);
        Assert.Contains("get_messages", names);
        Assert.Equal(11, names.Length);
    }

    [Fact]
    public async Task ToolCallsValidateArgumentsAndReportUnavailableState()
    {
        var bridge = new McpGameBridge(new SpaceSimulation());
        using var server = new InferiorMcpServer(bridge);
        var missing = await Send(server, """{"jsonrpc":"2.0","id":1,"method":"tools/call","params":{"name":"get_ship_state"}}""");
        Assert.True(missing.GetProperty("result").GetProperty("isError").GetBoolean());
        bridge.Pilot.Select(PlayerInput.Zero, true);
        var invalid = await Send(server, """{"jsonrpc":"2.0","id":2,"method":"tools/call","params":{"name":"set_flight_controls","arguments":{"forward":2,"durationMs":500}}}""");
        Assert.True(invalid.GetProperty("result").GetProperty("isError").GetBoolean());
        Assert.Equal(PlayerInput.Zero, bridge.Pilot.Select(PlayerInput.Zero, true));
        var noShip = await Send(server, """{"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"set_flight_controls","arguments":{"forward":0.5,"durationMs":2000}}}""");
        Assert.True(noShip.GetProperty("result").GetProperty("isError").GetBoolean());
        var invalidStop = await Send(server, """{"jsonrpc":"2.0","id":4,"method":"tools/call","params":{"name":"set_x_stop","arguments":{"enabled":"true"}}}""");
        Assert.True(invalidStop.GetProperty("result").GetProperty("isError").GetBoolean());
        var invalidAssist = await Send(server, """{"jsonrpc":"2.0","id":5,"method":"tools/call","params":{"name":"set_flight_assist","arguments":{"enabled":1}}}""");
        Assert.True(invalidAssist.GetProperty("result").GetProperty("isError").GetBoolean());
        var invalidGear = await Send(server, """{"jsonrpc":"2.0","id":6,"method":"tools/call","params":{"name":"set_gear","arguments":{"gear":-1}}}""");
        Assert.True(invalidGear.GetProperty("result").GetProperty("isError").GetBoolean());
    }

    [Fact]
    public async Task ShipToolReturnsPublishedDoublePrecisionStateAndPilotUsesNormalPhysics()
    {
        var simulation = new SpaceSimulation();
        var ship = ShipBuilder.NewShip("type-1")
            .WithPosition(new DVec3(50_000_000_000.125, 0, 0))
            .WithOrientation(Quaternion.Identity)
            .WithDefaultStartingComponents().Build();
        simulation.SetShip(ship);
        simulation.DebugTickPhysics(PlayerInput.Zero, 1.0 / 60.0);
        var bridge = new McpGameBridge(simulation);
        using var server = new InferiorMcpServer(bridge);

        bridge.Pilot.Select(PlayerInput.Zero, true);
        Assert.NotNull(bridge.Pilot.Request(Forward, 2000));
        simulation.DebugTickPhysics(bridge.Pilot.Select(PlayerInput.Zero, true), 1.0 / 60.0);
        var snapshot = simulation.ShipState!;
        Assert.True(snapshot.Velocity.Z < 0); // forward is local -Z

        // Even if the live ship changes, the tool must see the published generation.
        ship.Position = DVec3.Zero;
        var response = await Send(server, """{"jsonrpc":"2.0","id":1,"method":"tools/call","params":{"name":"get_ship_state"}}""");
        using var content = JsonDocument.Parse(response.GetProperty("result").GetProperty("content")[0].GetProperty("text").GetString()!);
        var result = content.RootElement;
        Assert.Equal(snapshot.TickSequence, result.GetProperty("tickSequence").GetInt64());
        Assert.Equal(snapshot.Position.X, result.GetProperty("positionMeters")[0].GetDouble());
        Assert.Equal(snapshot.Velocity.Z, result.GetProperty("simulationVelocityMetersPerSecond")[2].GetDouble());
    }

    [Fact]
    public async Task PulseToolWaitsForCompletedSimulationReceiptAndReturnsAppliedTicks()
    {
        var simulation = CreateFlightSimulation();
        var bridge = new McpGameBridge(simulation);
        using var server = new InferiorMcpServer(bridge);
        bridge.Pilot.Select(PlayerInput.Zero, true);
        var pending = Send(server, """{"jsonrpc":"2.0","id":1,"method":"tools/call","params":{"name":"set_flight_controls","arguments":{"forward":0.5,"durationMs":200}}}""");
        Assert.False(pending.IsCompleted);
        simulation.DebugTickPhysics(bridge.Pilot.Select(PlayerInput.Zero, true), 1.0 / 60.0);
        Assert.True(simulation.ShipState!.RemotePilot!.Active);
        Assert.False(pending.IsCompleted);

        var result = ToolData(await DriveUntilFinished(pending, bridge, simulation));
        Assert.Equal("completed", result.GetProperty("status").GetString());
        Assert.True(result.GetProperty("appliedTicks").GetInt32() > 0);
        Assert.True(result.GetProperty("lastAppliedTick").GetInt64() < result.GetProperty("afterCompletion").GetProperty("tickSequence").GetInt64());
        Assert.False(simulation.ShipState!.RemotePilot!.Active);
    }

    [Fact]
    public async Task ReleaseBeforeApplicationIsNotReportedAsAnExecutedPulse()
    {
        var simulation = CreateFlightSimulation();
        var bridge = new McpGameBridge(simulation);
        using var server = new InferiorMcpServer(bridge);
        bridge.Pilot.Select(PlayerInput.Zero, true);
        var pending = Send(server, """{"jsonrpc":"2.0","id":1,"method":"tools/call","params":{"name":"set_flight_controls","arguments":{"forward":0.5,"durationMs":2000}}}""");
        bridge.Pilot.Release();
        var result = ToolData(await DriveUntilFinished(pending, bridge, simulation));
        Assert.Equal("not_applied", result.GetProperty("status").GetString());
        Assert.Equal(0, result.GetProperty("appliedTicks").GetInt32());

        var second = Send(server, """{"jsonrpc":"2.0","id":2,"method":"tools/call","params":{"name":"set_flight_controls","arguments":{"forward":0.5,"durationMs":2000}}}""");
        simulation.DebugTickPhysics(bridge.Pilot.Select(PlayerInput.Zero, true), 1.0 / 60.0);
        bridge.Pilot.Release();
        var interrupted = ToolData(await DriveUntilFinished(second, bridge, simulation));
        Assert.Equal("interrupted", interrupted.GetProperty("status").GetString());
        Assert.True(interrupted.GetProperty("appliedTicks").GetInt32() > 0);
    }

    [Fact]
    public async Task XStopToolEnablesIdempotentlyAndDisablesExistingSimulationBrake()
    {
        var simulation = CreateFlightSimulation();
        var bridge = new McpGameBridge(simulation);
        using var server = new InferiorMcpServer(bridge);
        bridge.Pilot.Select(PlayerInput.Zero, true);

        foreach (bool enabled in new[] { true, true, false })
        {
            var request = JsonSerializer.Serialize(new { jsonrpc = "2.0", id = 1, method = "tools/call",
                @params = new { name = "set_x_stop", arguments = new { enabled } } });
            var pending = Send(server, request);
            var data = ToolData(await DriveUntilFinished(pending, bridge, simulation));
            Assert.Equal("completed", data.GetProperty("status").GetString());
            Assert.Equal(enabled, data.GetProperty("afterCompletion").GetProperty("xStopActive").GetBoolean());
            Assert.Equal(enabled, simulation.ShipState!.XStopActive);
        }
    }

    [Fact]
    public async Task AssistAndGearToolsSetAbsoluteStatesAndReturnObservedResult()
    {
        var simulation = CreateFlightSimulation();
        var bridge = new McpGameBridge(simulation);
        using var server = new InferiorMcpServer(bridge);
        bridge.Pilot.Select(PlayerInput.Zero, true);
        foreach (bool enabled in new[] { false, false, true })
        {
            var request = JsonSerializer.Serialize(new { jsonrpc = "2.0", id = 1, method = "tools/call",
                @params = new { name = "set_flight_assist", arguments = new { enabled } } });
            var result = ToolData(await DriveUntilFinished(Send(server, request), bridge, simulation));
            Assert.Equal("completed", result.GetProperty("status").GetString());
            Assert.Equal(enabled, result.GetProperty("afterCompletion").GetProperty("flightAssistOn").GetBoolean());
        }

        int maxGear = simulation.ShipState!.NewtonianGearCount - 1;
        Assert.True(maxGear > 0);
        foreach (int gear in new[] { 1, 1, int.MaxValue, 0 })
        {
            var request = JsonSerializer.Serialize(new { jsonrpc = "2.0", id = 1, method = "tools/call",
                @params = new { name = "set_gear", arguments = new { gear } } });
            var result = ToolData(await DriveUntilFinished(Send(server, request), bridge, simulation));
            var after = result.GetProperty("afterCompletion");
            Assert.Equal("completed", result.GetProperty("status").GetString());
            Assert.Equal(Math.Min(gear, maxGear), after.GetProperty("newtonianGear").GetInt32());
            Assert.Equal(maxGear, after.GetProperty("maxNewtonianGear").GetInt32());
            Assert.True(after.GetProperty("gearCeilingMs").GetDouble() > 0);
        }
    }

    [Fact]
    public async Task MessagesReachOverlayAndPlayerInboxWithoutConsumingReads()
    {
        var bridge = new McpGameBridge(new SpaceSimulation());
        using var server = new InferiorMcpServer(bridge);
        var result = ToolData(await Send(server, """{"jsonrpc":"2.0","id":1,"method":"tools/call","params":{"name":"show_message","arguments":{"message":"Turning left."}}}"""));
        Assert.True(result.GetProperty("accepted").GetBoolean());
        Assert.Equal("Turning left.", bridge.Messages.GetView().AgentMessage);
        var invalid = await Send(server, """{"jsonrpc":"2.0","id":2,"method":"tools/call","params":{"name":"show_message","arguments":{"message":" "}}}""");
        Assert.True(invalid.GetProperty("result").GetProperty("isError").GetBoolean());
        var overlay = new McpOverlay(bridge.Messages);
        Assert.True(overlay.UpdateInput(new KeyboardState(Keys.LeftControl, Keys.Enter), true));
        Assert.True(overlay.TryType('H'));
        Assert.True(overlay.TryType('i'));
        Assert.True(overlay.UpdateInput(new KeyboardState(), true));
        Assert.True(overlay.UpdateInput(new KeyboardState(Keys.Enter), true));
        Assert.True(overlay.UpdateInput(new KeyboardState(Keys.Enter), true));
        Assert.True(overlay.UpdateInput(new KeyboardState(), true));
        Assert.False(overlay.UpdateInput(new KeyboardState(), true));
        Assert.False(overlay.TryType('x'));
        const string query = """{"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"get_messages","arguments":{"afterId":0}}}""";
        foreach (int _ in Enumerable.Range(0, 2))
        {
            var inbox = ToolData(await Send(server, query));
            Assert.Equal("Hi", inbox.GetProperty("messages")[0].GetProperty("text").GetString());
            Assert.Equal(1, inbox.GetProperty("latestId").GetInt64());
        }
        for (int i = 0; i < McpMessages.HistoryLimit; i++) bridge.Messages.PostPlayerMessage("Next");
        var retained = bridge.Messages.ReadPlayerMessages(0);
        Assert.True(retained.MissedMessages);
        Assert.Equal(McpMessages.HistoryLimit, retained.Messages.Length);
        Assert.Empty(bridge.Messages.ReadPlayerMessages(retained.LatestId).Messages);
    }

    private static SpaceSimulation CreateFlightSimulation()
    {
        var simulation = new SpaceSimulation();
        simulation.SetShip(ShipBuilder.NewShip("type-1")
            .WithPosition(DVec3.Zero).WithOrientation(Quaternion.Identity)
            .WithDefaultStartingComponents().Build());
        simulation.DebugTickPhysics(PlayerInput.Zero, 1.0 / 60.0);
        return simulation;
    }

    private static async Task<JsonElement> DriveUntilFinished(Task<JsonElement> pending, McpGameBridge bridge, SpaceSimulation simulation)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(4));
        while (!pending.IsCompleted)
        {
            simulation.DebugTickPhysics(bridge.Pilot.Select(PlayerInput.Zero, true), 1.0 / 60.0);
            await Task.Delay(10, timeout.Token);
        }
        return await pending;
    }

    private static JsonElement ToolData(JsonElement response)
    {
        var result = response.GetProperty("result");
        Assert.False(result.GetProperty("isError").GetBoolean());
        using var doc = JsonDocument.Parse(result.GetProperty("content")[0].GetProperty("text").GetString()!);
        return doc.RootElement.Clone();
    }

    [Fact]
    public async Task ScreenshotRequestIsSingleSlotAndCancellationReleasesIt()
    {
        var bridge = new McpGameBridge(new SpaceSimulation());
        using var cancel = new CancellationTokenSource();
        var first = bridge.RequestScreenshotAsync(cancel.Token);
        await Assert.ThrowsAsync<InvalidOperationException>(() => bridge.RequestScreenshotAsync(CancellationToken.None));
        cancel.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => first);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => bridge.RequestScreenshotAsync(cancel.Token));
    }

    [Fact]
    public async Task HttpRejectsWrongOriginAndHostAndAcknowledgesNotifications()
    {
        using var server = new InferiorMcpServer(new McpGameBridge(new SpaceSimulation()));
        var invalidHost = Http("evil.example:8765", "", "{}");
        await server.HandleHttpAsync(invalidHost);
        Assert.Equal(403, invalidHost.Response.StatusCode);
        var invalidOrigin = Http("127.0.0.1:8765", "https://evil.example", "{}");
        await server.HandleHttpAsync(invalidOrigin);
        Assert.Equal(403, invalidOrigin.Response.StatusCode);
        var invalidRemote = Http("127.0.0.1:8765", "", "{}");
        invalidRemote.Connection.RemoteIpAddress = System.Net.IPAddress.Parse("192.0.2.1");
        await server.HandleHttpAsync(invalidRemote);
        Assert.Equal(403, invalidRemote.Response.StatusCode);
        var notification = Http("127.0.0.1:8765", "", """{"jsonrpc":"2.0","method":"notifications/initialized"}""");
        await server.HandleHttpAsync(notification);
        Assert.Equal(202, notification.Response.StatusCode);
        var ping = Http("127.0.0.1:8765", "", """{"jsonrpc":"2.0","id":42,"method":"ping"}""");
        await server.HandleHttpAsync(ping);
        Assert.Equal(200, ping.Response.StatusCode);
        ping.Response.Body.Position = 0;
        using var response = await JsonDocument.ParseAsync(ping.Response.Body);
        Assert.Equal(42, response.RootElement.GetProperty("id").GetInt32());

        var probe = Http("127.0.0.1:8765", "", """{"jsonrpc":"2.0","id":"probe","method":"server/discover"}""");
        probe.Request.Headers["MCP-Protocol-Version"] = "2026-07-28";
        await server.HandleHttpAsync(probe);
        Assert.Equal(200, probe.Response.StatusCode);
        probe.Response.Body.Position = 0;
        using var rejectedProbe = await JsonDocument.ParseAsync(probe.Response.Body);
        Assert.Equal(-32601, rejectedProbe.RootElement.GetProperty("error").GetProperty("code").GetInt32());
    }

    private static async Task<JsonElement> Send(InferiorMcpServer server, string json)
    {
        using var document = JsonDocument.Parse(json);
        return JsonSerializer.SerializeToElement(await server.HandleAsync(document.RootElement));
    }

    private static DefaultHttpContext Http(string host, string origin, string json)
    {
        var http = new DefaultHttpContext();
        http.Connection.RemoteIpAddress = System.Net.IPAddress.Loopback;
        http.Request.Host = new HostString(host);
        http.Request.Headers.Origin = origin;
        http.Request.Method = HttpMethods.Post;
        http.Request.ContentType = "application/json";
        http.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(json));
        http.Response.Body = new MemoryStream();
        return http;
    }
}
