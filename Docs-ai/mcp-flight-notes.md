# MCP Flight Notes

Pilot's field notes from flying the live game through the Inferior MCP interface
(exercises A–E of `mcp-flight-guide.md`). Companion to that guide: the guide says *what* to
fly, this file says *how the ship actually behaves* and which techniques worked.

Status: observed behaviour, measured in one session (2026-12-16) with the `cosmo` hull near
Nova Anchorage (Oranae I), flight assist ON, Newtonian gear 0 of 16, CEIL 50 m/s.
Numbers are measurements, not specs. Re-measure after flight-model, assist or gear changes.
Not yet covered: assist OFF, other gears/harmony settings, afterburner, other hulls.

## 1. Tools and timing

- Read: `get_ship_state` (pose, velocity, X-Stop, proximity), `get_station_proximity`
  (cheaper; position, centre/surface distance, LKM zone), `get_world_objects`, `get_screenshot`.
- Act: `set_flight_controls` (axes -1..1, `durationMs` 50–2000), `set_x_stop`,
  `release_flight_controls` (cancels remote input only, not velocity).
- Sign conventions: positive yaw = turn left, positive pitch = nose up, positive lateral = right.
- Each pulse reply contains `beforeRequest` and `afterCompletion` snapshots; the effects of the
  pulse are visible in `afterCompletion` (earlier latency problem appears fixed).
- `afterCompletion` of a rotation pulse is **mid-turn**: rotation continues after the pulse
  (see §3). Wait 1–2 reads for orientation to stop changing before measuring aim.
- **Sim time does not track wall-clock time.** Wall-clock `sleep` is useless (45 s sleep once
  advanced 4.5 s of sim; other times the sim jumped 25–50 s between calls). Pace by polling sim
  state sequentially; each proximity poll advanced roughly 0.7–2.5 s of sim time.
- Parallel read calls return the same tick; poll sequentially.
- **Command latency is 1–3 s of sim time, occasionally more.** A command decided on reading N
  lands one or more seconds after N. Plan braking by predicted time/distance with margin, not
  by "stop when I see the target" (that caused a 15 m overshoot in exercise D, with a 9.2 s gap).
- A pulse can come back `status: "interrupted"` if the game sees human input (focusing the game
  window seems enough). Check `status` and `appliedTicks`.
- Short pulses may apply slightly fewer ticks than requested (e.g. 130 ms → 6 ticks).

## 2. Translation

| Axis | Full-input acceleration | Notes |
|---|---|---|
| Forward | ≈ 4.7 m/s² (linear, ≈ 0.47 m/s² per 10 %) | fades near CEIL (below) |
| Lateral | ≈ 2.3 m/s² | flight assist actively damps lateral drift |
| X-Stop brake | ≈ 19 m/s² (≈ 4 g) | 14.7 m/s → 0 in ≈ 0.8 s; 40 m/s → 0 in ≈ 2 s / ≈ 40 m |

- Gear 0 has no auto-brake: after a pulse the ship coasts at constant speed until X-Stop or
  counter-thrust.
- Thrust tapers approaching the 50 m/s ceiling. Successive 2 s full-forward pulses from rest
  added ≈ 9.4, 8.7, 7.6, 6.3, 4.9, 3.7 m/s → **6 pulses ≈ 40.6 m/s**. Distance covered during
  those 12 s ≈ 285 m.
- **Strafe:** flight assist cancels lateral velocity at roughly the rate thrust builds it.
  Lateral 0.2 for 500 ms gave essentially nothing; full lateral 0.5 s gave ≈ 0.6 m; full lateral
  2 s reached 4.7 m/s. Use full input, held ≥ 1 s, for any useful sideways motion.
- Fine radial approach: forward 0.4 for 1 s gives ≈ 1.9 m/s; backing in at ≈ 0.5 m/s gave a
  0.3 m arrival error.

## 3. Rotation

Rotation keeps accelerating/decaying after the pulse ends; the **settled angle is about twice the
angle at pulse end**, and for short pulses scales with T².

| Input | Pulse | Angle at pulse end | Settled |
|---|---|---|---|
| Yaw 1.0 | 1.0 s | 17.2° | 32.8° |
| Yaw 1.0 | 2.0 s | — | 113.6° (rate cap: ≈ 80°/s added per second beyond 1 s) |
| Yaw 0.2 | 0.3 s | 1.54° | 2.64° |
| Yaw 0.1 | 0.1 s | — | ≈ 0.23° |
| Pitch 1.0 | 0.5 s | — | ≈ 6.5° |
| Pitch 1.0 | 0.23 s | — | ≈ 1.3° |
| Roll 1.0 | 1.4 s | 79° | 119° (roll ≈ 3× faster than yaw) |

Rules of thumb (full input):

- Yaw: `T ≈ sqrt(angle / 32.8)` seconds for angles up to ≈ 33°; 0.95 s ≈ 30°, 1.51 s ≈ 74°,
  1.85 s ≈ 105°.
- Pitch: `T ≈ 0.5 * sqrt(angle / 6.5)` seconds.
- Roll: ≈ 3× yaw rate; overshoots easily (wanted 59°, got 119° from 1.4 s; corrected with
  −1 for 0.9 s).
- A mirror pulse (same magnitude and duration, opposite sign) restores orientation exactly.
- X-Stop holds position during rotation.
- With this calibration, one turn pulse plus one pitch trim typically aimed within 0.2–0.9°;
  a second small correction (e.g. yaw 240 ms ≈ 1.9°) brought it under 0.2°.

## 4. Navigation technique

Aim errors in the ship frame (from the guide): `R = cross(F, U)`, target direction `d` →
`x = d·R, y = d·U, z = d·F`; `yawErr = atan2(-x, z)` (positive → yaw left), `pitchErr = atan2(y,
hypot(x, z))`. Compute positions relative to the station (`ship − station`) in double precision.

Leg procedure that worked reliably (exercise E, 12 legs, no incidents):

1. Stopped on X-Stop. Compute waypoint and aim errors.
2. One full-yaw pulse sized by §3, one short pitch trim. Wait until orientation stops changing.
3. Re-check aim; trim if > ~1°.
4. Six 2 s full-forward pulses (→ ≈ 40.6 m/s). X-Stop releases automatically on thrust.
5. Coast; poll proximity sequentially; compute remaining distance from position.
6. Request X-Stop when the predicted remaining distance is ≈ 200–250 m (≈ 5–6 s of coast).
   Latency + ≈ 40 m braking usually ended 10–40 m short of the waypoint, which is safe.
7. Confirm `relativeSpeedMs == 0` before planning the next leg.

Orbiting/fly-around:

- Pick an orbit plane that contains the station's long axis direction so the ship's up vector
  stays fixed; then each leg turn is almost pure yaw with ≈ 0.3–1° pitch trim.
- Waypoints on a sphere of radius `rad` around the station centre; chords cut inside the
  sphere by the sagitta `R(1 − cos(θ/2))`: ≈ 100–150 m for 30–37° steps at ≈ 3000 m.
  Choose step size so stand-off at mid-chord stays acceptable.
- Recompute each waypoint from the actual stopped position (errors don't accumulate).

## 5. Exercise results (summary)

- **A — hold/orient:** yaw −0.2 / 300 ms → 2.64° settled; mirror pulse restored pose exactly.
- **B — back away:** 2999.6 → 3005.0 m centre distance, ended at 0 m/s.
- **C — strafe:** 9.92 m right, range change −0.05 m; re-aim error 0.03°.
- **D — radial waypoint (530 m stand-off):** ≈ 180° turn, aim error 0.62°; overshot to
  3044.7 m due to latency, backed in, ended 0.3 m from waypoint.
- **E — fly-around:** 357° in 12 legs at ≈ 40 m/s, stops at 2984–3040 m centre distance
  (484–540 m stand-off); closest passes 2828–2939 m (328–439 m stand-off); ended 162 m
  from the start point.

## 6. Observations and open issues

- **Creep on X-Stop:** with X-Stop active and `relativeSpeedMs` exactly 0, centre distance
  still shrinks ≈ 4 mm/s (e.g. 3005.01 → 3002.84 m over ≈ 9 min). Not yet explained.
- **HUD:** the X-STOP label overlaps the REL speed value.
- **Station geometry:** Nova Anchorage is branched (an arm along its long axis plus side arms),
  not a single chain; canonical `radiusMeters` 2500 is a bounding value, not the hull surface.
- A tumbling cube container floats in front of the station near the start point (initially
  misread as a colour-changing panel; parallax confirmed it is a separate object).
- `get_world_objects`: 13 free objects; 3 within ≈ 2.9 km of the start, the rest at 15–35 Mm.
- Planet Oranae I is visible from much of the orbit.

## 7. To test when new controls arrive

- Flight assist OFF: lateral drift, rotation settling (does the 2× overshoot change?),
  whether X-Stop still works.
- Gears / harmony: forward acceleration, ceiling and taper per gear; auto-brake behaviour.
- Re-measure the X-Stop creep with assist off.
