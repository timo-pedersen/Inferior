# Inferior — Current State

> Working memory: where development is now. Last condensed 2026-12-16 (latest code commit
> `91ed47f`, W1g-C rail-coherent free-object gravity, 2026-10-01).
>
> Detailed implementation narratives, measurements, merge notes and brief-by-brief history
> that used to live here are in `Docs-archive/current-state-history-2026-12-16.md` (verbatim).
> Use it for background only. File locations are in `architecture-map-ai.md`.

Status words used below:

- **accepted**: implemented and visually confirmed by Timo in-engine;
- **tests pass**: implemented and automated tests pass, not seen in-engine yet;
- **design incomplete**: working, but the design is not settled;
- **halted / deferred**: stopped on purpose; needs a new explicit brief;
- **broken**: known regression or failing test.

---

## Accepted baselines (do not disturb without a brief)

### Galaxy, simulation, flight

- Galaxy map: 20,480 stars, fixed seed, deterministic. System map with bodies and Keplerian
  orbits (moons/asteroids/stations keep circular rails); station markers are nudged away from
  their parent at high zoom so they stay clickable (accepted 2026-12-16; tuning still open).
- Starter system/station selection (`StarterSystemSelector`): nearest G/K star with ≥3 stations,
  largest station. New games start 500 m from that station.
- 60 Hz simulation thread owns ship and world state; main thread consumes one immutable
  `SimulationPresentationSnapshot` per completed tick. `CommandBus` carries UI → sim commands.
- DataBus: 11 channels (`SystemMessages`, `ScalarTelemetry`, `VectorTelemetry`,
  `SpectrumTelemetry`, `TelemetryInfo`, `DeviceInfo`, `DeviceState`, `ShipSystemsTopology`,
  `Radar`, `RadarLost`, `Target`). Steady-state drain allocates zero bytes.
- `DVec3` origin-shifted rendering. Reference frames are simulation-owned.
- Flight modes: `Docked`, `SystemNewtonian`, `SystemSlipstream`, `AtmosphericNewtonian`,
  `AtmosphericSlipstream` (plus hyperspace modes). Atmospheric flight is a mode inside
  `SystemSpaceState`, not a separate game state.
- Slipstream (10 log-scaled harmonics, proximity dropoff, planet/station dropout), LKM station
  zones (8 km / 2 km / 500 m), X-Stop, flat hyperspace (`FlatHyperspaceController`).
- **W1 world objects** (accepted 2026-10-01): free containers are simulation-owned
  `WorldObject`s with stable IDs, double-precision pose, and W1g-C rail-coherent gravity
  (`StarSystem` owns `parent rail acceleration + parent-relative point-mass acceleration`;
  Hill-radius Schmitt band selects the dynamics parent). See `world-object-gravity-audit.md`.
- Afterburner (`Z`, 2 s at 5× forward acceleration, SystemNewtonian only): accepted
  2026-12-16; tuning still open.
- Station-relative relocation (new game, system-map arrival, Ctrl+F12 debug cycle) goes through
  one simulation-owned operation keyed by `PersistenceId`.

### Rendering and lighting

- Shared custom shader `LitSurface.fx` (techniques `DynamicLit`, `BakedColorLit`, their
  `*Shadowed` variants, `DecalLit`). Lighting pipeline per `Docs/station-lighting-pipeline-spec.md`:
  Phase A (real-time N·L, vertex colour = albedo × AO only), Phase B (StationMap, hull casters),
  Phase C (per-class greeble casters) accepted 2026-07-17. Shadow map 8192² for both standard
  and mega stations, 5×5 PCF default. Diagnostics F6/F7/F8/F9, Ctrl+F6, Shift+F6.
- Specular (Brief S1): Blinn on `DynamicLit*` only (ships, containers, cube, station hulls),
  `Tight` preset default; `K` cycles presets.
- Sun glare/colour/disc size from spectral class and `Star.RadiusMeters` (accepted).
- Station brightness tuning baked defaults; station panel textures per station; calibration
  cube near the starter station.
- Centralized helpers that new geometry must use: `WindingCorrection` /
  `StationModuleMesh.Add*Facing`, `ArbitraryReferenceAxis.For`, `PlanarTextGeometry`.

### Stations

- Ordinary station procedural generation (`stations-ai.md`): port-to-port growth, decoration
  passes, zoning on large faces, cables, Yagi antennas, animated glow lights, `docking-bay`
  hollow module, octagonal `MeshFactory` modules.
- Single-station visual residency: at most one detailed station package resident
  (200 km load / 250 km unload).
- Megastations (rectilinear), all accepted: structural massing (sharp manifold mesh, no
  chamfers), Z1 zoning, Z2a windows, Z2b glow lights, G1 attachments, G2a infrastructure,
  mega-greeble (locked), Fabric + M1 shared material library, SC1–SC3 Service Channels,
  H1/H1a/H1b flight cavity, H1c baked artificial lighting, H1e approach beams, H1f entrances,
  H1g interior structure as stellar-shadow caster, L1–L2a landing sites, L3a–L3d wall
  composition, L4a–L4g Mega Shelves. Point → macro LOD1 → complete LOD2 presentation
  (accepted 2026-09-12).
- Bolon megastations B0–B4a.1 (molecular C60 vessels, surface history, hex apertures,
  pentagonal utilities, ambassador bay) accepted 2026-08-31.

### Ships and cockpit

- Authored semantic hulls: Aries (`type-1`), Cosmo, Asterisk, Beren (JSON-authored), Antega;
  `NEXT SHIP` cycle. Engines Mule H2, Needle H2, Atlas Civilian Drive installed on hull mounts.
- Physical cockpit mounts/modules (`ship-cockpits.md` is authority); geometry, eye point,
  3° inward yaw and ship-forward reticle accepted 2026-07-19.
- Power chain (reactor → bus → connector → shield), cold start, `PowerPriorityManager`,
  instruments on DataBus.

### UI

- `Inferior.UI` framework (controls, layout, clipping, z-order, overlays, `DiagramCanvas`),
  `CockpitUI`, cockpit rail, drive panel, radar/landing radar, LED indicators, ground radar
  panel, engineering panel. Screenshot capture (`HostServices`).

---

## Implemented, waiting for Timo's in-engine check

| Item | State |
|---|---|
| Engine harmonies / shared translation envelope (`7a8ece9`) | tests pass; harmony feel and lift not accepted |
| Assisted rotational physics (torque/inertia, no overshoot) | tests pass |
| Cosmo hull | build/tests pass; visual and handling not accepted |
| Revised cockpit light debug keys (`F1` canopy, `Shift+F1` internal) | needs a look in chase view |
| LKM zone limits derived from engine harmony | tests pass |
| Debug panels adapted in the 2026-09-11 merge (Ctrl+F8 brightness tuning, Ctrl+F4 zone overlay) | not covered by tests, not re-checked |

---

## In progress / design incomplete

- **Projected surface markings** (`SurfaceMarkingGeometry`, `DecalLit`). "TEST 123" on free
  floating containers' Z+ face is visually confirmed (2026-09-13) after the atlas-V fix.
  Containers baked into station and landing-site meshes are not wired, by design of the
  proof brief. Process-lifetime atlas cache has no disposal path yet. Next: extend only when
  briefed, likely as part of the container overhaul.
- **Containers: decoration vs. real objects** — open design question (not scoped). Baked
  station containers vs. independently lit world objects; same problem applies to future NPC
  ships. Obstacles: `BakedColorLit` vs `DynamicLit` material models, no runtime local-lighting
  query, batching vs identity (instancing not used anywhere), no simulation lifecycle for baked
  containers.
- **Object Designer** (`object-designer.md`): architecture proven, usable for Beren, but
  usability not accepted. Known problems: active-face-plane constraint unclear, misleading
  selected-button border, multi-vertex drag moves only one vertex.
- **Power system refinement**: engine power draw, gyro, artificial gravity wiring;
  `FlyabilityMonitor` checks; heat system and coolant loop.
- **GC pass** (`Docs/gc-optimization-question.md`): findings #1–#3 done, Server GC measured and
  rejected; #4 deferred. Redundant per-tick `ShipPropulsion.Resolve()` calls remain.

---

## Known bugs and gaps

- **Failing test:** `MegastationMegaShelfTests.LargeBayCanAcceptMoreThanTwoBayWideShelvesWithoutOverlap`
  (Slow tier). `WallIntegrated` shelf landing envelope can sit up to `SiteSeparation/2` outside
  the shelf's usable bounds (wall-local vs canonical axes). Needs the margin reserved in the
  wall's own frame. Notes in `MegastationLandingDistrict.cs` (`TryAddCandidate`).
- Possible regression: megastation external containers not found any more. Deferred to the
  container overhaul.
- Mid-session `EnterSystem` does not rebuild planet spheres (`CelestialBodyRenderer`).
- `TeleportShip` zeroes absolute velocity and applies after `UpdateEnvironment`, giving one
  stale-environment tick.
- `GravityCalculations.GravityAt`: 1,000 km cutoff and a zero-speed angle-normalization bug
  are unresolved.
- `SpawnShip` wires reactor/bus/shield/heatsink/coolant directly, bypassing the
  "`ShipBuilder` is the sole construction path" rule. Not resolved.
- Specular is not gated by `EclipseFactor` (always 1.0 until the eclipse phase exists).
- `GameClock.InGameDate` (`DateTime`) is a legacy placeholder; `GameDate` is the calendar
  authority but simulation does not advance it.

---

## Halted or deferred (need a new explicit brief)

- Free-object shadow participation (ship, containers, cube do not cast/receive station shadows).
- Lighting Phase D (FocusMap two-tier): abandoned, frozen on `feature/lighting-pipeline-phase-a`.
  Do not revive. Phase E planetary eclipse: not started.
- Collision (stations, bays, world objects), docking/landing mechanics, wall/ceiling landing.
- Megastation chamfers: rejected; do not reopen.
- H1h interior distance-blueing: halted proof of concept.
- L3a.1 habitation density follow-up; further Bolon foreground greeble.
- W1 follow-ups: jolt, collision response, attachments/reference frames, W1b.
- UV-sphere dedupe (`MeshFactory.CreateSphere` vs planet sphere) until the planet overhaul.
- Flight-assist-off torque control, full inertia tensor, centre-of-mass pivot, cargo mass,
  fuel, gravity/hover assist, heat and power allocation for engines.
- The abandoned `E:\Git\GitInferior-megastation-prototype-c` investigation stays unmerged.

---

## What is next (priority order)

0. **Next megastation stage needs an explicit brief from Timo.** Preserve the accepted
   baselines above.
1. Free-object shadow participation (when briefed; not via Phase D).
2. Close the in-engine checks listed above (cockpit lights first).
3. `StationSceneRenderer` extraction: station mesh/glow/dot rendering out of
   `SystemSpaceState.Stations.cs` into `Inferior.Rendering`.
4. Resolve `SpawnShip` vs `ShipBuilder`.
5. Player-editable cockpit: design pass (runtime editing of instruments, not mounts).

---

## Key conventions

- Rates in watts, stored energy in joules, thermal mass in J/K; `energy = power × dt`.
- No MW/MJ scaling in simulation; `InstrumentMeter.ScaleFactor` handles display units.
- DataBus topics: `ComponentName.ValueName`; multiple instances `ComponentName_N.ValueName`.
- `ShipRecord` only in `ShipBuilder`, `ShipExtensions`, `ShipPersistenceService`
  (enforced by `ShipRecordContainmentTests`).
- Tests: Fast tier by default, Slow tier with `-p:RunSlowTests=true` (`testing-ai.md`).
- Game states: `GalaxyMap`, `SystemMap`, `SystemSpace`. Future states (hyperspace entry/exit,
  surface, docked) are not designed.

---

## Open design decisions

| Decision | Status |
|---|---|
| Hyperspace mode geometry (flat/tunnel, Voronoi, gravity shadows) | Not designed |
| Faction / reputation | Not designed |
| Internal component penetration `(1 − integrity)²` | Direction confirmed, not fully specified |
| Generator fuel: nuclear or consumable | Undecided |
| Calendar advancement / time scale | Start date fixed at `6864-07-19` (`E3.326-07-19`); advancement undecided |
| Hyperspace interference lock formula | Placeholder |
| Shield coverage mapping (which hull faces a shield covers) | Pending |
| Weapons | Not designed |
| Multiplayer compatibility | Noted, deferred |
| Station typography beyond planar bitmap-font meshes (atlas/decal) | Decal substrate proven; typography not designed |
| Ordinary-station enclosed archetypes (Sphere, Pyramid, Prism, ...) | Designed, not implemented |
| Antenna dish interior winding | Revisit with `AddFace(outwardNormal)` when antennas are touched |
| Station weathering | Not designed |
| Planetary terrain rendering | Deferred, separate brief |
| Landing radar instrument | Deferred, needs design doc with sketches |
| Atmospheric visual effects (clouds, haze, re-entry) | Not designed |
| Cross-object small-object rendering strategy (ships, containers, ...) | Deferred; see containers question above |
| Player-editable cockpit | Not designed |

---

## Document map

| File | Where | Purpose |
|---|---|---|
| `!current-state.md` | Docs-ai | This file: active state, gaps, next steps |
| `!invariants.md` | Docs-ai | Durable rules and document authority |
| `architecture-map-ai.md` | Docs-ai | One line per source file: "where do I look for X?" |
| `design-ai.md` | Docs-ai | Design philosophy and major systems (compressed) |
| `lore-ai.md` | Docs-ai | Lore reference |
| `components-ai.md` | Docs-ai | Component specs, properties, units |
| `containers-ai.md` | Docs-ai | Shipping container design reference |
| `ship-ai.md` | Docs-ai | Ship classes, roles, hull system |
| `ship-sizes-and-mass-ai.md` | Docs-ai | Ship size classes and length ranges (authoritative) |
| `ship-cockpits.md` | Docs-ai | Cockpits and cockpit mounts (authoritative) |
| `ship-engines.md` | Docs-ai | Installed engines as physical components |
| `ship-engines-thrust.md` | Docs-ai | Mass, engine harmonies, shared thrust/rotation, landing capability |
| `ship-mass-and-propulsion.md` | Docs-ai | Active reference for configured mass and installed-engine propulsion |
| `ship-visual-system-design-spec.md` | Docs-ai | Ship visual architecture draft |
| `stations-ai.md` | Docs-ai | Station generation |
| `megastation-service-channels.md` | Docs-ai | Service Channels SC1–SC3 notes |
| `docking-ai.md` | Docs-ai | Docking design: pads, instrument, navigation, landing detection |
| `flat-hyperspace-ai.md` | Docs-ai | Flat hyperspace travel layer |
| `object-designer.md` | Docs-ai | Object Designer / Beren JSON authoring |
| `world-object-gravity-audit.md` | Docs-ai | W1g audit and the implemented rail-coherent dynamics contract |
| `Instrumentation-analysis.md` | Docs-ai | Sensors → buses → instruments analysis (partly superseded, noted inline) |
| `testing-ai.md` | Docs-ai | Fast/Slow test tiers |
| `bolon-b4a-review.md` | Docs-ai | Historical Bolon B4a test-count record |
| `station-lighting-pipeline-spec.md` | Docs | Lighting/shadow pipeline design (phases A–I) |
| `architecture-inventory-A1.md` | Docs | Parallel-code-path inventory and follow-through |
| `gc-optimization-question.md` | Docs | GC findings |
| `projected-surface-markings-brief.md` | Docs | Surface marking brief and pass criteria |
| `game-calendar-and-manufacturers.md` | Docs | Calendar and manufacturer design |
| `inferior-design.md` / `inferior-lore.md` | Docs | Full design and lore with rationale |
| `current-state-history-2026-12-16.md` | Docs-archive | Pre-condense `!current-state.md`, verbatim |
| `Shadow_fail_*.md` | Docs-archive | Failed first shadow experiment, historical only |
| `inferior-classes.md`, `inferior-design-persistence.md`, `inferior-design-ui.md` | Docs-archive | Older design sketches, historical |
