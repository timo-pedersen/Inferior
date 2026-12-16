using System.Diagnostics;
using Inferior.Core.Math;
using Inferior.Game.Platform;
using Inferior.Gameplay;
using Microsoft.Xna.Framework.Graphics;

namespace Inferior.Game.Mcp;

/// <summary>Developer-only projection of existing simulation diagnostics and presentation data.
/// Never reads a live Ship, StarSystem, component or graphics device from an HTTP thread.</summary>
internal sealed class McpGameBridge(SpaceSimulation simulation)
{
    public McpPilotInput Pilot { get; } = new();
    public McpMessages Messages { get; } = new();
    private TaskCompletionSource<byte[]>? _screenshot;
    private volatile bool _stopping;
    private int _flightRequestInProgress;

    public object GetShipState()
    {
        var frame = simulation.PresentationState;
        return ProjectShipState(frame);
    }

    private object ProjectShipState(SpaceSimulation.SimulationPresentationSnapshot? frame)
    {
        var ship = frame?.Ship ?? throw new InvalidOperationException("No ship snapshot available yet.");
        return new
        {
            ship.TickSequence, ship.SimTime, frame!.World.SystemGalaxyIndex,
            ship.HullTypeId, flightMode = ship.FlightMode.ToString(),
            positionMeters = Vector(ship.Position), simulationVelocityMetersPerSecond = Vector(ship.Velocity),
            velocityFrame = ship.FlightMode is FlightMode.AtmosphericNewtonian or FlightMode.AtmosphericSlipstream
                ? "planet-relative" : "galaxy",
            orientation = new { ship.Orientation.X, ship.Orientation.Y, ship.Orientation.Z, ship.Orientation.W },
            forward = Vector(ship.Forward), up = Vector(ship.Up),
            ship.ReferenceName, ship.ReferenceSourceId,
            referenceVelocityMetersPerSecond = Vector(ship.ReferenceVelocity),
            ship.RelativeSpeedMs, ship.ForwardSpeedMs, ship.AccelerationMs2,
            ship.FlightAssistOn, ship.XStopActive, ship.AfterburnerActive,
            ship.NewtonianGear, ship.NewtonianGearCount, ship.LkmZone,
            maxNewtonianGear = Math.Min(ship.NewtonianGearCount - 1, ship.LkmMaxGear),
            gearCeilingMs = ship.Propulsion?.SpeedCeilingMps,
            nearestStation = ship.NearestStationProximity is { } station ? ProjectProximity(ship, station) : null,
            remotePilotReceipt = ship.RemotePilot,
            remotePilotAvailable = Pilot.Available
        };
    }

    /// <summary>Wait for the usual input path and the simulation's completed-tick receipt.
    /// This does not block the render or simulation threads, and never sleeps in game time.</summary>
    public async Task<object> ExecuteFlightInputAsync(PlayerInput input, int durationMs,
        bool? xStopRequested, CancellationToken cancellationToken,
        bool? flightAssistRequested = null, int? newtonianGearRequested = null)
    {
        if (Interlocked.CompareExchange(ref _flightRequestInProgress, 1, 0) != 0)
            throw new InvalidOperationException("A flight request is already in progress; release controls first if needed.");

        PlayerInput? lease = null;
        try
        {
            if (_stopping) throw new InvalidOperationException("The game is shutting down.");
            cancellationToken.ThrowIfCancellationRequested();
            var before = simulation.PresentationState;
            if (before?.Ship == null)
                throw new InvalidOperationException("No ship snapshot available yet.");

            lease = Pilot.Request(input, durationMs, xStopRequested, flightAssistRequested, newtonianGearRequested)
                ?? throw new InvalidOperationException("Remote pilot unavailable: enter normal Newtonian ship flight and release manual controls.");

            // Wait an extra bounded interval for the first completed tick after
            // expiry/cancellation, even if rendering or simulation temporarily stalls.
            long timeout = lease.ExpiresAtTimestamp + 2 * Stopwatch.Frequency;
            long? endedAtTick = null;
            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (_stopping) throw new InvalidOperationException("The game is shutting down.");
                var frame = simulation.PresentationState;
                long now = Stopwatch.GetTimestamp();
                bool interrupted = lease.RemotePilotCancellation.IsCancellationRequested;
                if (frame?.Ship is { } ship && (interrupted || now >= lease.ExpiresAtTimestamp))
                {
                    endedAtTick ??= frame.TickSequence;
                    var receipt = ship.RemotePilot is { } last && last.RequestId == lease.RemotePilotRequestId ? last : null;
                    // Even an inactive receipt may have been published before the
                    // lease ended. Require a later tick to rule out in-flight input.
                    if (frame.TickSequence > endedAtTick.Value && receipt?.Active != true)
                    {
                        double[]? displacement = null;
                        if (before.World.SystemGalaxyIndex == frame.World.SystemGalaxyIndex &&
                            before.Ship.RelocationSequence == ship.RelocationSequence &&
                            before.Ship.NearestStationProximity is { StationPersistenceId: not null } a &&
                            ship.NearestStationProximity is { } b && a.StationPersistenceId == b.StationPersistenceId)
                            displacement = Vector((ship.Position - b.StationPosition) - (before.Ship.Position - a.StationPosition));

                        return new
                        {
                            requestId = lease.RemotePilotRequestId,
                            status = receipt == null ? "not_applied" : interrupted ? "interrupted" : "completed",
                            appliedTicks = receipt?.AppliedTicks ?? 0,
                            firstAppliedTick = receipt?.FirstAppliedTick,
                            lastAppliedTick = receipt?.LastAppliedTick,
                            requestedDurationMs = durationMs, xStopRequested, flightAssistRequested, newtonianGearRequested,
                            stationRelativeDisplacementMeters = displacement,
                            beforeRequest = ProjectShipState(before),
                            afterCompletion = ProjectShipState(frame)
                        };
                    }
                }
                if (now >= timeout)
                    throw new TimeoutException("No completed simulation tick confirmed the flight request ended. Remote input has been cancelled; inspect ship state.");
                await Task.Delay(15, cancellationToken);
            }
        }
        finally
        {
            if (lease != null) Pilot.Release(lease.RemotePilotRequestId);
            Interlocked.Exchange(ref _flightRequestInProgress, 0);
        }
    }

    public object GetWorldObjects()
    {
        var frame = simulation.PresentationState;
        var ship = frame?.Ship ?? throw new InvalidOperationException("No ship snapshot available yet.");
        return new
        {
            frame!.TickSequence, frame.SimTime, frame.World.SystemGalaxyIndex,
            totalObjects = frame.World.Objects.Count,
            objects = frame.World.Objects.OrderBy(o => DVec3.DistanceSquared(o.Position, ship.Position))
                .Take(32).Select(o => new
                {
                    id = o.Id.ToString(), positionMeters = Vector(o.Position),
                    relativePositionMeters = Vector(o.Position - ship.Position),
                    absoluteVelocityMetersPerSecond = Vector(o.LinearVelocity),
                    relativeVelocityMetersPerSecond = ship.FlightMode == FlightMode.SystemNewtonian
                        ? Vector(o.LinearVelocity - ship.Velocity) : null
                }).ToArray()
        };
    }

    public object GetStationProximity()
    {
        var ship = simulation.PresentationState?.Ship;
        if (ship?.NearestStationProximity is not { } station)
            throw new InvalidOperationException("No station proximity snapshot available yet.");
        return ProjectProximity(ship, station);
    }

    private static object ProjectProximity(SpaceSimulation.ShipSnapshot ship, SpaceSimulation.StationProximitySnapshot station)
    {
        // The entire observation comes from a single completed sim generation.
        // In particular, do NOT use the pre-physics environment diagnostic, which
        // samples the ship before it travels with the moving station's reference frame.
        return new
        {
            ship.TickSequence, ship.SimTime,
            nearestStationName = station.StationName,
            nearestStationId = station.StationPersistenceId,
            stationPositionMeters = Vector(station.StationPosition),
            shipPositionAtSampleMeters = Vector(ship.Position),
            stationDirection = Vector((station.StationPosition - ship.Position).Normalized()),
            centreDistanceMeters = station.CentreDistanceMeters,
            radiusMeters = station.PhysicalRadiusMeters,
            surfaceDistanceMeters = station.SurfaceDistanceMeters,
            ship.LkmZone, ship.RelativeSpeedMs
        };
    }

    private static double[] Vector(DVec3 vector) => [vector.X, vector.Y, vector.Z];

    public async Task<byte[]> RequestScreenshotAsync(CancellationToken cancellationToken)
    {
        var pending = new TaskCompletionSource<byte[]>(TaskCreationOptions.RunContinuationsAsynchronously);
        if (Interlocked.CompareExchange(ref _screenshot, pending, null) != null)
            throw new InvalidOperationException("A screenshot request is already in progress.");
        try
        {
            if (_stopping) throw new InvalidOperationException("The game is shutting down.");
            return await pending.Task.WaitAsync(TimeSpan.FromSeconds(5), cancellationToken);
        }
        finally
        {
            Interlocked.CompareExchange(ref _screenshot, null, pending);
            pending.TrySetCanceled();
        }
    }

    public void Shutdown()
    {
        _stopping = true;
        Pilot.Suspend();
        Volatile.Read(ref _screenshot)?.TrySetException(new InvalidOperationException("The game is shutting down."));
    }

    // Called at the end of Draw; capture only upon request, on the graphics owner.
    public void CaptureRequestedScreenshot(GraphicsDevice device)
    {
        var pending = Volatile.Read(ref _screenshot);
        if (pending == null || pending.Task.IsCompleted) return;
        try { pending.TrySetResult(HostServices.CaptureScreenshotPng(device)); }
        catch (Exception ex) { pending.TrySetException(new InvalidOperationException("Screenshot capture failed: " + ex.Message, ex)); }
    }
}
