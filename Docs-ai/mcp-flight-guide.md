# Inferior flight school — a guide for AI pilots

You are the pilot of a physical spacecraft, not a cursor in a 3D scene.
Your job is to fly the ship using Inferior's MCP flight controls, observe the
result, and correct your next maneuver. Do not manipulate simulation state,
teleport, or change the game code to accomplish a flight objective.

This guide covers normal Newtonian system flight, particularly close to a
space station. It is a training manual, not a docking autopilot. The suggested
control inputs and speeds are conservative starting points to calibrate against
the actual ship, not guaranteed flight performance.
Read `mcp-flight-notes.md` for the first pilot's measured Cosmo handling and
fly-around results. Treat those measurements as calibration for that hull,
gear and assist setting, not universal constants.

## 1. Read your instruments before touching the controls

Call `get_ship_state` and `get_screenshot`. Establish:

- `flightMode` is `SystemNewtonian` and `remotePilotAvailable` is true.
- `flightAssistOn`, `newtonianGear`, `newtonianGearCount`, `maxNewtonianGear`,
  `gearCeilingMs`, `afterburnerActive`, and `xStopActive`.
- `referenceName`, `referenceSourceId`, `relativeSpeedMs`, and `forwardSpeedMs`.
- Your position, `forward` and `up` vectors, and velocity.
- The identity, direction and distance of `nearestStation`, if present.
- Whether the view shows an obstacle, station structure, or other traffic in your intended path.

Do not fly if normal remote piloting is unavailable. Ask the human to restore
normal flight and release the controls. Exercises A-E assume flight assist is on.
If it is off, enable it with `set_flight_assist({"enabled": true})` and verify
the resulting state. Use gear 0 for initial calibration.

`get_world_objects` can help identify nearby free objects (up to 32); it is
not a complete obstacle or station geometry map. Screenshots are actual
rendered frames, but need not represent the exact same tick as numerical data.

At the starter station you may see a small rotating calibration cube, initially
100 m in front of the spawn pose. It is a 10 m lighting test prop with differently
coloured faces labelled by axis (+X, -X, +Y, -Y, +Z, -Z). It spins continuously
while remaining anchored relative to the station. A change of visible face or
colour while the ship is stationary is expected, not evidence of ship motion or
a rendering bug. It is presentation-only, so it will not appear in
`get_world_objects`. Use the flight instruments rather than the cube to judge
your own motion.

## 2. Know what your controls mean

`set_flight_controls` accepts six ship-local axes, each from -1 to +1.
Unspecified axes are zero. `durationMs` must be between 50 and 2000 ms.

| Axis | Positive | Negative |
| --- | --- | --- |
| `forward` | Thrust ahead | Reverse thrust |
| `lateral` | Thrust right | Thrust left |
| `vertical` | Thrust up | Thrust down |
| `pitch` | Nose up | Nose down |
| `yaw` | Nose left | Nose right |
| `roll` | Bank right | Bank left |

For example, a gentle turn to the right:

```json
{"yaw": -0.2, "durationMs": 300}
```

A short forward thrust pulse:

```json
{"forward": 0.1, "durationMs": 300}
```

- **Thrust is not displacement or velocity.** A thrust pulse accelerates the
  ship; after the pulse, the ship can continue moving without thrust.
- Rotation inputs request angular rates, not angles, even with flight assist off.
  The resulting angle depends on the ship, duration, and existing rotation.
- Turning the nose does not automatically redirect your existing velocity.
- Flight assist damps sideways/vertical motion, but do not assume it will stop
  forward motion. Gear 0 is not a parking brake.
- Releasing controls (`release_flight_controls`) ends remote input. It does
  not stop the ship.
- Do not assume controls for changing flight mode, docking, or other
  modules exist unless they are actually exposed by the current MCP server.

Initially use only one axis at a time. Learn how the ship responds before
combining inputs. More control input does not always mean better control.

### X-Stop: your most important flight control

```text
set_x_stop({"enabled": true})
```

X-Stop brakes the ship relative to its **current reference frame**, then holds
that reference velocity. It is not instantaneous. Verify `xStopActive` and
poll `relativeSpeedMs` until the ship has settled near zero. Repeating
`enabled: true` does not toggle the brake off.

You can rotate while X-Stop holds position relative to the reference frame.
Nonzero translational thrust cancels X-Stop; it can also be explicitly disabled
with `set_x_stop({"enabled": false})`. Verify the actual state after each input.

Use X-Stop before planning or reasoning for a long time. Use it after each
beginner maneuver. Do not leave an accelerating or drifting ship unattended.
If the human takes over, stop issuing controls and let them fly.

### Flight assist

```text
set_flight_assist({"enabled": true})
set_flight_assist({"enabled": false})
```

Flight assist damps sideways/vertical reference-relative velocity in the ship's
local frame when there is spare thrust authority. It does not automatically
brake forward motion. Disabling it allows lateral and vertical momentum to
persist after you release thrust, so turning the nose alone will not make your
trajectory follow the new heading. The current rotation rate controller remains
assisted regardless of this setting. X-Stop is a separate braking mechanism
and still works with flight assist disabled. Verify `afterCompletion.flightAssistOn`.
Start stopped and in clear space before changing this setting; recalibrate your
translation and braking behavior rather than reusing the old flight notes blindly.

### Gears (engine harmony)

```text
set_gear({"gear": 0})
set_gear({"gear": 1})
```

Gear is an absolute **zero-based** index (`0` = HUD H01). The current result is
`afterCompletion.newtonianGear`; `newtonianGearCount` is the installed maximum
harmony count. `maxNewtonianGear` is the highest currently permitted index and
`gearCeilingMs` is the selected engine configuration's speed ceiling in m/s.
The simulation clamps requests to installed-engine and LKM limits: zone 3
permits at most index 1, zone 2 index 3, zone 1 index 5. Outside these zones the
installed engines determine the maximum. Recheck whenever your range changes.

Higher harmony changes both thrust/acceleration and the speed ceiling. Setting
a gear does not set velocity, and reducing gear does not guarantee prompt
braking. X-Stop braking strength also depends on available forward thrust at the
selected harmony. Measure these relationships again at each new setting. Use the
lowest useful gear close to the station; never use the ceiling as a target speed
merely because you are allowed to select it.

Both settings are idempotent and use the same completed-input receipt as flight
pulses. Verify `status`, `appliedTicks` and the actual resulting state, not just
the request. A completed gear command may have been clamped to a lower gear.

### Communicate with your instructor

Use `show_message({"message": "Starting a clockwise fly-around."})` to show a
short on-screen message in Inferior. Keep it to a single line of up to 320
characters; it persists until replaced, and acceptance does not mean the human
has read it. Announce objectives, significant maneuvers, findings, or requests
for help rather than every individual pulse. The MCP overlay is explicitly
developer communication, not an instrument or in-world ship system.

The human can press **Ctrl+Enter** in normal Newtonian flight, type a message,
and press Enter to send (Esc to cancel). Composing interrupts remote input but
does not brake the ship. Prefer to be stopped on X-Stop before a conversation.
Call `get_messages({"afterId": 0})` initially, then pass the last processed
message ID on subsequent reads. Process messages in order and respond through
`show_message`; if `missedMessages` is true, tell the instructor and ask for
clarification. Poll between flight legs and while stopped awaiting instructions.
The connection does not wake you up spontaneously when a message arrives.

## 3. Understand what you are moving relative to

Space stations travel through space. A ship alongside a station may have an
enormous absolute velocity and nevertheless be stationary relative to it.

In normal system flight:

```text
v_relative = simulationVelocityMetersPerSecond - referenceVelocityMetersPerSecond
speed      = length(v_relative) = relativeSpeedMs (within numerical precision)
```

The vectors are XYZ in galaxy axes; speeds are in m/s. `forwardSpeedMs` is
the signed forward component of reference-relative velocity, not its magnitude.
Zero forward speed does not prove that the ship is stationary.

**Do not try to eliminate the ship's absolute galaxy velocity.** Stop relative
to the station instead. Verify that `referenceName` and `referenceSourceId`
identify the station you intend to fly around. If the current reference is
something else, X-Stop does not necessarily stop you relative to that station.
Do not proceed with close station maneuvers until the reference is appropriate.

For station navigation, use the nested `nearestStation` in `get_ship_state`:

```text
r = shipPositionAtSampleMeters - stationPositionMeters
centre distance = length(r)
outward direction = normalize(r)
station direction = -outward direction
```

`stationDirection` already supplies that last vector. Never compute the
station-relative displacement by comparing absolute ship positions alone.
Instead subtract the station position at **each** sample, then compare the
resulting relative vectors. Keep the station identity unchanged throughout.

`surfaceDistanceMeters` measures the distance outside a canonical station
radius, not actual nearest geometry. The LKM zone uses that distance: zone 3
below 500 m, zone 2 below 2 km, zone 1 below 8 km, otherwise zone 0.
Zone changes are not collisions or docking permissions. Screenshots and
conservative margins matter because the station is not a perfect sphere.

## 4. Aim the nose using vectors, not guesswork

`forward` and `up` are unit vectors in galaxy axes. Derive a right vector:

```text
F = normalize(forward)
U = normalize(up)
R = normalize(cross(F, U))
D = normalize(targetPosition - shipPosition)

x = dot(D, R)    # positive: target to your right
y = dot(D, U)    # positive: target above you
z = dot(D, F)    # positive: target ahead of you

yawError   = atan2(-x, z)
pitchError = atan2(y, sqrt(x*x + z*z))
aimError   = acos(clamp(dot(F, D), -1, 1))
```

These are angles in radians, **not normalized input values**. Multiply by
180/pi to report degrees. Positive yaw error means turn left, negative means
turn right. Positive pitch error means pitch up.

For a station, `D` can simply be `stationDirection`. For a waypoint, compute
its direction from your latest relative position.

To aim, engage X-Stop, make a short yaw correction, reread your pose, then
correct pitch. Repeat with smaller pulses as the error decreases. Recompute
from fresh state each time. If directly behind, choose a yaw direction; if
nearly straight above/below, pitch first. Avoid unnecessary roll. Verify that
your pose has settled after rotation; flight assist cannot cancel angular
momentum instantaneously. Aim within roughly 5 degrees to begin with.

Example: if the target is to your right, use **negative yaw**, not positive.
Never assume a given pulse rotates the ship a fixed number of degrees. Measure
the change; calibrate your next pulse accordingly.

## 5. Fly with feedback, not with a scripted sequence of blind inputs

Use this loop for every maneuver:

1. **Observe:** fresh ship state; verify reference, distance, direction, speed.
2. **Plan:** decide which way to accelerate, how much, and when to brake.
3. **Act:** issue one bounded pulse. Start with 10–30% input for 200–500 ms.
4. **Verify:** inspect the response's `status`, `appliedTicks`, `beforeRequest`
   and `afterCompletion`. Confirm that the actual motion matches the intent.
5. **Brake or correct:** stop early, especially near structures. Observe again
   before deciding on the next pulse.

`completed` means the input was delivered and ended, not that the desired
physical maneuver succeeded. `interrupted` or `not_applied` means stop and
reassess. On timeout, inspect current state; never blindly replay a command.
Do not issue simultaneous flight calls.

`stationRelativeDisplacementMeters`, when present, is a vector describing
the net change of station-relative position across the request. Its length
is net displacement, not the total path traveled. The before/after snapshots
bracket the request rather than representing its exact first and last input
ticks. Fresh observations are essential because the simulation keeps running
while you are thinking.

Start with a training speed of about 0.5–2 m/s near a station. Only increase
it after learning the ship's braking response and establishing a clear flight
path. For a rough stopping-distance estimate in a suitable straight-line
maneuver:

```text
braking distance    ≈ speed² / (2 * measured braking deceleration)
extra drift          ≈ speed * time before braking begins
clearance required   > braking distance + extra drift + generous margin
```

Do not assume a braking deceleration that you have not measured. In particular,
take tool and model latency into account. If braking performance or clearance
is unknown, use short, slow move-and-stop segments. Do not wait to reach the
destination before you start braking.

## 6. Training exercises

Complete these in order, unless your human instructor specifies otherwise.
Report actual observations, not just intended results. Perform translational
exercises only when there is visibly ample clear space in the intended path.

### Exercise A — hold position and establish orientation

1. Read the ship state and screenshot.
2. Engage X-Stop. Confirm the reference is the station and speed settles.
3. Apply a small right-yaw pulse, such as -0.2 for 300 ms.
4. Measure the angle between old and new forward vectors. Check that the ship
   turned right and remains stationary relative to its reference.
5. Turn back, and aim at the station using the vector method above.
6. Confirm the alignment and stationary state. Take a screenshot.

### Exercise B — move away from the station without turning around

1. Start stopped and facing the station; check clear space behind the ship.
   If you cannot establish that it is clear, turn and inspect first.
2. Apply a small **negative forward** pulse (e.g. -0.1 for 300 ms).
3. Verify that `forwardSpeedMs` is negative and that the relative position
   is moving outward. Engage X-Stop promptly.
4. Repeat until you have moved approximately 5–10 m farther away, then hold.
5. Report the starting/ending station distance, net displacement and final speed.

### Exercise C — strafe across the station's face

1. Start stopped, facing the station, with generous visible clearance.
2. Use a short lateral pulse toward a clear area. Do not add forward thrust.
3. X-Stop and measure the station-relative displacement. It should have a
   component in the intended sideways direction.
4. Re-aim at the station. Repeat until you have moved roughly 5–10 m sideways.
5. Compare the actual station range and screenshots. Finish stopped.

### Exercise D — fly to a point outside the station

Choose a safe point in open space instead of the station centre. For a point
on the near side of a station, a useful radial waypoint in station-relative
coordinates is:

```text
waypoint = normalize(r) * (radiusMeters + desiredStandOffMeters)
direction = normalize(waypoint - r)
```

Here `r` is the current station-relative position. Choose the stand-off with
visible structure and stopping margins in mind; the radius is only a proxy.
Aim toward the waypoint, then accelerate, coast briefly, and brake well short
of overshooting. Recompute the relative waypoint error after each segment.
Do not aim at the station centre and accelerate until you get there!

### Exercise E — fly around the station

This is a sequence of controlled exterior flight segments, not a gravitational
orbit. Begin stopped at generous, verified exterior clearance. The instructor
should establish an adequate starting stand-off if the geometry is uncertain.

1. Let `n = normalize(r)`, the outward radial direction.
2. Choose a direction perpendicular to `n` along which there is open space.
   For example, `t = normalize(cross(up, n))` unless those vectors are nearly
   parallel; in that case use another suitable axis.
3. Choose a small step around the station (e.g. 5 degrees). The next point at
   your current centre distance is:

   ```text
   waypoint = length(r) * (cos(theta)*n + sin(theta)*t)
   ```

4. Travel towards that point using several short, bounded maneuvers. Stop and
   verify clearance. The straight line between two points on a sphere cuts
   inside it, so do not take shortcuts at close range. Smaller steps reduce
   that inward deviation.
5. Aim the nose back at the station. Observe the changed view and the angle
   of the new radial vector relative to the initial one.
6. Keep moving in the same chosen direction around the station. Use lateral
   thrust if you want to keep facing it; otherwise turn and use forward thrust.
   Maintain clearance, and repeat until the requested arc is achieved.

Do not attempt docking, passage through station openings, or close approaches
to individual structures using the centre distance alone. Those require
information and controls that this guide does not establish.

### Exercise F — compare flight assist settings

In open space, at gear 0, engage X-Stop and confirm you are stationary. Run a
short lateral pulse with assist ON, observe the velocity vector and how it
settles, and brake. Repeat the same pulse with assist OFF; observe sideways
drift after the pulse, even though no thrust is commanded. Brake with X-Stop,
then restore assist ON. Report the measured difference, and verify that X-Stop
still holds with assist OFF rather than relying on a prediction.

### Exercise G — compare engine harmonies

Start stopped in clear space. Record gear 0's speed ceiling and the measured
acceleration from a small forward pulse. Stop, select gear 1 if permitted, and
repeat with a short, low-input pulse; use a smaller pulse if necessary. Observe
the new ceiling, acceleration and braking response. Test a gear request above
the LKM limit only while stopped, confirming the actual selected gear is clamped.
Return to gear 0 and X-Stop at the end. Report the measured results separately
from the previous flight notes, including which hull and reference you used.

## 7. Debrief and finish

End the flight with X-Stop active and confirmed low relative speed, provided
the reference frame is still appropriate. Release remote flight controls.
Report:

- Where you started, your reference, and the objective.
- Which maneuvers were actually applied, and what they achieved.
- Starting and ending relative distances, orientation and speed.
- Anything unexpected, including discrepancies between numerical observations
  and screenshots, or interrupted/failed commands.
- Whether the ship is now safely holding relative to the intended reference.

If you cannot verify success, say so. If you cannot establish a clear path,
stop and ask the instructor rather than guessing. You are responsible for
closing the loop between action and observation.

---

Example instructor prompt:

> Read `Docs-ai/mcp-flight-guide.md`. Use the live Inferior MCP tools to
> complete Exercises A and B. Fly the actual spacecraft, do not edit code.
> Observe the ship before and after each maneuver, and use X-Stop to finish
> each exercise. Report what you learned about the ship's controls.
