using System.Diagnostics;
using Inferior.Gameplay;

namespace Inferior.Game.Mcp;

/// <summary>One bounded remote-pilot input slot; never owns ship or world state.
/// Main thread arbitrates this against the ordinary PlayerInput producer.</summary>
internal sealed class McpPilotInput
{
    private readonly object _gate = new();
    private PlayerInput? _remote;
    private CancellationTokenSource? _cancellation;
    private long _nextRequestId;
    private bool _available;

    public bool Available { get { lock (_gate) return _available; } }

    public PlayerInput? Request(PlayerInput input, int durationMs, bool? xStopRequested = null,
        bool? flightAssistRequested = null, int? newtonianGearRequested = null)
    {
        if (durationMs is < 50 or > 2000)
            throw new ArgumentOutOfRangeException(nameof(durationMs));
        if (newtonianGearRequested < 0)
            throw new ArgumentOutOfRangeException(nameof(newtonianGearRequested));

        double[] axes = [input.ThrustForward, input.ThrustLateral, input.ThrustVertical,
            input.PitchInput, input.YawInput, input.RollInput];
        if (axes.Any(axis => !double.IsFinite(axis) || axis is < -1 or > 1))
            throw new ArgumentException("Pilot axes must be finite and between -1 and 1.");

        lock (_gate)
        {
            if (!_available) return null;
            ClearSlot(cancel: true);
            _cancellation = new CancellationTokenSource();
            // Only continuous axes and explicitly requested absolute control states
            // enter via this interface; never forward untrusted toggle edges.
            _remote = new PlayerInput(input.ThrustForward, input.ThrustLateral,
                input.ThrustVertical, input.RollInput, input.PitchInput, input.YawInput, false)
            {
                ExpiresAtTimestamp = Stopwatch.GetTimestamp() +
                    durationMs * Stopwatch.Frequency / 1000,
                RemotePilotRequestId = ++_nextRequestId,
                RemotePilotCancellation = _cancellation.Token,
                XStopRequested = xStopRequested,
                FlightAssistRequested = flightAssistRequested,
                NewtonianGearRequested = newtonianGearRequested
            };
            return _remote;
        }
    }

    // Called only on the main thread, in the ordinary ship-control branch.
    public PlayerInput Select(PlayerInput manual, bool allowed)
    {
        lock (_gate)
        {
            _available = allowed && manual == PlayerInput.Zero;
            if (!_available)
            {
                ClearSlot(cancel: true);
                return manual;
            }
            if (_remote is { } remote && Stopwatch.GetTimestamp() < remote.ExpiresAtTimestamp)
                return remote;
            ClearSlot(cancel: false);
            return manual;
        }
    }

    public void Suspend()
    {
        lock (_gate)
        {
            _available = false;
            ClearSlot(cancel: true);
        }
    }

    public void Release()
    {
        lock (_gate) ClearSlot(cancel: true);
    }

    // Complete/cancel only the owning request, never a later request.
    public void Release(long requestId)
    {
        lock (_gate)
            if (_remote?.RemotePilotRequestId == requestId)
                ClearSlot(cancel: true);
    }

    private void ClearSlot(bool cancel)
    {
        if (cancel) _cancellation?.Cancel();
        _cancellation?.Dispose();
        _cancellation = null;
        _remote = null;
    }
}
