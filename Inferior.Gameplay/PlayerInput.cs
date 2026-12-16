namespace Inferior.Gameplay;

/// <summary>
/// Immutable input snapshot. Written by the main thread, read once per sim tick.
/// Reference assignment is atomic on 64-bit .NET — no partial reads.
/// FlightAssist and Slipstream are sim-internal state; keyboard toggle edges and
/// optional explicit remote requests leave the actual state simulation-owned.
/// XStopToggleSequence and GearChangeSequence/Steps identify distinct edge events so the
/// sim can consume a retained input snapshot once.
/// PitchInput, YawInput, and RollInput are normalized assisted-rate commands in [-1, 1].
/// UseLiftChannel selects the stronger positive-vertical engine channel without adding
/// another translation axis.
/// </summary>
public record PlayerInput(
    double ThrustForward,
    double ThrustLateral,
    double ThrustVertical,
    double RollInput,
    double PitchInput,
    double YawInput,
    bool   JumpRequested,
    bool   FlightAssistToggle  = false,
    bool   SlipstreamToggle    = false,
    bool   XStopToggle         = false,
    long   XStopToggleSequence = 0,
    bool   GearUp              = false,
    bool   GearDown            = false,
    bool   AfterburnerToggle   = false,
    long   GearChangeSequence  = 0,
    int    GearChangeSteps     = 0,
    bool   UseLiftChannel      = false)
{
    public static readonly PlayerInput Zero = new(0, 0, 0, 0, 0, 0, false);

    // Optional real-time deadline for remotely leased continuous input. The sim
    // checks it even if the render/input producer stops updating.
    public long ExpiresAtTimestamp { get; init; } = long.MaxValue;

    // Transport correlation and cancellation only; the simulation still decides
    // whether the input is eligible and publishes the observed result.
    public long RemotePilotRequestId { get; init; }
    public CancellationToken RemotePilotCancellation { get; init; }

    // An explicit desired state for remote pilot input. The keyboard continues
    // using the existing sequenced XStopToggle edge.
    public bool? XStopRequested { get; init; }
    public bool? FlightAssistRequested { get; init; }
    // Zero-based absolute Newtonian gear; simulation clamps against installed engines and LKM.
    public int? NewtonianGearRequested { get; init; }

    public PlayerInput AtTimestamp(long timestamp)
        => timestamp >= ExpiresAtTimestamp || RemotePilotCancellation.IsCancellationRequested ? Zero : this;
}
