using System.Net;
using System.Text.Json;
using Inferior.Gameplay;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Inferior.Game.Mcp;

/// <summary>Opt-in local developer endpoint, using the stateless, JSON-response subset
/// of MCP Streamable HTTP (2025 handshake revisions). Keep protocol code confined here.</summary>
internal sealed class InferiorMcpServer(McpGameBridge bridge) : IDisposable
{
    public const int Port = 8765;
    public const string Url = "http://127.0.0.1:8765/mcp";
    private const string PreferredVersion = "2025-11-25";
    private static readonly string[] Versions = [PreferredVersion, "2025-06-18", "2025-03-26"];
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private WebApplication? _application;

    private static readonly object EmptySchema = new { type = "object", properties = new { }, additionalProperties = false };
    private static readonly object Axis = new { type = "number", minimum = -1, maximum = 1, @default = 0 };
    private static readonly object[] Tools =
    [
        Tool("get_ship_state", "Developer diagnostic: coherent ship pose, velocity, flight mode, reference frame and nearest station proximity at the same completed tick. SI units; vectors are XYZ in galaxy axes.", EmptySchema, true),
        Tool("get_world_objects", "Developer diagnostic: up to 32 nearest simulation-owned free objects from one coherent frame (excludes orbital stations and planets).", EmptySchema, true),
        Tool("get_station_proximity", "Developer diagnostic: closest station from one completed simulation generation, with coherent ship position, timestamp, direction, surface distance and LKM zone.", EmptySchema, true),
        Tool("get_screenshot", "Return the next rendered game frame as a PNG image. No disk or clipboard writes.", EmptySchema, true),
        Tool("set_flight_controls", "Execute a short continuous pilot input pulse during normal Newtonian system flight. Positive forward/right/up thrust, pitch up, yaw left, positive roll commands rotation about ship-local negative Z. All axes normalized [-1,1], default zero. Waits for simulation confirmation that the pulse ended, with applied tick count, before/after state and station-relative displacement when available. Human input cancels it. Check status and appliedTicks; applied input does not guarantee motion.", new
        {
            type = "object",
            properties = new
            {
                forward = Axis, lateral = Axis, vertical = Axis, pitch = Axis, yaw = Axis, roll = Axis,
                durationMs = new { type = "integer", minimum = 50, maximum = 2000 }
            },
            required = new[] { "durationMs" }, additionalProperties = false
        }, false),
        Tool("set_x_stop", "Enable or disable the existing X-Stop brake/hold against the ship's current moving reference frame in normal Newtonian flight. Idempotent. Waits for simulation confirmation that the request ended, not for the ship to finish braking; check afterCompletion.xStopActive and relativeSpeedMs. Any thrust overrides X-Stop as usual.", new
        {
            type = "object",
            properties = new { enabled = new { type = "boolean" } },
            required = new[] { "enabled" }, additionalProperties = false
        }, false),
        Tool("set_flight_assist", "Set the existing flight assist on or off in normal Newtonian flight. Idempotent. OFF disables translational damping, not the current assisted rotation rate controller. Check afterCompletion.flightAssistOn.", new
        {
            type = "object", properties = new { enabled = new { type = "boolean" } },
            required = new[] { "enabled" }, additionalProperties = false
        }, false),
        Tool("set_gear", "Select an absolute zero-based Newtonian gear (0 is lowest, HUD H01). The simulation clamps to installed-engine and LKM limits. Check afterCompletion.newtonianGear, maxNewtonianGear and gearCeilingMs; changing gear does not set velocity.", new
        {
            type = "object", properties = new { gear = new { type = "integer", minimum = 0, maximum = int.MaxValue } },
            required = new[] { "gear" }, additionalProperties = false
        }, false),
        Tool("show_message", "Display a short message to the human in the MCP developer overlay. The latest message persists until replaced. Identify intentions and findings, not fictitious instrument readings.", new
        {
            type = "object", properties = new { message = new { type = "string", minLength = 1, maxLength = McpMessages.MaxLength } },
            required = new[] { "message" }, additionalProperties = false
        }, false),
        Tool("get_messages", "Poll human messages typed in the MCP overlay. Pass the latest processed message ID as afterId (default 0); reads do not consume messages. Bounded history; missedMessages indicates older entries were evicted.", new
        {
            type = "object", properties = new { afterId = new { type = "integer", minimum = 0, @default = 0 } },
            additionalProperties = false
        }, true),
        Tool("release_flight_controls", "Cancel remote pilot input. Does not stop the ship's existing velocity.", EmptySchema, false)
    ];

    private static object Tool(string name, string description, object inputSchema, bool readOnly)
        => new { name, description, inputSchema, annotations = new { readOnlyHint = readOnly, openWorldHint = false } };

    public void Start()
    {
        var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions { Args = [] });
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(options =>
        {
            options.Listen(IPAddress.Loopback, Port);
            options.Limits.MaxRequestBodySize = 64 * 1024;
            options.Limits.MaxConcurrentConnections = 16;
        });
        var app = builder.Build();
        app.Map("/mcp", HandleHttpAsync);
        try
        {
            app.StartAsync().GetAwaiter().GetResult();
            _application = app;
        }
        catch
        {
            app.DisposeAsync().AsTask().GetAwaiter().GetResult();
            throw;
        }
    }

    public void Dispose()
    {
        bridge.Shutdown();
        if (_application is not { } app) return;
        _application = null;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(2));
        try { app.StopAsync(timeout.Token).GetAwaiter().GetResult(); }
        catch (OperationCanceledException) when (timeout.IsCancellationRequested) { }
        finally { app.DisposeAsync().AsTask().GetAwaiter().GetResult(); }
    }

    internal async Task HandleHttpAsync(HttpContext context)
    {
        var request = context.Request;
        // No browser-origin access, no DNS rebinding via a hostile Host, no LAN binding.
        // This is intentionally a trusted-local-process endpoint, not an authenticated service.
        if (context.Connection.RemoteIpAddress is not { } remoteIp || !IPAddress.IsLoopback(remoteIp) ||
            !IsAllowedRequest(request.Host.Value, request.Headers.Origin.ToString()))
        {
            context.Response.StatusCode = 403;
            return;
        }
        if (!HttpMethods.IsPost(request.Method))
        {
            context.Response.StatusCode = 405; // No optional standalone SSE stream or session deletion.
            context.Response.Headers.Allow = "POST";
            return;
        }
        if (!request.HasJsonContentType())
        {
            context.Response.StatusCode = 415;
            return;
        }
        string version = request.Headers["MCP-Protocol-Version"].ToString();
        object? response;
        try
        {
            using var document = await JsonDocument.ParseAsync(request.Body, cancellationToken: context.RequestAborted);
            // Newer dual-era clients first probe server/discover with their modern
            // version header. Return JSON-RPC Method not found so they can fall back
            // to initialize, rather than terminating negotiation with HTTP 400.
            bool discoveryProbe = StringProperty(document.RootElement, "method", out var method) && method == "server/discover";
            if (version.Length > 0 && !Versions.Contains(version) && !discoveryProbe)
            {
                context.Response.StatusCode = 400;
                return;
            }
            // HandleAsync clones the request id before the document is disposed.
            response = await HandleAsync(document.RootElement, context.RequestAborted);
        }
        catch (JsonException)
        {
            response = Error(null, -32700, "Parse error");
        }
        if (response == null)
            context.Response.StatusCode = 202;
        else
            await context.Response.WriteAsJsonAsync(response, JsonOptions, context.RequestAborted);
    }

    internal static bool IsAllowedRequest(string? host, string origin)
        => origin.Length == 0 && (string.Equals(host, $"127.0.0.1:{Port}", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(host, $"localhost:{Port}", StringComparison.OrdinalIgnoreCase));

    internal async Task<object?> HandleAsync(JsonElement request, CancellationToken cancellationToken = default)
    {
        if (request.ValueKind != JsonValueKind.Object || !StringProperty(request, "jsonrpc", out var rpc) || rpc != "2.0" ||
            !StringProperty(request, "method", out var method))
            return Error(null, -32600, "Invalid request");

        if (!request.TryGetProperty("id", out var requestId))
            return null; // notifications must never execute tools or produce responses
        if (requestId.ValueKind is not (JsonValueKind.String or JsonValueKind.Number))
            return Error(null, -32600, "Invalid request id");
        var id = requestId.Clone();
        request.TryGetProperty("params", out var parameters);

        switch (method)
        {
            case "initialize":
                if (!StringProperty(parameters, "protocolVersion", out var requestedVersion))
                    return Error(id, -32602, "protocolVersion is required");
                return Result(id, new
                {
                    protocolVersion = Versions.Contains(requestedVersion) ? requestedVersion : PreferredVersion,
                    capabilities = new { tools = new { listChanged = false } },
                    serverInfo = new { name = "Inferior", version = "0.2.0" },
                    instructions = "Local developer interface to the live Inferior game. Read ship state and station proximity, then issue bounded flight pulses. Poll get_messages for human messages and use show_message for on-screen communication. Do not treat diagnostic state as in-world sensor readings."
                });
            case "ping":
                return Result(id, new { });
            case "tools/list":
                return Result(id, new { tools = Tools });
            case "tools/call":
                if (!StringProperty(parameters, "name", out var name))
                    return Error(id, -32602, "Tool name is required");
                parameters.TryGetProperty("arguments", out var args);
                if (args.ValueKind is not (JsonValueKind.Undefined or JsonValueKind.Object))
                    return Error(id, -32602, "Tool arguments must be an object");
                try { return Result(id, await CallToolAsync(name, args, cancellationToken)); }
                catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or TimeoutException or JsonException)
                { return Result(id, Text(ex.Message, true)); }
            default:
                return Error(id, -32601, "Method not found");
        }
    }

    private async Task<object> CallToolAsync(string name, JsonElement args, CancellationToken cancellationToken)
    {
        if (name is not ("set_flight_controls" or "set_x_stop" or "set_flight_assist" or "set_gear" or "show_message" or "get_messages") && args.ValueKind == JsonValueKind.Object && args.EnumerateObject().Any())
            throw new ArgumentException("This tool takes no arguments.");

        switch (name)
        {
            case "get_ship_state": return Data(bridge.GetShipState());
            case "get_world_objects": return Data(bridge.GetWorldObjects());
            case "get_station_proximity": return Data(bridge.GetStationProximity());
            case "get_screenshot":
                byte[] png = await bridge.RequestScreenshotAsync(cancellationToken);
                return new { content = new[] { new { type = "image", mimeType = "image/png", data = Convert.ToBase64String(png) } } };
            case "set_flight_controls":
                if (args.ValueKind != JsonValueKind.Object || !args.TryGetProperty("durationMs", out var duration) ||
                    duration.ValueKind != JsonValueKind.Number || !duration.TryGetInt32(out int ms))
                    throw new ArgumentException("durationMs (integer, 50–2000) is required.");
                foreach (var arg in args.EnumerateObject())
                    if (arg.Name is not ("durationMs" or "forward" or "lateral" or "vertical" or "pitch" or "yaw" or "roll"))
                        throw new ArgumentException($"Unknown argument: {arg.Name}");
                var input = new PlayerInput(ReadAxis(args, "forward"), ReadAxis(args, "lateral"), ReadAxis(args, "vertical"),
                    ReadAxis(args, "roll"), ReadAxis(args, "pitch"), ReadAxis(args, "yaw"), false);
                return Data(await bridge.ExecuteFlightInputAsync(input, ms, null, cancellationToken));
            case "set_x_stop":
            case "set_flight_assist":
                if (args.ValueKind != JsonValueKind.Object || !args.TryGetProperty("enabled", out var enabled) ||
                    enabled.ValueKind is not (JsonValueKind.True or JsonValueKind.False) || args.EnumerateObject().Count() != 1)
                    throw new ArgumentException("Exactly one boolean argument, enabled, is required.");
                return Data(await bridge.ExecuteFlightInputAsync(PlayerInput.Zero, 250,
                    name == "set_x_stop" ? enabled.GetBoolean() : null, cancellationToken,
                    flightAssistRequested: name == "set_flight_assist" ? enabled.GetBoolean() : null));
            case "set_gear":
                if (args.ValueKind != JsonValueKind.Object || !args.TryGetProperty("gear", out var gear) ||
                    gear.ValueKind != JsonValueKind.Number || !gear.TryGetInt32(out int requestedGear) || requestedGear < 0 ||
                    args.EnumerateObject().Count() != 1)
                    throw new ArgumentException("Exactly one nonnegative integer argument, gear, is required.");
                return Data(await bridge.ExecuteFlightInputAsync(PlayerInput.Zero, 250, null, cancellationToken,
                    newtonianGearRequested: requestedGear));
            case "show_message":
                if (!StringProperty(args, "message", out var message) || args.EnumerateObject().Count() != 1)
                    throw new ArgumentException("Exactly one string argument, message, is required.");
                bridge.Messages.ShowMessage(message);
                return Data(new { accepted = true, note = "Queued for the in-game MCP overlay; not confirmation the human has read it." });
            case "get_messages":
                long afterId = 0;
                if (args.ValueKind == JsonValueKind.Object && args.EnumerateObject().Any() &&
                    (!args.TryGetProperty("afterId", out var cursor) || cursor.ValueKind != JsonValueKind.Number ||
                    !cursor.TryGetInt64(out afterId) || afterId < 0 || args.EnumerateObject().Count() != 1))
                    throw new ArgumentException("Only the optional nonnegative integer afterId is accepted.");
                return Data(bridge.Messages.ReadPlayerMessages(afterId));
            case "release_flight_controls":
                bridge.Pilot.Release();
                return Data(new { released = true, note = "Only remote input is cancelled, not velocity." });
            default:
                return Text($"Unknown tool: {name}", true);
        }
    }

    private static double ReadAxis(JsonElement args, string name)
    {
        if (!args.TryGetProperty(name, out var value)) return 0;
        if (value.ValueKind != JsonValueKind.Number || !value.TryGetDouble(out double axis) ||
            !double.IsFinite(axis) || axis is < -1 or > 1)
            throw new ArgumentException($"{name} must be a finite number in [-1, 1].");
        return axis;
    }

    private static bool StringProperty(JsonElement element, string property, out string value)
    {
        value = "";
        if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty(property, out var item) ||
            item.ValueKind != JsonValueKind.String) return false;
        value = item.GetString()!;
        return true;
    }

    private static object Result(JsonElement id, object result) => new { jsonrpc = "2.0", id, result };
    private static object Error(JsonElement? id, int code, string message) => new { jsonrpc = "2.0", id, error = new { code, message } };
    private static object Text(string text, bool isError = false) => new { content = new[] { new { type = "text", text } }, isError };
    private static object Data(object data) => Text(JsonSerializer.Serialize(data, JsonOptions));
}
