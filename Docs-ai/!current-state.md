# Inferior — Current State

> Updated per design session. Tells AI what is done, what is in progress, and what is next.
>
> Megastation development (branch `mega-stations`) merged into `master` on 2026-09-11 — see the
> merge note near the end of this file for conflict-resolution details. The accepted production baseline is the
> sharp manifold A/B/C0/C2 structural mesh plus Z1 semantic zoning, Z2a habitation windows, Z2b
> glow lighting, G1 attached secondary structures, G2a native infrastructure, mega-greeble,
> Fabric Structures, the M1 shared system material library, single-station visual residency,
> compacted ordinary texture uploads, SC1/SC2/SC3 planar Service Channels, the H1/H1a/H1b
> hollow flight interior and constructed entrance throat, accepted H1c-A/B/C/D static artificial
> bay lighting and visibility, the visually accepted L1-A through L2a multi-site landing-district,
> operational-floor, frontage, floodlight, human-scale and fabricated-access baseline, H1e approach guidance beams, H1f
> Standard/Grand entrances, crown-derived entrance precinct clearance, the Bolon B0–B2b
> molecular-vessel/pressure-shell baseline, B3a pentagonal utilities and the visually accepted
> B4a/B4a.1 ambassador bay with H1e approach beams and rear visitor port. Collision remains
> deferred. The megastation shadow map remains 8192². Timo visually accepted
> the complete Fabric + M1 baseline, including close-range material appearance, on 2026-08-26.
> Major authoritative bay/interior structure now shares the exact finalized structural mesh with
> the existing stellar-shadow caster path; Timo directly confirmed internal wall geometry and Mega
> Shelf trusses casting central-star shadows across the far bay wall on 2026-09-10, while the dramatic
> sunlight strip entering through the mouth remains intact.
> Megastations now have point, permanent macro LOD1, and complete LOD2 presentation states.
> Timo visually confirmed initial generation, departure from the station area, and return on
> 2026-09-12: the macro appears in less than one second, remains available while complete generation
> continues asynchronously, swaps correctly by projected size, and casts through the existing
> station stellar-shadow path.
> L3c/L3d-A/B/C wall composition is now a visually accepted baseline: inhabited galleries and
> facility cut-outs coexist with synchronized major wall/ceiling truss fields, clustered exposed
> cable networks, and coherent pipe/vent/hatch/ladder installations while preserving operational
> reservations and deliberately quiet wall regions. Timo accepted the completed utility layer on
> 2026-09-11.
> L4a-L4g Mega Shelves are now an accepted visual baseline: deterministic cantilever, corner,
> full-span and multi-level Bookcase structures normally carry complete landing sites, use the shared
> structural-truss vocabulary, carry accepted shelf-owned safety/work lighting, and support compact
> wall-integrated landing frontage with authoritative wall-to-edge reservations. The separate
> H1h distance-blueing experiment proved that bounded interior colour separation is viable; it
> remains an explicitly halted tuning experiment rather than a finalized atmospheric effect.
> Mega-greeble parabolic antennas, flat SurfaceArrays, RadialSolarWings, and native
> G2/mega-greeble shadow participation remain accepted and locked. The abandoned
> `E:\Git\GitInferior-megastation-prototype-c`
> investigation remains untouched and unmerged.

---

## What is implemented and working

| System | Status | Notes |
|---|---|---|
| Galaxy map | ✓ Done | 20480 stars, fixed seed, deterministic |
| System map | ✓ Done | Bodies, orbits |
| 3D flight state (`SystemSpaceState`) | ✓ Done | Newtonian, origin-shifting render |
| UI library (`Inferior.UI`) | ✓ Done | Button, Label, TextBox, TextBlock, Panel, Window, GridPanel, StackPanel, CollapsiblePanel, ScrollPanel, menu/popup controls, InstrumentMeter, SystemConsole, DirectionBall, EdgePanelHost, UIManager, Theme, InputState |
| DataBus | ✓ Done | 11 channels: SystemMessages, ScalarTelemetry, VectorTelemetry, SpectrumTelemetry, TelemetryInfo, DeviceInfo, DeviceState, ShipSystemsTopology, Radar, RadarLost, Target. `Bus<T>.Drain()`/`Dispatch()` allocation fix (2026-09-12, see below) landed here. |
| CommandBus | ✓ Done | Reverse direction; sim thread drains |
| Simulation loop | ✓ Done | 60Hz background thread; PlayerInput immutable snapshot |
| DVec3 + origin shifting | ✓ Done | Double-precision coordinates throughout |
| GravitySensor | ✓ Done | PassiveSensor with noise; publishes to `DataBus.ScalarTelemetry`/`VectorTelemetry` |
| Noise library | ✓ Done | Simplex1, White, Pink, Periodic, Spike |
| GameClock | ✓ SimTime done; calendar integration pending | `SimTime` advances on the simulation thread. The existing `DateTime InGameDate` remains a legacy placeholder and is not the new calendar authority. |
| Galactic civil calendar | ✓ Done | `Inferior.Core.Time`: immutable numeric `GameDate` (`AbsoluteDay`), continuous proleptic-Gregorian civil conversion/arithmetic, Galactic Era overlay (`BE`, `E1`, `O1`, `E2`, `O2`, `E3`), strict full-date parsing/formatting, and direct numeric JSON persistence. Fixed setting anchor: `6864-07-19` / `E3.326-07-19`. Manufacturer integration, time of day, and simulation advancement are deliberately not implemented. |
| Environment query class | ✓ Done | Gravity, nearest star/body, field vectors |
| Persistence layer | ✓ Partial | Architecture designed; file implementations in progress |
| ShipSizeClass enum | ✓ Stubbed | Exists, not yet enforced |
| **Power system** | ✓ Done | PowerCore → PowerBus → Connector → Shield chain working; cold start sequence; PowerPriorityManager; instruments reporting to DataBus; CommandBus integration |
| **Station generation** | ✓ Done (ongoing refinement) | Full procedural generation pipeline; see `stations-ai.md` |
| **Megastation structural massing** | ✓ Done, visually accepted by Timo. | Deterministic non-uniform `SliceGrid`/`StructuralOccupancy` cuboid structural-volume growth across all six faces plus shared edges/corners, a topology-regularisation pass that adds material only, and exact-grid boundary/chamfer diagnostics — chamfers were visually rejected (sparse coverage, tapering to sharp vertices), so production uses the clean sharp manifold mesh. **Do not reopen chamfers without an explicit new brief.** Versioned (`GeneratorVersion=5`, topology/boundary/chamfer algorithm versions tracked separately) so raw-massing signatures stay comparable across changes. |
| **Single-station visual residency + staged megastation LOD** | ✓ Done, confirmed in-engine by Timo through approach/departure/return on 2026-09-12. | Lightweight identity/orbit/targeting data remains independent of visual preparation. Systems resolve at most one megastation-class station. Megastations use point → permanent macro LOD1 → complete LOD2 presentation selected centrally by projected diameter with initial hysteresis thresholds of 2/1.25 px and 35/25 px. System-entry background work prepares LOD1 first (measured about 0.69-0.74 s rectilinear, 0.075-0.09 s Bolon, 0.13-0.18 s Red Bolon), uploads its hull and matching simplified caster through the existing 2 ms/frame scheduler, then continues LOD2 CPU generation asynchronously. LOD1 remains visible if LOD2 is late and remains installed after LOD2 arrives or unloads. Only the active LOD retains the 8192² shadow target. The existing 200 km load / 250 km unload thresholds govern ordinary/full-package residency, not macro preparation or LOD selection. Explicit arrival preparation survives distance; lower-priority background work yields to a station crossing its normal load boundary. One expensive complete package remains the residency limit; macro and complete packages may coexist. Request-token stale-result protection, cancellation and frame-budgeted GPU installation are preserved. |
| **Station decoration: zoning, density, hull-brightness fixes** | ✓ Done, part of the accepted production baseline. | Large/mega box modules subdivide multi-zone faces (`StationDecorator.Zones.cs`) into typed regions (Windows/Machinery/TankFarm/ServiceCore/Structural/Storage/Signage/CommsArray/PipeCorridor) with guaranteed minimums, per-zone exposure checks against real neighbour footprints, area-scaled content density, and structured (non-overlapping) tank-row/container-yard/antenna-array arrangement — ordinary small modules are provably untouched (byte-identical geometry hashes) throughout. A separate hull-vs-decoration rendering split (`MeshFactory` modules own a genuinely separate hull mesh, `PlacedModule.HullMesh`) fixed mega-module hulls rendering uniformly dark (AO/baked-shading was wrongly applied to load-bearing hull faces) and let them pick up real dynamic lighting/specular. Window size is capped independent of face size so windows on a mega face read as human-scale rows rather than scaling up with the module. `Ctrl+F4` shows a zone-type debug overlay. |
| **Megastation secondary structures, native infrastructure, mega-greeble** | ✓ Done, visually accepted by Timo. **Mega-greeble forms/placement/shadow participation are locked — do not alter without an explicit new brief.** | G1 attaches deterministic module-as-greeble buildings to selected semantic/topological surfaces. G2a adds native machinery-housing/ventilation/tank installations from the same planar-region substrate. The mega-greeble layer adds two solar forms (flat `SurfaceArray`, outward-projecting `RadialSolarWing`) and two supported/surface-mounted parabolic-dish forms. All three layers batch into one visible mesh plus one selective caster mesh each, own no textures, and participate in the station shadow map through the same casting-policy mechanism ordinary decoration uses. |
| **Megastation Fabric Structures + M1 shared material library** | ✓ Done, visually accepted by Timo (incl. close inspection) on 2026-08-26. This is the material-tuning baseline. | Fabric places `UtilityHall`/`SteppedBlock`/`Warehouse`/`TechnicalTower`/`MachineryBlock`/`ServiceCompound` archetypes in coherent rows/clusters/fields between the structural hull and G1/G2/mega-greeble, batched into one visible mesh plus a simplified caster, no owned textures. M1 (`SystemSpaceState`-owned, system-lifetime) generates four shared 512² albedo/material pairs (`DullStructuralMetal`/`PaintedCoatedMetal`/`HeavyIndustrialPlate`/`CleanTechnicalAlloy`) from stable system identity, used by structural hull and Fabric via deterministic station/role/archetype assignment — station packages borrow references and never own/dispose these textures. |
| **Megastation Service Channels (SC1-SC3)** | ✓ Done, visually accepted by Timo. | Non-subtractive planar presentation architecture generated after Fabric: recessed dark floor with raised lips (SC1) promoted into deterministic region-local rectilinear networks — trunks, branches, turns, junctions, covered utility-node variants (SC2/SC2a) — with G2/Fabric made channel-aware of channel topology (SC3). Material-grouped batched geometry, zero owned textures. `Shift+F5` shows the debug route/node overlay. |
| **Megastation flight interior, entrances, artificial lighting** | ✓ Done, visually accepted by Timo through 2026-09-10 (H1g stellar-shadow participation). This is the current interior/entrance/lighting baseline. | Every megastation carves one deterministic protected main flight cavity + exterior throat before regularisation (H1). A continuous thick-walled rectangular tube (H1b) with a separate monumental crown (H1f: Standard/Grand variants) replaces the raw excavation; H1e adds four fixed kilometre-scale cyan/amber approach-guidance beams on the crown. H1c-A/B/C/D bake static per-vertex artificial lighting (twelve cold-white sources + weak bounce term), generation-time occlusion against real structural geometry, and colour-matched landing-pad spill — no runtime point lights, only baked `COLOR1` incident RGB added alongside ambient/shadowed stellar diffuse. H1g made the finalized structural mesh itself the stellar-shadow caster, so bay walls/major interior structure participate in the existing 8192² station shadow map through capability alone (no second map/draw path). **Collision remains deferred** — nothing here physically blocks spacecraft yet. H1h (interior distance-based blue colour separation) is a halted, bounded proof of concept, not a finalized atmospheric effect — do not resume tuning it without a new brief. |
| **Megastation landing infrastructure (L1-L4)** | ✓ Done, visually accepted by Timo through 2026-09-11. | Ordinary megastations deterministically compose 1-3 Landing Sites (Small/Medium/Large, Compact-Service/Mixed-Operations/Cargo-Heavy character) on the cavity floor, each with its own apron, service frontage, containers, floodlights, fabricated access and baked-light receivers (L1-L2a). L3a-L3d layer sparse habitation windows, inhabited galleries/facilities, wall/ceiling structural trusses, cable networks, and secondary pipe/vent/hatch/ladder installations onto the bay walls, respecting facility/landing/approach reservations (L3a.1 density follow-up remains explicitly deferred). L4a-L4g add a macro-structural shelf system (Cantilever/Corner/FullSpan/Bookcase) that also carries Landing Sites on its top surfaces, plus shelf-owned safety floods/obstacle beacons. All layers are deterministic, batched, M1-material-backed, and resource-neutral. Landing mechanics, wall/ceiling-site landing, and collision remain deferred. |
| **Bolon megastations (B0-B4a.1)** | ✓ Done, visually accepted by Timo through B4a/B4a.1 on 2026-08-31. This is the accepted Bolon baseline. | Deterministic low-degree molecular graph of 6-12 joined C60 pressure vessels (B1) with vessel-wide surface-history material regions (B2), real hexagonal optical openings with ruby/violet/rare-green illumination (B2a/B2b), and pentagonal reinforcement utilities (B3a). B4a/B4a.1 add one deterministic flyable ambassador bay on a reserved hex face with H1e-style approach beams and a rear visitor-port stub. **Collision remains deferred.** Further foreground Bolon greeble needs a new explicit brief. |
| **Planar world-text geometry** | ✓ Done, visually accepted with L1d/L1d.1 on 2026-09-04. Container text removed in the September generation-performance pass. | `PlanarTextGeometry` remains the sole bitmap-font-to-mesh authority for retained world/station labels (tanks, docking-bay signage, calibration cube, landing pads, KEEP CLEAR/LOADING AREA) and derives a proper-handed glyph-up axis from a caller-supplied normal/reading direction. Shipping containers no longer generate any text geometry, whether free-floating, attached to ordinary stations, or used in megastation districts; a later container overhaul will replace that labelling method. |
| **StationDecorator mechanical split** | ✓ Done, geometry-identity verified. | `StationDecorator.cs` (3199 lines) split into 11 `partial` files by section; pure move, no behaviour change — verified via SHA-256 mesh-hash A/B across 20 seeded stations (528 modules), all identical. |
| **Sun rendering: glare, colour, disc size** | ✓ Done, visually confirmed by Timo — the multi-round disc/glare z-fighting and off-centre "iris" artifact saga is closed ("Its gone, finally :) Good work!"). | Star glow is 5 additive concentric billboards (strengthened from the original 4, tuned as a stack); `SceneLighting.SunColourForStar` derives sun colour from the active star's spectral class at constant target luminance (was a hardcoded constant, never varied); disc radius derives from `Star.RadiusMeters` (was a fixed visual floor) with a per-pixel-minimum floor for very small/distant stars. |
| **Station brightness tuning** | ✓ Done, visually confirmed by Timo ("Looking good") — the station-brightness thread (diagnostic → sun fixes → tuning panel → baked values) is closed. | Root cause of "stations read subdued": decoration (most of a station's visible area) renders at roughly half the brightness of a fully-sunlit bare hull face at the same texture, since decoration multiplies texture × AO-tinted vertex colour while the hull's vertex colour is flat white. `StationBrightnessTuning` (`Inferior.Rendering`) owns a live-tunable decoration-brightness multiplier, variant value floor, compression strength, and saturation falloff, baked to non-neutral tuned defaults (`DefaultVariantValueFloor=0.2`, `DefaultVariantCompressionStrength=1`, `DefaultSaturationFalloff=1`) after Timo's in-engine tuning pass. `StationGenerator.RegenerateTextures` re-derives a station's texture variants live from the current tuning values (Ctrl+F8 panel) without re-running growth/decoration. |
| **Station panel textures + material** | ✓ Done, visually confirmed by Timo. | Per-station-owned texture variants (not a galaxy-wide shared cache) rolled per `(SurfaceTexture, Economy)` pair actually used, seeded from `station.PersistenceId`; each variant gets its own hue/brightness/saturation-jittered palette (`OffsetPaletteForVariant`) so modules on the same station read as genuinely different, not just noise-shifted. Includes a derivative-based bump/specular pass, strength locked at `Whisper` (0.3). |
| **Yagi antenna greeble** | ✓ Done | 5 element types (I/X/O/S/H), 7 base types; straight mast (0.3–1.2 m) + tilted boom (0–25° from normal); O-element discs fully solid (side + cap faces); seeded brightness variation per antenna; connectable for cable system |
| **Station cables / conduits** | ✓ Done | Grid-routed bundles and conduits on module faces; junction boxes; fasteners; edge clamps; parabolic dish and mast antenna bases registered as connectable endpoints; octagonal module side-face cables working (degenerate cap faces guarded at cable call only); muted industrial colour palette |
| **Directional lighting** | ✓ Done, visually confirmed by Timo (2026-07-17) | Phase A lighting-pipeline swap landed (`Docs/station-lighting-pipeline-spec.md`) — see the "Station lighting / shadows" row below for the full write-up. Real-time, per-frame in `LitSurface.fx`; nothing baked into vertex colour except albedo × AO (+ self-illumination floor S in alpha). |
| **Specular highlight (Brief S1)** | Done, visually confirmed by Timo — `Tight` preset (strength 0.5, shininess 96) set as the default | Single-source Blinn-Halfway specular on `LitSurface.fx`'s `DynamicLit`/`DynamicLitShadowed` techniques only — ships, containers, calibration cube, **and station hulls** (box modules + MeshFactory hulls like docking-bay all render through `DynamicLit` too; only station *decoration*, `BakedColorLit*`, stays untouched — confirmed with Timo as in-scope rather than special-cased out, matching `!invariants.md` §13's "no special cases keyed on identity"). Per-pixel `H = normalize(L+V)`, `spec = pow(saturate(dot(N,H)), Shininess)`, gated by `saturate(dot(N,L))` and (on the shadowed technique) the same `StationShadowTerm` the diffuse term uses — a shadowed fragment gets no glint. New `RenderPos` VS interpolant (render-space, i.e. camera-relative, pre-View) carries the surface position `SpecularHighlight` needs for `V`. `EyePositionWorld` is a real shader parameter but is *not* threaded from any caller — `MeshRenderer.SetSpecularParameters` sets it to `Vector3.Zero` internally, since every `World` matrix in this codebase already places geometry relative to the same camera whose `View` looks from `Vector3.Zero` (`Camera3D.ToRenderSpace`/`ViewMatrix`); confirmed by reading `Camera3D.cs` before assuming it, not guessed. `SpecularStrength`/`SpecularShininess` threaded as new required params through `MeshRenderer.DrawDynamicLit`/`DrawDynamicLitRange`/`DrawDynamicLitShadowed` and up through every caller: `SystemSpaceState.Stations.cs` (hull pass, both branches), `.Containers.cs`, `.CalibrationCube.cs`, and `ShipMeshRenderer.Draw` (+ its 4 internal draw helpers) — `Inferior.ObjectDesigner`'s hull-preview tool also calls `ShipMeshRenderer.Draw` and now passes `0f` (Off) explicitly, since it has no preset UI of its own. New `SystemSpaceState.Specular.cs` partial: `SpecularPreset { Off, Subtle, Default, Strong, Tight }`, starts (default) at the `Tight` preset (strength 0.5, shininess 96) — Off's `strength=0` still zeroes the term exactly (provably byte-identical to pre-S1 output, confirmed by Timo), so the preset list itself doubles as the on/off toggle. **`K`** cycles presets (grepped free — every letter except B/I/J/K/O/P/U/Y and every F-key 1-12 already bound at least once; a fresh key rather than another F6/F7 modifier, since this is an unrelated debug family), publishing the active preset + strength/shininess via `SystemMessage`. **Two judgment calls made explicit, not silently decided:** (1) specular is *not* gated by `EclipseFactor` — S1's formula only gates on sun-facing and shadow, so an eclipsed sun would still show a glint today; `EclipseFactor` is always 1.0 until Phase E anyway, revisit together. (2) emissive cockpit parts (canopy/internal glow) get no visible specular contribution as a side effect of `SunColour` already being passed as `Color.Black` for those draws — not a special-cased skip, falls out of the existing emissive gating. **Visually confirmed by Timo**: specular-off byte-identical, glint correctly tracks the camera (not the sun) orbiting a container/ship, no glint on shadowed faces, `Tight` read as nicest by far on the calibration cube/container/ship hull ("looks nicest by far") over Off/Subtle/Default/Strong. Non-goals held: no station-decoration specular, no bump/normal perturbation, no environment/Fresnel/metalness/second light, no albedo tint, no diffuse/ambient/AO/shadow/eclipse-term changes. |
| **Animated glow lights** | ✓ Done | `StationLightInfo` with Rate/Phase/LightPattern; `ComputeGlowIntensity`; strobe, pulse, heartbeat patterns; aviation warning lights on tall structures |
| **Targeting system** | ✓ Done | 'C' key + click targeting; `TargetingSystem` class; HUD brackets; `ProjectToScreen` fixed for render-scale 1e-9 |
| **Planetary flight (`FlightMode`)** | ✓ Done (Brief E overhaul) | `FlightMode { Docked, SystemNewtonian, SystemSlipstream, AtmosphericNewtonian, AtmosphericSlipstream }`; auto-detect via nearest body altitude; force-based atmo physics (gravity, drag, lift); Flight Assist (V), Slipstream/mode toggle (G), X-Stop (X), engine harmony (scroll) |
| **SystemNewtonian flight model** | ✓ Implemented at `7a8ece9`; in-engine harmony acceptance pending | Installed-engine harmony owns both thrust output and speed ceiling; the old global 10-gear speed table is removed. Approach-to-ceiling taper still scales force, X-Stop brakes to reference-body velocity, and Slipstream exit auto-selects the lowest harmony containing exit speed. Mixed-engine ship ceiling is the lowest operational engine ceiling. |
| **Engine harmonies / shared translation envelope** | ✓ Implemented at `7a8ece9`; tests pass, in-engine acceptance pending | Each `EngineInstance` owns selected harmony `1..count`; shared scroll commands remain simulation-owned. Mule/Needle/Atlas provisionally use 8/16/10 steps, 0.10 minimum thrust, and 50–25,600 m/s endpoints. The shared quadratic curve scales every directional maximum and rotational torque positively. Longitudinal/lateral/vertical commands share one normalized envelope evaluated per installed engine; reverse/lateral/lift are definition-owned forward-thrust fractions. `R/F` use lateral-strength vertical authority, while `Space` selects stronger positive lift without stacking. Asterisk efficiencies remain hull-owned. F2 shows harmony, curve, multiplier, ceiling, directional maxima, allocation, applied force/acceleration, and diagnostic hover estimates. Fuel, gravity/hover assist, rotation-envelope competition, heat, and power allocation remain deferred. |
| **Assisted rotational physics** | ✓ Implemented, tests pass, in-engine acceptance pending | `Ship.AngularVelocityLocalRadPerSec` maps X/Y/Z to pitch/yaw/roll. Cached gameplay-owned configured bounds include hull plus installed engine/cockpit geometry. Three cuboid scalar inertias produce axis acceleration from effective installed torque; normalized input requests the retained 1.4 up-pitch / 1.0 down-pitch / 1.0 yaw / 1.5 roll rad/s target limits. Harmony-scaled available torque accelerates and brakes angular velocity without passive damping or overshoot; orientation integrates a normalized local axis-angle quaternion. Maximum authored torque remains Mule 0.60 MN m, Needle 1.05 MN m, Atlas 90 MN m. F2 diagnostics publish/display bounds, inertia, torque, acceleration, angular velocity, target, and assist ON. Flight-assist-OFF torque control, full inertia tensor, component mass positions, cargo, and centre-of-mass pivot remain deferred. |
| **Afterburner (SystemNewtonian)** | ✓ Done, unverified in-engine | `Z` (rising edge, SystemNewtonian only, no re-trigger while active) engages 2s of constant forward acceleration at `FlightConstants.AfterburnerAccelMultiplier` (5×) the configured ship's current harmony-scaled installed-engine forward force divided by current mass — not tapered by the harmony speed ceiling, not WASD-steerable (`TickNewtonianPhysics` early-returns before the WASD/X-Stop block while active). `XStopToggle`/`SlipstreamToggle` input is gated (`&& !_afterburnerActive`) in `SpaceSimulation.TickPhysics`; the `H` hyperspace trigger is gated separately on the main thread (`SystemSpaceState.HandleKeyboard`) via `ShipSnapshot.AfterburnerActive`. Mouse pitch/roll and A/D yaw stay responsive; while active, small random pitch/yaw jitter perturbs the assisted target and remains torque-limited. |
| **SystemSlipstream flight model** | ✓ Done | 10-harmonic log-scaled table (1 km/s – 30 Gm/s); smooth-step ramp between harmonics; clunk roll animation (Newtonian only); `ComputeProximityScale()` cubic speed dropoff from 100 km; planet dropout at 200 km alt; station dropout at 20 km with an engine-harmony-derived Newtonian exit cap. |
| **LKM station zones** | ✓ Done, previous behavior visually confirmed by Timo; harmony-derived limits pending acceptance | 3 concentric zones (8 km / 2 km / 500 m) with per-zone maximum harmony index; 6-second compliance window; violation flag stub; forces Slipstream exit on zone entry with a ceiling resolved from installed engines at the permitted harmony. Station proximity used for LKM/slipstream is computed on the simulation thread from canonical `Ship.Position`, `GameClock.SimTime`, and installed `StarSystem`. `ShipSnapshot` uses a post-physics proximity sample for published LKM zone/max harmony while pre-physics LKM state remains the enforcement/compliance input. |
| **Simulation world-state ownership cleanup** | ✓ Done (targeted phases) | Camera position no longer affects physical reference-frame selection; reference-frame source/velocity are simulation-owned and published via `ShipSnapshot`; `Ship.Position` and `GameClock.SimTime` no longer round-trip through Main in `WorldSnapshot`; `Star`/`StarSystem` are installed explicitly on system transition instead of resent every frame; debug-camera F11 return snaps camera to ship instead of teleporting ship. Mid-session `EnterSystem(...)` now recomputes the main-side ecliptic transform after generating the new system, fixing station render/LKM mismatch confirmed by Timo. Remaining teleport debt: `TeleportShip` still means zero absolute velocity and applies after `UpdateEnvironment`, producing one stale-environment tick. |
| **Flight HUD** | ✓ Done | Mode / engine harmony / LKM / X-STOP indicator line; `Topics.Flight.*` DataBus topics; clunk camera-space roll (view-space multiplication, no planet-glue) |
| **Keplerian orbital mechanics** | ✓ Done | Full orbital elements (`e`, `i`, `Ω`, `ω`, `M₀`) on `OrbitalBody`; `ComputePosition` + `ComputeVelocity`; Newton solver for eccentric anomaly; moons/asteroids/stations keep circular rail |
| **PlanetData + PlanetFactory** | ✓ Done | `PlanetType`, `AtmosphereCompositionType` enums; `PlanetData` record with physical/atmosphere/surface data; `PlanetFactory` procedural generation; per-tick planet orientation update in sim |
| **Reference frame fix** | ✓ Done | On atmosphere entry, planet orbital velocity is subtracted from `ship.Velocity` (→ planet-relative); position integration adds `_atmosphericPlanetVelocity` to keep galaxy position tracking. Restored on exit. Physical reference-frame source/velocity selection now runs in `SpaceSimulation` from sim-owned ship position, sim time, installed system context, and sensor world data; atmosphere mode reports zero reference velocity because ship velocity is already planet-relative. |
| **PlanetaryCoordinateSensor** | ✓ Done | `Inferior.Gameplay/Sensors/`; publishes `PlanetCoord.*` topics each tick in atmosphere: Altitude, Latitude, Longitude, Heading, GroundSpeed, VerticalSpeed, Temperature. Topics added to `Inferior.Core/DataBus/Topics.cs`. |
| **Ground radar HUD panel** | ✓ Done | 8-row panel (ALT/VS/LAT/LON/HDG/GS/TEMP/PRES) in `DrawAtmosPanel()`; PRES shown in green when ≥ 0.1 bar (Slipstream threshold); subscribes/unsubscribes to `PlanetCoord.*` on state enter/exit. |
| **DriveInstrumentPanel** | ✓ Done | Right cockpit-rail wing; DRIVE header + mode label; Newtonian: HARM/CEIL/FWD/REL rows (X-STOP overlay); Slipstream: HARM/SPEED rows; FUEL/PWR/HEAT stub bars; `Topics.Flight.*` DataBus driven. |
| **LedIndicator control** | ✓ Done | Round/square lamp; colour ranges; variable blink (BlinkClock global); exponential brightness easing (k=60, ~50 ms); stopping mode LED in HUD (amber, LabelAnchor.Bottom, subscribes to `Topics.Flight.XStopActive`) |
| **CockpitRail notch connectors** | ✓ Done | Full-rect minus top-right notch (A→B horizontal + B→C diagonal); LED centered in lower-outer area; hStep/dz computed from LED size (no named constants); STOP (amber, round, left) and WARN (green/yellow/red/blink-red, round, right) LEDs in connectors; `Topics.Ship.WarnLevel` added, stubbed at 0.0 |
| **Checkerboard planet sphere** | ✓ Done | Per-planet `VertexPositionColor` sphere (128×64 segments) built in `BuildPlanetSphere()`; 5°×5° cells with type-specific colour pairs (7 `PlanetType`s); pole caps; equator stripe; pre-baked directional lighting; rotates via `body.Orientation`. |
| **GeometryBuilder** | ✓ Done | `Inferior.Rendering/GeometryBuilder.cs`; `AddConvexFace` / `AddFace(outwardNormal)`; winding auto-corrected from centroid or explicit normal; `BuildDynamic` (VertexPositionNormalColorTexture since lighting-pipeline Phase A, White baked, flat normals) and `BuildBaked` (VertexPositionColor, currently no callers). |
| **MeshRenderer** | ✓ Done | `Inferior.Rendering/MeshRenderer.cs`; draws over the shared `LitSurface.fx` effect (lighting-pipeline Phase A) — `DrawDynamicLit` (DynamicLit technique) and `DrawBakedColorLit` (BakedColorLit technique); explicit `CullCounterClockwiseFace`. |
| **Container rendering / W1 world objects** | ✓ Implemented and visually confirmed by Timo on 2026-10-01, including flicker-free pursuit 50 km from the station and W1g-C orbital behavior | Free containers are simulation-owned `WorldObject`s with stable IDs, double-precision pose/velocity, immutable `ShippingContainer` domain data, and a main-thread GPU cache keyed by ID. Translational motion now uses collision-free semi-implicit Euler with W1g-C rail-coherent gravity; angular integration remains unchanged. Jolt, collision response, attachments/reference frames, and W1b remain deferred. `SpaceSimulation` publishes exactly one immutable `SimulationPresentationSnapshot` at the completed-tick boundary, containing coherent tick/time ship and world snapshots; `RebuildWorldObjects` only rebuilds simulation state and cannot publish out of band. `SystemSpaceState.Update` reads that envelope once and derives both camera/ship and containers from it. Debug assertions, synchronous coherence coverage, and a real-background-simulation repeated-read probe guard the boundary. |
| **W1g-C rail-coherent free-object gravity** | ✓ Implemented, test-verified, and confirmed in-engine by Timo on 2026-10-01 | `StarSystem` now owns the recursive contract `parent rail acceleration + parent-relative point-mass acceleration`; a null dynamics parent denotes the star. `SpaceSimulation` separately owns each object's `DynamicsParent`, initialized from a source station's orbital parent and selected independently of X-Stop/reference logic with a scale-free 0.90-enter/1.10-exit Hill-radius Schmitt band. The object-state timestamp is retained explicitly because `GameClock` advances before physics. Free objects integrate `v += a*dt`, then `p += v*dt` in double precision. Station-local spawn offsets are oriented consistently and inherit station centre velocity plus `omega x r`; no explicit release impulse exists in W1. A zero-offset 60 Hz probe measured 1.033 m at 10 min, 6.532 m at 1 h, and 61.287 m at 6 h versus 123.006 m at 30 Hz after 6 h. `GravityCalculations.GravityAt` remains the separate all-body sensor/control query; its 1,000 km cutoff and the zero-speed angle-normalization bug remain unresolved follow-ups. |
| **Calibration cube** | ✓ Done, visually confirmed by Timo | `SystemSpaceState.CalibrationCube.cs` (Brief-StarterAndTestProps Task 3) — 10 m lighting test card near the starter station: six flat axis-coded face albedos (+X red / -X dark red / +Y green / -Y dark green / +Z blue / -Z dark blue) with white "+X"/"-X"/... labels (`ShippingContainerFactory.AddTextGeometry`; added a `+` glyph to `BitmapFonts`). Anchored **station-relative, translation only** (live station position + fixed galaxy-space offset each frame, no station rotation applied), captured once at a `RelocationSequence`-gated moment, 100 m in front of the starter spawn pose; orientation on rails via the same `RailsOrientation` helper as containers, ~0.05 rad/s spin. Same `DrawDynamicLit` rendering path, no special-casing. **Three placement bugs found and fixed before first sighting:** (1) capture from the first non-null snapshot read pre-relocation ship state — fixed with sim-published `ShipSnapshot.RelocationSequence` (also hardened `_waitingForStationRelocationSnapshot`'s identical latent race); (2) absolute universe position fell tens of km behind the orbiting station within seconds — fixed by station-relative anchoring; (3) station position at capture was evaluated at the previous frame's `_gameTimeSeconds` while ship position came from the current snapshot — during heavy startup frames this diverged by hundreds of ms (~tens of km at orbital speed) — fixed by evaluating at `snap.SimTime` (position and time from the same snapshot), with a sanity warning if the offset exceeds station radius + 2 km, and the capture diagnostic published as a HUD `SystemMessage` (console-only logging is invisible in a windowed game). |
| **Starter system/station selection** | ✓ Done | `Inferior.Galaxy.StarterSystemSelector` (Brief-StarterAndTestProps Task 1) replaces two independently-duplicated nearest-G/K-star implementations (`InferiorGame.FindStartStar`, `GalaxyMapState.FindStartingSystem`) and the by-name (`"Far Station"`) starter-station lookup, which broke the moment the seed or galaxy changed. `SelectStar`: nearest G/K star to galactic origin among the 200 nearest candidates whose generated system has ≥3 stations, falling back to the plain nearest G/K star with a logged diagnostic if none qualify. `SelectStarterStation`: largest `StationSize` within that system, tie-broken by ordinal `PersistenceId`. Tests: `StarterSystemSelectorTests.cs` (determinism, station-count floor, size/tie-break ordering), `StarterStationRelocationTests.cs` updated off the name dependency. |
| **Screenshot capture** | ✓ Done, confirmed working by Timo (incl. clipboard paste) | `Inferior.Game/Platform/HostServices.cs` (Brief-StarterAndTestProps Task 4) — the home for host-system/OS-specific concerns going forward. `SaveScreenshot(GraphicsDevice)`: `GetBackBufferData` synchronously on the render path, PNG encode + file write backgrounded via `Task.Run`; saves to `Screenshots/` next to the executable as `yyyyMMdd_HHmmss_fff.png`, logs the path to console; also places the image on the Windows clipboard (CF_DIB via P/Invoke — BGRA bottom-up conversion, handle ownership transferred on successful `SetClipboardData`) so screenshots can be pasted directly into chat for AI analysis. Trigger: Ctrl+C rising edge, detected globally in `InferiorGame.Update` (same chord-detection shape as `StationCycleController`'s Ctrl+F12), captured at the end of `Draw()`. **Flagged, not silently assumed:** the brief claimed no existing Ctrl+C binding conflict — false, `Inferior.UI/Controls/TextBox.cs` already binds Ctrl+C to `CopySelection()` while a TextBox has focus. Implemented as specified anyway (global, focus-independent); both firing together is harmless but is a real collision, not hypothetical. Workaround for OS-level screenshotting misbehaving while the game runs (diagnosis of that bug out of scope). |
| **Type-1 ship hull** | ✓ Done | 31-face hull + hex nacelles + pylons; dynamic lighting; third-person camera (F3); drawing owned by `ShipMeshRenderer` (`Inferior.Rendering`) |
| **Physical cockpit mounts / installed cockpit** | ✓ Done; visually confirmed by Timo (2026-07-19), except revised light controls | `Docs-ai/ship-cockpits.md` is the active authority and supersedes the old hull camera-offset design. `Inferior.Gameplay/Cockpit/` defines mount/module data, registry, installation rotation, runtime light state, presentation snapshot, and module-owned Aries geometry/material groups. Aries has one hull-owned C2 top mount (`type-1.cockpit.top.01`); `ShipBuilder` installs `aries-civilian-canopy-cockpit` by default. The simulation-owned ship publishes both cockpit root and module camera poses. `ShipMeshRenderer` renders the installed cockpit in chase/orbital view from the root pose; the old hull-authored cockpit-like surfaces are ordinary armour panels, so there is one visual owner. First-person own-ship geometry remains hidden. The HUD reticle now projects ship-local −Z from the cockpit camera origin through the active view/projection, making the accepted authored 3° inward camera yaw visible as the intended reticle offset; behind-camera and viewport-edge behavior are covered. `InstalledCockpitRecord` persists mount, definition, rotation, and light state; older Aries records with no cockpit data receive the hull default. Canopy/internal light Set/Toggle commands drain through `CommandBus` on the simulation thread and drive cockpit material state. Debug controls were revised after Ctrl+F1 produced no visible result for Timo: `F1` toggles canopy lights (`Ctrl+F1` remains an alias), `Shift+F1` toggles internal lights, and the HUD reports explicit on/off state. The revised controls/light appearance still need an in-engine confirmation. Build is clean; 245 tests pass, including cockpit transforms/persistence/commands/presentation geometry, reticle projection, and debug input edges. |
| **Authored flyable hulls / player ship cycle** | ✓ Done through Cosmo/Antega; previous maximum-output translation visually confirmed, Cosmo build-tested but not visually accepted; harmony/lift acceptance pending | Aries (`type-1`), Cosmo (`cosmo`), Asterisk (`asterisk`), Beren (`beren`), and Antega (`antega`) are registered semantic hulls using the same generic composite renderer and stable cockpit `NEXT SHIP` cycle. Cosmo is the new ~8 m no-cargo sport small-class hull: 12 t hull, centred C1 top cockpit, tapered three-ring octagonal body with flatter underside, and a single Needle H2 above/behind the cockpit on a 1.5 m dorsal strut (temporary use of Needle until a top-mount engine exists). Installed Mule, Needle, and Atlas instances author mass, harmony, directional fractions, thrust, and torque. `Ship.Mass` includes engine dry mass and the transitional 1,200 kg reactor contribution. Current max-forward engine thrust is Mule 780 kN, Needle 939 kN, Atlas 17.926 MN; speed ceilings remain unchanged at 50-25,600 m/s. At maximum harmony, forward/lateral/lift acceleration is Aries 20.0/10.0/15.0 m/s², Cosmo 47.42/23.71/35.57, Asterisk 37.5/18.75/28.125, Beren 20.0/10.0/15.0, and empty Antega 20.0/5.0/10.0 (1.020 g diagnostic hover maximum). Asterisk and Cosmo own 0.75 forward, 0.75 maneuvering, and 0.60 rotation efficiencies. Ship cycling preserves angular velocity and applies the selected shared harmony within the replacement engines' ranges. Cargo mass and centre-of-mass work remain deferred. Stable harmony/shared-thrust checkpoint: `7a8ece9`; 5x thrust retune verified with `ShipPropulsionTests` 31/31 and `dotnet build Inferior.slnx` clean; Cosmo verified with focused hull/cycle/cockpit tests and solution build, pending in-engine visual/handling acceptance. |
| **Object Designer / Beren JSON authoring** | Architecturally proven; visually functioning; usability not accepted | `Inferior.ObjectDesigner` is a standalone MonoGame + `Inferior.UI` executable for Beren authoring. `Assets/Ships/beren.ship.json` is the source asset for Beren; `BerenHullDefinitionFactory` is a thin loader-backed adapter using `Inferior.Gameplay/Hull/Authoring` DTO/load/validate/convert code. The designer opens Beren by default, uses the shared semantic hull/engine/cockpit rendering path, and now has a UI-owned side-by-side shell: top menu/toolbar, left 2D editor, right 3D render-target preview, collapsible properties/diagnostics, and status bar. The rendering architecture is proven: the 3D preview is prepared into a pane-sized render target before the backbuffer clear/UI pass, then sampled by the perspective surface through ordinary SpriteBatch UI composition; the 2D editor remains a clipped custom primitive surface; overlays draw last. The custom-content helper restores render targets, viewport, scissor, rasterizer, blend, depth/stencil and sampler state. A UI hardening pass added structural and rendered-output tests for panel traversal, layout, clipping, z-order, overlap hit testing, overlays, custom rendering, render-target restoration, basic controls, and Object Designer-like composition. Menus live on `UIManager`'s overlay layer, projection/constraint buttons use authoritative `ChoiceGroup<T>` values (`Plane` replaces the ambiguous second `View`), disabled controls are not hit-test targets, and `OverflowMode.Visible` children can be hit outside parent bounds when no clipping ancestor blocks them. Editing can load Beren from JSON, select semantic vertices, marquee-select, edit numeric active-vertex coordinates, apply view/X/Y/Z/active-face-plane constraints, show incident-face diagnostics, pan/zoom/fit the 2D view, orbit/pan/light/zoom the 3D view, update the 3D preview after valid geometry edits, maintain command history/dirty state, save, and reload. Invalid in-memory geometry is expected authoring state: structured diagnostics are retained, save returns blocked instead of throwing through the UI, and the preview keeps the last renderable hull. The tool is still rough and unsuitable for serious hull production: active-face-plane constraint behavior is unclear or incorrect; selected-button border state is visually misleading despite the LED/group state; dragging a multi-vertex selection currently moves only one vertex; substantial editing-workflow refinement remains; full functionality review is pending Timo's later workout. Test ownership was split into `Inferior.ObjectDesigner.Test`, `Inferior.UI.Test`, and `Inferior.Gameplay.Test`; full Debug tests and Release build pass. |
| **`SystemSpaceState` file structure** | ✓ Done | Split into a `partial class` across `Inferior.Game/States/`: primary `SystemSpaceState.cs` (fields, ctor, `OnEnter`/`OnExit`/`OnResize`/`Update`/`Draw`/`HandleKeyboard`) plus `.Stations.cs`, `.CelestialBodies.cs` (now nearly empty — one Stations-owned texture helper left), `.Skybox.cs`, `.Ship.cs`, `.Targeting.cs`, `.Helpers.cs`, `.Containers.cs`, `.CalibrationCube.cs`, and `.Shadows.cs`. `.Hyperspace.cs`/`.Hud.cs` were deleted once their contents fully moved to `FlatHyperspaceController`/`CockpitUI`. |
| **`FlatHyperspaceController`** | ✓ Done | `Inferior.Game/Hyperspace/`, alongside `HyperspacePlane`/`FlatHyperspaceConstants`/`IHyperspaceSheetRenderer`; owns flat-hyperspace flight (preamble alignment, travel, drop-out, overlay); `Camera3D`/`Star`/ship snapshot always passed per-call, never stored (camera can be reassigned via debug Home-key reset); `EnterSystem` world/skybox swap stays on `SystemSpaceState`, handed in as an `Action<Star, DVec3, Quaternion, FlightMode>` callback. |
| **`BusSubscription<T>`** | ✓ Done | `Inferior.Core/DataBus/`; `IDisposable` wrapper pairing one `Bus<T>` subscribe/unsubscribe, so subscriptions collect into a `List<IDisposable>` and tear down in one loop instead of 15 hand-paired named fields. Gravity direction X/Y/Z subscriptions stay on `SystemSpaceState` for cockpit direction balls; `UpdateReferenceFrame` no longer reads them from Main. |
| **`CockpitUI`** | ✓ Done | `Inferior.Game/UI/`, alongside `DriveInstrumentPanel`/`RadarDisplay`/`LandingRadarPanel`/`DockingInstrument`/`CockpitRail`/`HudAlertDisplay`/`LedIndicator`/`SpectrumGraph`; owns the entire cockpit instrument/HUD tree (`UIManager`, panels, meters, dir-balls, radar displays), split into `.cs`/`.DirectionBalls.cs`/`.Targeting.cs`/`.Hud.cs`; takes borrowed dependencies plus `galaxyToEcliptic`, simulation shield-request, and simulation ship-cycle callbacks rather than owning coordinate-transform, shield, or live-ship authority. The CTRL panel contains the accepted `NEXT SHIP` button. `FeedRadarContacts`/`UpdatePadTargetPosition` stay on `SystemSpaceState`, calling `CockpitUI.NotifyRadarContact`/`NotifyRadarContactLost` where they need the cockpit direction ball. |
| **`SpritePrimitives`** | ✓ Done | `Inferior.UI`; `DrawText`/`DrawRect`/`DrawRectBorder` promoted out of per-state duplicates into one shared static helper; used by `CockpitUI` and `SystemSpaceState.Helpers.cs`. |
| **`CelestialBodyRenderer`** | ✓ Done, known planet gap | `Inferior.Rendering`; owns star/planet body+glow+atmosphere drawing, orbit rings, and the underlying sphere/glow/atmosphere GPU meshes. Its planet-sphere lighting bake needed `SceneLighting`, which moved from `Inferior.Game` down to `Inferior.Rendering` as part of this extraction (`Inferior.Rendering` can't reference `Inferior.Game`). `Dispose()` now frees per-planet sphere buffers on `OnExit` — previously leaked, accumulating for every system visited in a play session. **Known gap:** mid-session `EnterSystem` still does not rebuild planet spheres. Station visuals no longer share that gap: system change invalidates the resident station package and rebuilds the lightweight station visual catalogue. |
| **`RingPrimitive`** | ✓ Done | `Inferior.Rendering`; small shared ring-mesh utility extracted from the old local ring-draw methods; used by both `CelestialBodyRenderer` (planet/moon orbit rings) and `SystemSpaceState.Stations.cs` (station orbit rings, which build their own compound world matrix first and need the plain draw overload, not a scale-only one). |
| **`SkyboxRenderer`** | ✓ Done | `Inferior.Rendering`; `Build` (static)/`Load`/`Draw`; `Load` runs from both `OnEnter` and `EnterSystem`, so — unlike `CelestialBodyRenderer` above — the skybox correctly rebuilds on a mid-session system change. Star-hover/click targeting logic and `_targetableStars` stay on `SystemSpaceState`; the hyperspace-mode draw guard moved to the `SystemSpaceState.Draw()` call site since `Inferior.Rendering` can't see `Inferior.Game.Hyperspace`. |
| **`ShipMeshRenderer`** | ✓ Done | `Inferior.Rendering`; owns the ship hull/nacelle/pylon meshes (via `Type1HullFactory`) and their drawing; shares the single `MeshRenderer` instance with debug test containers (borrowed via constructor, not owned — `SystemSpaceState` still disposes it). `Draw` takes the already-rolled view matrix as an explicit parameter to preserve the clunk-roll fix below. Camera-control/spawn-orientation math (`UpdateThirdPersonCamera`, `QuatLookAtWithUp`, `QuatLookAt`) stays on `SystemSpaceState`. |
| **Clunk-roll view-matrix bug** | ✓ Fixed | The gear-shift/harmonic "clunk" camera roll is applied once per frame onto the shared `BasicEffect.View`. Several call sites independently re-derived the raw, un-rolled `_camera.ViewMatrix` instead and so stayed visually fixed during a clunk: own-ship third-person mesh, debug test containers, targeting brackets (incl. containers), the locked hyperspace-target skybox ring, station dot markers, station nav-light/warning-strobe glow, planet atmosphere billboards, plus skybox star hover and "C"-key target selection. All now read the already-rolled matrix. `DrawStarGlow3D`'s behind-camera cull check was checked and confirmed not affected by roll. |
| **Station display-position separation (`SystemMapState`)** | ✓ Done, pending user visual confirmation | At high zoom a station's true orbital position could sit close enough to its parent's dot to overlap and become unclickable (unlike moons, whose real orbital radius is usually large enough that this wasn't visible). New `GetStationDisplayScreen(station)` nudges the station's own screen marker away from its parent along the true offset direction whenever the true screen distance is below `parentVisualRadius + stationDotRadius + 10px`; used by `DrawStations`, `DrawStationNames`, `HitTestStation`, and `HandleRightButton`'s station loop. `DrawOrbitRings`'s orbit ring is untouched — still drawn at the true orbital radius around the true parent position, per brief (only the dot/label/hit-test moves, not the ring). Parent-position resolution (handling the one level of grandparent indirection a moon needs) was already duplicated between `GetStationSystemPos` and `DrawOrbitRings` — factored into a shared `GetOrbitalBodyPos`/`GetStationParentPos`, no behavior change there. Also de-duplicated the star-radius formula (`StarVisualRadiusPx`, shared by `DrawStar` and the new separation calc) and the station-dot-radius switch (`StationDotRadius`, shared by `DrawStations` and the new separation calc). |
| **`docking-bay` station module** | ✓ Done, visually confirmed by Timo (station panel, display-position separation, and afterburner all reported working well in the same manual test pass). | First hollow station module — ships fly inside through a framed door on the -Z face of a box hull `DockingBayHull.cs` builds itself (chamfered walls, door frame, throat, interior walls), attached via a pre-growth step in `StationGenerator.Run()` with a reserved approach-corridor volume so nothing else grows in front of the door. Pad-driven sizing (`DockingBayLayout.Compute`) derives envelope/door dimensions from a seeded pad mix rather than a fixed size; the interior gets a door-proximity/overhead/corner-noise ambient-lighting gradient since the sun rarely reaches inside directly. `SystemMapState` shows a station info panel (name, size class, orbit, bay/door dimensions) on hover/click. |
| **Station navigation QoL** | ✓ Done | New games start near the starter station selected by `StarterSystemSelector` (see row above; 500 m surface stand-off). Station-relative relocation is simulation-owned (`SpaceSimulation.RequestStationRelocation`), addressed by station `PersistenceId`; applies a surface stand-off, matches destination reference-frame velocity, and faces the ship toward the station. System-map arrival (2 km stand-off, `SystemMapStationArrivalStandOffMeters`) and the debug station-cycle control (Ctrl+F12 rising edge, `StationCycleController`) use the same canonical relocation path — one operation, not parallel implementations. |
| **Flight controls QoL** | ✓ Done | Harmony selection may be changed during slipstream acceleration; X-Stop may be selected during afterburner (selection does not cancel the burn; damping becomes effective after afterburner thrust completes). Tests: `SlipstreamHarmonyRetargetingTests`, `XStopAfterburnerTests`, `StationCycleControllerTests`, `StarterStationRelocationTests`. |
| **Station lighting / shadows** | Phases A/B/C ✓ Done, visually confirmed by Timo (2026-07-17). **Phase D (FocusMap two-tier) abandoned** — hit an unresolved phantom-shadow bug across 5 measurement rounds, frozen on `feature/lighting-pipeline-phase-a` (tip `5fec418`), not merged, not revived. | One `SurfaceFormat.Single` StationMap per frame for the nearest/resident station (`Inferior.Game/Content/Effects/ShadowCaster.fx` + `SystemSpaceState.Shadows.cs`), `CullNone`, light camera fitted from real caster geometry bounds (`_shadowCasterHullBounds` ∪ `_shadowCasterDecoBounds`). Resolution is per-station-size-class (`StationShadowMegaBreakpointMetres`=1500m): `StationShadowMapSizeStandard`=8192², `StationShadowMapSizeMega`=8192² — the original 16384² megastation target caused a repeatable 1.7-4.2 km yaw/roll stutter band; reduced to 8192² and visually confirmed fixed by Timo, both classes now seen in-engine. Manual PCF soft edges (`ShadowKernelRadius`, Shift+F6 to cycle Off/3x3/5x5) default to 5x5, picked over 3x3/Off at both a typical and a mega station. Casters = module hull (box modules via `BuildHullMesh`; any `MeshFactory` module via its own separate hull mesh, general condition not a docking-bay special case) plus decoration gated by `StationDecorator.DecorCastingPolicy` — Pipes/SurfacePipes/PipeBrackets, Tanks/Containers/Greebles/Chimneys/VentGrilles/SolarPanels, Dishes/Antennas, and Windows/Hatches cast; PanelSeams/EdgeTrim/Cables/Lights/Glass/LandingPadMarkings don't (each with a WHY comment in the table itself) — plus dedicated `MegastationCasterClasses` (Infrastructure/MegaGreeble/Fabric/ServiceChannel/Interior "Major" classes) covering the native megastation presentation layers. A post-composition safety net warns via `SystemMessage` if any module ends up with no hull caster at all. Diagnostics: F6 delta view, F7 binary view, F8 overlay, F9 freeze, Ctrl+F6 caster-stage cycle. **Known in-spec artifact:** free-floating objects (ship, rails containers, calibration cube) don't cast or receive station shadows yet — deferred, no brief written. |

---

## Game states

Implemented (3):

| State | Class | Purpose |
|---|---|---|
| `GalaxyMap` | `GalaxyMapState` | Top-level galaxy overview, star selection |
| `SystemMap` | `SystemMapState` | 2D orbital map of selected star system |
| `SystemSpace` | `SystemSpaceState` | In-system 3D flight, including atmospheric flight |

**Architectural note — FlightMode, not separate states:**
Atmospheric flight is a `FlightMode` enum within `SystemSpaceState`, not a separate
`GameState`. The sim thread and all ship state run continuously through the transition.
`FlightMode` controls which forces the sim applies and which render passes are active.

```csharp
public enum FlightMode
{
    Docked,
    SystemNewtonian,          // Engine-harmony-ceiling force-based Newtonian
    SystemSlipstream,         // Harmonic warp-speed flight
    AtmosphericNewtonian,     // Force-based atmospheric (gravity, drag, lift)
    AtmosphericSlipstream,    // High-speed atmospheric mode
}
```

Planned future GameStates (not yet designed or implemented):

```csharp
enum GameState
{
    GalaxyMap, SystemMap,
    HyperspaceEntry, Hyperspace, HyperspaceExit,
    SystemSpace,   // all FlightMode variants run within this state
    Surface,       // on foot — future
    Docked
}
```

`PlanetApproach` and `Atmosphere` have been removed as separate GameStates.

Navigation flow (current): Galaxy map → (double-click star) → System map → (double-click body) → System flight, spawning near the selected body.

---

## What is in progress

### Projected surface markings — implemented, builds, automated tests pass; NOT yet visually confirmed by Timo

First generic projected surface marking / decal system: text or graphics defined in a 2D
projector frame, applied across arbitrary receiver geometry without modifying that geometry.
Proof case: "TEST 123" projected across a shipping container's Z+ long face (the one with real
seeded inset cells — Y+/Y- are plain flat panels, see `ShippingContainerFactory.
BuildLongFaceInsets`). This is the intended replacement substrate for the container lettering
that was removed when text-as-thousands-of-quads was dropped (see that same comment) — not
wired back into containers yet, just proven capable of crossing depth changes.

**Generic engine, `Inferior.Rendering` (no knowledge of containers/ships/stations):**
- `SurfaceMarkingProjector.cs` — `readonly record struct`: Origin/Right/Up/Forward frame,
  Width/Height/Depth, AtlasRegion (UV sub-rect of a shared atlas), Tint. `Create` derives a
  validated proper-handed frame from a forward (projection) direction + an up-reference, the
  same idiom as `PlanarTextGeometry.DeriveFrame`.
- `SurfaceMarkingGeometry.cs` — `Project(projector, receiverVertices, receiverIndices,
  isReceiverTriangle?)`: for each eligible receiver triangle, transforms into projector-local
  (u,v,w), Sutherland-Hodgman clips against the width/height/depth volume, fan-triangulates the
  surviving polygon, generates atlas UVs, and preserves the receiver's own per-triangle flat
  normal and vertex-order winding exactly (no global CW/CCW assumption — clipping/triangulation
  never reorder, so output winding matches whatever the input triangle's was). No
  incidence-angle cutoff, deliberately: a wall perpendicular to the primary marking plane still
  receives geometry (verified by test, not just claimed) — its u/v naturally goes ~constant in
  one axis, which is the intended "belongs to the object's surface" look, not a flat floating
  image. `isReceiverTriangle` is the receiver-selection hook the design calls for, deliberately
  "accept everything" (null) for containers, since every container triangle is a valid receiver
  today — no container-ID-specific behaviour, no semantic filtering built before a real need
  exists for it (ships/stations with glass/windows/cables will need one later).
- `MeshRenderer.DrawDecalLit` + `LitSurface.fx`'s new `DecalLit` technique/`PS_DecalLit`: same
  ambient+N·L lighting model as `DynamicLit` (the marking is never self-lit, follows the
  receiver's own lighting), but outputs the sampled atlas texture's real alpha instead of
  `DynamicLit`'s hard-coded 1.0, so ordinary GPU alpha blending does the work — transparent
  atlas texels reveal the receiver normally. Z-fighting: reuses the *existing*
  `PresentationDepthBias` shader mechanism (already proven for H1's exact-coincident-surface
  case, `SystemSpaceState.H1CoplanarOverlayClipDepthBias`) rather than a vertex-normal offset —
  the brief's preferred first option, tried and (per the shader math) expected to be sufficient
  without needing the normal-offset fallback.

**Container-specific placement (the only container-aware code in the whole pipeline),
`Inferior.Game`:**
- `TextMarkingAtlas.cs` — builds/caches one shared RGBA `Texture2D` per (text, pixelScale) from
  the existing `TextPainter`/`BitmapFonts` (no new font code). RGB=white glyph, alpha=coverage.
  One texture total for "TEST 123" — every container's decal samples the same instance, no
  per-container or per-object texture upload. Simplification flagged in the file: process-
  lifetime cache, no disposal path — fine for one proof marking, revisit before a real
  many-marking atlas replaces it.
- `ContainerSurfaceMarking.cs` — places the projector on the Z+ face (width 4.4 m spans the
  4.0 m inset zone regardless of seeded row count; height derived from the text's actual pixel
  aspect ratio so it isn't stretched; depth 0.08 m exceeds the seeded 0.03-0.05 m inset depth).
- `SystemSpaceState.Containers.cs` — every spawned container gets the decal (per Timo's choice
  of "every container" over a dedicated debug object, for easy inspection from any station).
  Decal VB/IB built alongside the container's own at spawn time, disposed alongside it at both
  existing container-disposal sites. Drawn as a second pass after all containers' own meshes,
  `BlendState.AlphaBlend` set/restored around it (mirrors `CelestialBodyRenderer`'s atmosphere-
  billboard pattern — `MeshRenderer.Draw()` itself never touches `BlendState`).

**Tests:** `SurfaceMarkingGeometryTests.cs` (13 tests, synthetic fixtures per testing-ai.md —
finite vertices/UVs, non-zero triangle area, multi-triangle coverage, clipping never exceeds
the projector volume, perpendicular wall receives geometry, normal preservation, winding
matches the project's established convention, determinism, receiver mesh unchanged, receiver
predicate). `ContainerSurfaceMarkingTests.cs` (8 tests against the real
`ShippingContainerFactory` output across 5 seeds spanning the full 1-8 row / 1-4 col range —
every seed's decal measurably crosses a real depth change, is deterministic, and never touches
the container's own mesh). Full fast-tier suite (743 Game.Test + others) passes; Debug+Release
build clean; complete suite including Slow tier run for this milestone per testing-ai.md
("deliberate milestone verification") — one unrelated pre-existing failure found
(`MegastationMegaShelfTests.LargeBayCanAcceptMoreThanTwoBayWideShelvesWithoutOverlap`,
confirmed via `git stash` to fail identically on clean `master`, nothing to do with this work;
flagged separately, not fixed here).

**Explicitly not done, per the brief's own stop point:** wiring markings into ships/stations,
semantic receiver filtering beyond the accept-all hook, any atlas content beyond this one proof
string, icons/logos/wear/rust/grime effects, multiple blend modes, a decal editing UI. Also not
yet exercised: whether `PresentationDepthBias` alone is visually sufficient (the brief's
preferred z-fighting fix) — if Timo's in-engine look finds residual z-fighting, the documented
fallback is a small receiver-normal vertex offset, not yet implemented.

**Not visually confirmed.** Everything above is implemented/builds/tests-pass by the strict
distinction this file requires — nobody has looked at "TEST 123" rendered in-engine yet. Do not
treat this as done until Timo has seen it (pass criteria are in the original brief: reads as one
continuous marking, follows insets/walls without visible discontinuity, no z-fighting, no
floating gap, lighting varies correctly across the crossed surfaces, transparent atlas regions
reveal the container normally).

**First visual report (2026-09-13, Timo): no text visible on any container checked.** Two things
came out of investigating:
1. A real, confirmed bug: `SurfaceMarkingGeometry.MakeVertex`'s atlasV mapping had the vertical
   flip backwards. `TextMarkingAtlas`'s source (`TextPainter.DrawText`) turns out to already
   store glyph-row-0 (visual top) toward the LARGEST buffer row — i.e. that source is itself
   already vertically flipped relative to plain top-left-origin convention (confirmed by
   rendering the raw pixel buffer as ASCII art and reading the glyph shapes). Mapping projector
   Up to the SMALLER atlasV (as the code did) compounds with that into upside-down text. Fixed:
   projector Up now maps to the LARGER atlasV. Pinned by a new test,
   `ProjectorUpMapsToTheLargerAtlasVNotTheSmaller`. This explains wrong orientation, not
   necessarily total invisibility on its own.
2. **Scope gap, likely the bigger factor:** there are three separate container-rendering
   pathways in this codebase, and only one was ever wired to draw a marking.
   `StationDecorator.Containers.cs` and `Megastations/MegastationLandingDistrict.cs` both call
   `ShippingContainerFactory.GenerateVertices` directly and merge the result into the
   station's/megastation's own combined baked mesh — no separate per-container object exists
   there for a decal to attach to. Only `SystemSpaceState.Containers.cs`'s `SpawnContainers`
   (3-7 containers floating at a 20-500 m offset near every ordinary station, slow tumble, own
   VB/IB) got the marking wired in. Timo's "station attached" and "landing site" checks were
   almost certainly the two unwired baked-mesh pathways; "free floating" may or may not have
   been the wired one — unconfirmed. Extending to the baked pathways is real additional work
   (computing each baked container's own local transform within the merged mesh, projecting
   against its local triangle range, drawing the result as a station-owned overlay pass) — not
   attempted without being asked, since the brief's stop point was explicit and this is a
   scope decision, not a bug fix.
3. Static re-verification after the fix (shader technique, blend state, depth-bias math —
   `PresentationDepthBias` is a constant NDC-space shift after the perspective divide,
   independent of which tier's projection is active, so the near/far-tier split should not
   affect it — draw-call wiring, VB/IB setup, winding) found nothing else wrong, but this was
   not visually re-confirmed in-engine (attempting to pilot the game via computer-use was
   judged not worth the known-unreliable-keyboard-input risk for this — see
   `feedback_computeruse_game_launch` memory). Next step: Timo re-checks specifically a
   free-floating container (not docked/attached, not a landing-site prop) near an ordinary
   station after pulling the fix.

**Second visual report (2026-09-13, Timo): confirmed working.** Free-floating containers now
show "TEST 123" correctly on the Z+ face — the atlasV fix above was the real bug. Landing-site
and station-attached containers still show nothing, as expected (unwired pathways, not a bug).
Timo also suspects a possible unrelated regression — megastation external containers, present
at some earlier point, not currently found — **explicitly deferred, no action taken**; a full
container redesign/expansion pass is planned separately and will absorb this.

**Open design question raised, not yet scoped:** containers-as-station-decoration (baked into
the station/megastation's own mesh, no independent identity, station-palette-textured — see
gap 2 above) vs. containers-as-real-objects (independently lit, correct while transiting from
open space into a bay) is a genuine unresolved tension, not a bug. Timo explicitly connected
this to future NPC ships — same problem, not a separate one. Obstacles identified when asked
(analysis only, no design decision made): (a) `BakedColorLit` (static AO baked at generation
time, station-owned palette) vs `DynamicLit` (real-time N·L, no shadow receive, own vertex
colour) are incompatible material models with no shared "dynamic lit world object" contract;
(b) no query exists for "local lighting environment at this moving position" — the station
shadow map/`StationShadowTerm` machinery only serves station-authored geometry today (matches
the already-documented "free-object shadow participation... deferred" gap), and H1c's bay
artificial lighting is baked per-vertex at generation time with no runtime-position equivalent;
(c) batching (station decoration deliberately merges into few draw calls) vs. per-object
identity/motion is a real tension at any meaningful container/ship count — GPU instancing is
the likely answer, not currently used anywhere in this project; (d) containers have no
simulation-owned lifecycle (position, collision, persistence) today, same gap `!invariants.md`
#9 already draws for ships. Worth its own `Docs-ai` reference once actually scoped/designed —
not started.

### GC-optimization pass (`Docs/gc-optimization-question.md`) — findings #1-#3 and Server-GC done, #4 deferred

#### `Bus<T>` message-buffer allocation reduction — done

Per `Docs/gc-optimization-question.md` finding #1 (the dominant, systemic GC-pressure source:
`DataBus.Drain()` runs all 11 channels every render frame, `ScalarTelemetry` alone getting 25+
publishes/tick). `Inferior.Core/DataBus/Bus.cs`: `Drain()` now reuses instance-owned scratch
buffers (`_pendingBuffer`, `_lastCoalescedIndexBuffer`) instead of allocating a fresh
`List`/`Dictionary` per non-empty drain, guarded against reentrant `Drain()` calls on the same
instance (`InvalidOperationException`, since the buffers are no longer safe to share across a
reentrant call — nothing in the codebase does this today). `Dispatch()` caches a per-topic
handler-array snapshot instead of `handlers.ToArray()` per dispatched message, invalidated only
by `Subscribe`/`Unsubscribe`; semantics (a handler unsubscribing mid-dispatch is excluded
starting with the *next* message in the same drain, not the current one) are unchanged and
pinned by two new tests in `DataBusTests.cs`. Measured with `GC.GetAllocatedBytesForCurrentThread()`
against a `ScalarTelemetry`-shaped workload (25 topics × 3 subscribers, 1000 ticks after
warm-up): **2368 → 0 bytes/tick**, asserted going forward by
`BusAllocationTests.SteadyStateDrainAllocatesNoManagedMemory`. Surfaced and fixed a real,
pre-existing bug along the way: `Inferior.Gameplay.Test` never set
`[CollectionBehavior(DisableTestParallelization = true)]` (unlike `Inferior.Game.Test`), so
`DataBusTests` and `SolarHeatSensorTests` — both driving the shared static `DataBus` — were
racing across parallel test classes on its plain `Dictionary` fields; now fixed in
`AssemblyAttributes.cs`. Solution builds clean (Debug+Release), full suite (866 tests) passes.

#### `ShipPropulsion.Resolve()` allocation reduction — done

Finding #2 (heaviest single per-tick call site: called continuously from `TickNewtonianPhysics`
plus 3-4 more times per tick from `BuildPropulsionSnapshot`/`BuildRotationSnapshot`/
`TickAssistedRotation`, each independently re-resolving and re-allocating — that redundant
per-tick call-count is a separate, still-open observation, not fixed here).
`Inferior.Gameplay/Ship/ShipPropulsion.cs`: `ResolvedEnginePropulsion` is now a `readonly record
struct` (was a `sealed record` — one heap allocation per installed engine — while its four
siblings in the same file were already structs, matching the GC doc's "reads like an oversight"
note). `Resolve()` does one indexed pre-pass over `ship.EngineMounts` to get the exact operational
engine count, then allocates a single precisely-sized `ResolvedEnginePropulsion[]` (no
intermediate `List`, no `.ToArray()` copy, no `Array.AsReadOnly()` wrapper — arrays already
implement `IReadOnlyList<T>`), returned directly. Iteration over `EngineMounts`/
`ShipPropulsionCapability.Engines` (both `IReadOnlyList<T>`-typed) switched from `foreach`/LINQ
`.Count()` to indexed loops, since iterating an interface-typed sequence boxes its struct
enumerator per call. **Measured, not just reasoned about:** the naive "just convert the record to
a struct" step alone made things *worse* (520 → 648 bytes/call) before the List's default 0→4
capacity growth was accounted for — this is exactly why the proof step matters, not only the
plan. Final measured result on a 2-engine Aries ship, `GC.GetAllocatedBytesForCurrentThread()`,
10,000 calls after warm-up: **520 → 320 bytes/call**, down from up to 5 separate heap objects to
exactly 1 (the array) per call — asserted going forward (as a "must stay below the documented
520 baseline" gate, not an exact pin, since the precise byte count legitimately shifts with
struct field layout) by `ShipPropulsionAllocationTests.SteadyStateResolveAllocatesLessThanTheRecordBasedBaseline`.
Deliberately not pursued further: pooling/reusing the array across calls (e.g. via `ArrayPool<T>`
or a per-`Ship` buffer) would get allocation closer to zero but changes the calling contract for
every consumer (rent/return or aliasing-safety discipline) for a comparatively small remaining
win — not attempted without being asked. Full suite (867 tests) passes, Debug+Release build clean.

#### Per-tick sensor topic-string caching — done, with a scope correction

Finding #3, but narrower than the GC doc described. `PassiveSensor.Publish()`
(`Inferior.Gameplay/Sensors/PassiveSensor.cs`) now lazily caches `"{TopicPrefix}.{ValueName}"`
in a field instead of interpolating it fresh on every `Publish()` call — lazy because
`TopicPrefix`/`ValueName` are `init`-only, fixed by the time any instance method runs but not yet
set when the constructor body executes. `MagneticFieldSensor`/`SolarSpectrumSensor` now store the
direction/data topic they already compute once at construction (for `TelemetryInfo`/`DeviceInfo`
publication) in a field, instead of redundantly re-interpolating it every `Tick()`/scan-complete.
**Verified, not assumed, before touching anything:** the GC doc's other cited sites —
`LandingSupportSystem`'s 8 topics and `ShieldComponent` — turned out to already be
zero-allocation. Their interpolations (e.g. `$"Ship.{Topics.LandingSupport.PadTargeted}"`) have
only `const string` parts, which the C# compiler folds into a single interned literal at compile
time; confirmed with a standalone repro (`GC.GetAllocatedBytesForCurrentThread()` +
`ReferenceEquals` across calls). No change was made there — there was nothing to fix. Measured
(`GravitySensor.Tick()`/`MagneticFieldSensor.Tick()`, 10,000 calls after warm-up):
**137.6 → 65.6** and **137.2 → 65.2 bytes/tick**. The residual ~65 bytes/tick is not topic
strings — it's `Bus<T>.Publish()`'s underlying `ConcurrentQueue<T>` allocating a new internal
segment roughly every 32 enqueues, a pre-existing structural cost of the queue type itself,
unrelated to and out of scope for this fix (flagged here, not silently chased). Asserted going
forward by `SensorTopicAllocationTests`. Full suite passes, Debug+Release build clean.

#### Server GC A/B — measured, decision: stay on Workstation GC

The GC doc's "orthogonal, zero-code-risk lever." Built a standalone synthetic benchmark
(`Bus<T>`/`DataBus.Drain()` across all 11 channels with realistic publish volume,
`ShipPropulsion.Resolve()`+`ResolveAppliedForce()` on a 2-engine ship, `GravitySensor`/
`MagneticFieldSensor` ticks) and ran the same built binary under `DOTNET_gcServer=0` vs `=1`
(200,000 ticks, ≈55 minutes of 60Hz play, 3 runs each). Result: **no measured wall-clock
benefit** (times overlapped within run-to-run noise, ~730-775ms either way) and **Server GC
triggered consistently more Gen0 collections** (24 vs 3, stable across every run) for this
workload's allocation shape. This also incidentally confirms how effective the #1/#2/#3 fixes
above already were: only 3 Gen0 collections total across ~55 simulated minutes under Workstation
GC, at 320 bytes/tick. Given no upside and Server GC's known standing cost (a heap + GC thread
per core, real memory footprint on every player's machine), **`Inferior.Game.csproj` was
deliberately left unchanged** — this is a measured "no," not an unresolved question. Caveat:
this was a synthetic single-threaded proxy benchmark, not the actual windowed game under human
play with its sim+render thread split; revisit with a real profiler attached to the running game
if allocation pressure ever becomes visible again (e.g. after landing sites, coolant loops, or
other systems noted below add meaningfully to per-tick load).

### Power system — refinement phase

Core working: reactor, bus, shield startup sequence, instruments. Needs:
- More ship components wired in (engine power draw, gyro, artificial gravity)
- FlyabilityMonitor checks
- Heat system implementation
- Coolant loop

---

## What is next (priority order)

0. **Next megastation stage requires an explicit brief.** The accepted production baseline is
   summarized in the header above (structural massing through L3c/L3d wall composition and
   L4a-L4g Mega Shelves) and in the compacted table rows below. H1h distance blueing remains a
   halted proof of concept, not an authorized next tuning stage. Further Bolon foreground
   layers, docking, collision, and true radiosity remain deferred — none is authorized by this
   status alone. Preserve structural geometry, Z1/Z2 zoning, G1, locked mega-greeble, M1
   ownership, streaming, native shadows, the protected H1 flight volume, accepted Bolon
   molecular structure/surface history/aperture construction, and the 8192² shadow baseline.
1. **Free-object shadow participation** remains deferred: ship, rails containers, and the
   calibration cube do not yet cast into or receive from the station shadow map. The abandoned
   FocusMap/two-tier Phase D line remains frozen and must not be revived.
2. **Cockpit light control in-engine verification** — the cockpit geometry, eye point,
   authored 3° inward yaw, chase presentation, and projected ship-forward reticle were
   visually accepted by Timo on 2026-07-19. Ctrl+F1 produced no visible result, so the
   debug route now uses `F1` for canopy lights (`Ctrl+F1` remains an alias) and `Shift+F1`
   for internal lights, with explicit on/off HUD feedback. Confirm that both light material
   groups visibly change in chase view. First-person own-ship geometry remains intentionally
   hidden.
3. **`StationSceneRenderer` extraction** — station mesh/glow/dot rendering out of
   `SystemSpaceState.Stations.cs` into `Inferior.Rendering`, same pattern as
   `CelestialBodyRenderer`/`SkyboxRenderer`/`ShipMeshRenderer`.
4. **`SpawnShip` vs. `ShipBuilder` convention** — `SpawnShip` still manually wires
   reactor/bus/shield/heatsink/coolant directly, bypassing the documented "`ShipBuilder`
   is the sole construction path for `Ship`" rule. Investigation in progress as of this
   doc update; no resolution decided yet.
5. **Player-editable cockpit** — design pass (see Open design decisions). This means
   runtime editing of cockpit instruments, not the physical cockpit mount/module system
   implemented above.

---

## Key conventions

- **Rate properties** (`MaxPower`, `PowerConsumption`, reactor output): always **watts (W)**
- **Storage properties** (`MaxJ`, capacitors): always **joules (J)**
- **Thermal mass** (`HeatCapacity`): always **J/K** (joules per kelvin)
- Each tick: `energy (J) = power (W) × dt`
- No display scaling in simulation; `InstrumentMeter.ScaleFactor` handles unit conversion for gauges
- No MW or MJ in code — raw SI throughout
- Topic convention on DataBus: `ComponentName.ValueName`; multiple instances: `ComponentName_N.ValueName`
- `ShipRecord` must not appear outside `ShipBuilder`, `ShipExtensions`, and `ShipPersistenceService`
- `ShipBuilder` is the sole construction path for `Ship`

---

## Project structure

```
Inferior.Core        — DVec3, Units, DataBus, CommandBus, BusSubscription<T>, GameClock, GameDate/calendar, Noise, Topics
Inferior.Galaxy      — star/system generation, OrbitalBody, StarPhysics, StarterSystemSelector
Inferior.Gameplay    — Simulation, Physics/, SensorData/, Sensors/, PlayerInput
Inferior.Persistence — ShipRecord, repositories, log (pure IO, no live objects)
Inferior.Rendering   — Camera3D, MeshFactory, GeometryBuilder, MeshRenderer, Type1HullFactory,
                       SceneLighting, StationBrightnessTuning, CelestialBodyRenderer, RingPrimitive,
                       SkyboxRenderer, ShipMeshRenderer
Inferior.UI          — UIManager, UIRenderer, Theme, layout/menu/text controls, SpritePrimitives
Inferior.ObjectDesigner — standalone MonoGame Beren authoring tool; uses shared Gameplay
                       Hull/Authoring JSON load/validate/convert path
Inferior.UI.Test / Inferior.ObjectDesigner.Test / Inferior.Gameplay.Test
                      — subsystem-owned xUnit coverage split out from Game.Test where applicable
Inferior.Game        — entry point, game states, SpaceSimulation, TargetingSystem, ShipBuilder,
                       factories, StationGenerator, StationDecorator, StationModuleRegistry,
                       Station/Megastations/ (structural massing, zoning, Fabric, Service Channels,
                       H1/L-series interior/landing, Bolon — see architecture-map-ai.md for the
                       file-level breakdown),
                       Hyperspace/ (FlatHyperspaceController + hyperspace sheet renderers),
                       UI/ (CockpitUI, DriveInstrumentPanel), Platform/ (HostServices)
TestProfiles/        — Fast.runsettings (default, excludes [Trait("Category","Slow")]) and
                       All.runsettings (`-p:RunSlowTests=true`); see testing-ai.md
```

Dependency: `Core ← Galaxy ← Gameplay ← Rendering`, `Core ← Persistence`, and `Core ← UI`, all
converging in `Game` (which also depends on `Galaxy`/`Gameplay` directly).

> Corrected from the previous version of this doc: `PlayerInput` lives in `Inferior.Gameplay`
> (not `Core`), `TargetingSystem` lives in `Inferior.Game` (not `Gameplay`), and
> `Inferior.Persistence` only references `Inferior.Core` directly — it does not go through
> `Galaxy`/`Gameplay`. Verified against each project's `.csproj` while updating this doc.

---

## Station generation — architecture summary

See `stations-ai.md` for full reference. Key facts:

- **Generation is deterministic** — same seed always produces same station
- **AO baked, directional light real-time** — AO (and self-illumination floor S, in vertex alpha) applied at generation time to vertex colours; the sun term is computed every frame in `LitSurface.fx` from the real world normal, so a rotating station is lit correctly (lighting-pipeline Phase A — see `Docs/station-lighting-pipeline-spec.md`).
- **Screen-space glow** — `StationLightInfo` list on `StationModel`; `DrawStationGlows` uses `BlendState.Additive` SpriteBatch pass after 3D scene
- **AnimTag stubs** — warning strobes tagged for future animation; renderer does not yet use them
- **Decoration order matters** — occupancy tracking ensures no overlaps; passes run in fixed order; AO and lighting always last

---

## Open design decisions

| Decision | Status |
|---|---|
| Hyperspace mode geometry (flat/tunnel types, Voronoi, gravity shadows) | Not designed |
| Faction / reputation system | Not designed |
| Internal component penetration formula — `(1 − integrity)²` confirmed | Partially decided |
| Generator fuel: nuclear or consumable? | **Undecided** |
| In-game calendar advancement / time scale | Initial date fixed at `6864-07-19` (`E3.326-07-19`); simulation advancement and time scale remain **undecided** |
| Hyperspace interference lock formula | Placeholder only |
| Shield coverage mapping — which hull faces a given shield covers | Pending |
| Weapons system | Not yet designed |
| Multiplayer architecture compatibility | Noted, deferred |
| Station text/markings pass | Planar bitmap-font mesh geometry is centralized and accepted; font-atlas/decal typography remains not designed. |
| Station module shape variety — non-box modules | Partially done for ordinary stations (`docking-bay`, `hab-block-octagonal`/`science-block-octagonal` via `MeshFactory`); megastations use an entirely separate non-box structural-volume system (see the implemented table above). Further ordinary-module archetypes remain design-only (see the enclosed-archetypes row below). |
| Antenna dish interior winding | Needs `AddFace(outwardNormal)` in `GeometryBuilder` when antenna geometry is revisited — concave interior faces point back toward stem, not away from mesh origin |
| Station weathering pass | Not yet designed |
| Station enclosed archetypes (Sphere, Pyramid, Prism, etc.) | Designed, not implemented |
| Planetary terrain rendering | Deferred — separate brief required |
| Landing radar instrument | Deferred — requires design doc with sketches |
| Atmospheric visual effects (clouds, haze, re-entry glow) | Not yet designed |
| Formal small-object rendering strategy (ships, containers, whatever comes after) | Deferred — ships and containers (now a real, promoted world object — see "Container rendering" above) both exist as data points; no formal cross-object strategy written up yet |
| Ship Sensor Array (periodic, polled instrument values replacing routine DataBus telemetry; device state + value quality) | **Draft design, under review** — `Docs/sensor-array-design.md`. Not authoritative yet; invariants §12/§13 unchanged until accepted. Open: slotless instrument addressing, `ValueVariant`, base class vs. composition. Code mismatch noted there: sensors are `SpaceSimulation` fields, not installed ship equipment. |
| Player-editable cockpit (runtime add/remove/edit of cockpit instruments) | Not designed — `CockpitUI`'s clean construction/lifecycle boundary was partly built in service of this, but the feature itself hasn't been designed |

---

## `mega-stations` → `master` merge (2026-09-11)

Merged (47 commits on `mega-stations` vs. 36 on `master` since their common ancestor). This
file itself had its post-merge cleanup/consolidation pass the same day: ~20 giant brief-by-brief
megastation/sun-brightness rows were collapsed into current-state summaries (session-by-session
history is in git log / `Docs-archive` if ever needed), the duplicate "What is in progress"
megastation narrative was removed, several stale/contradictory facts were fixed (the DataBus
channel list below, a docking-bay row whose status badge contradicted its own prose, a shadow
row still claiming no mega-class station existed), and the Document map/Project structure
sections were brought back in sync with the repo.

Five files had real textual conflicts, all resolved in favour of preserving both sides'
independent work rather than picking one wholesale:

- **`SystemSpaceState.cs` / `.Shadows.cs`** — master's eager "build every station's GPU geometry
  in `OnEnter`" path (unchanged since the branches diverged) was superseded by mega-stations'
  lazy single-station visual residency system (`StationVisualPackage`, streamed by distance) —
  took mega-stations' side; the old `BuildStationShadowCasterMeshes` is gone, replaced by the
  residency system's own per-package caster building.
- **`StationDecorator.Containers.cs`** — master's dedup (`BuildContainerMesh`, Brief Z5 Fix 1) and
  mega-stations' mirrored-container-text fix are the same fix at two different points in the
  pipeline (`MergeTransformed`'s existing handedness auto-correction makes them numerically
  identical) — kept master's deduplicated call site.
- **`StationDecorator.Tanks.cs`** — combined both: mega-stations' primitive extraction
  (`StationIndustrialPrimitives.EmitTankCore`) and duplicate-text-geometry fix
  (`PlanarTextGeometry`) plus master's Brief Z4 Fix 3 variable tessellation (`sides` parameter,
  `TankSidesForRadius`) — added `sides` to `EmitTankCore` so both survive.
- **`StationGenerator.cs`** — both sides added new, non-overlapping methods at the same insertion
  point; kept both. Master's `RegenerateTextures` (the station-brightness tuning panel's live
  regen action) was rewritten against mega-stations' new CPU/GPU-split pipeline
  (`PrepareTextures`/`CompactSelectedTextures`) since the old single-shot `AssignTextures` it
  called no longer exists.

Beyond the marked conflicts, two **silent (non-conflicting) breaks** needed follow-up fixes —
git merged the surrounding text cleanly but the combined result didn't compile or didn't match:

- `Inferior.Core/DataBus/DataBus.cs`: master independently renamed the `System` bus to
  `SystemMessages` (and added an unrelated telemetry-channel redesign); mega-stations never
  touched this file, so ~18 call sites across 5 `Inferior.Game` files using the old `DataBus.System`
  name needed updating. Three of those files (`StationBrightnessTuning.cs`, `Stations.cs`'
  zone-debug overlay, `ZoneDebug.cs`'s Nova Anchorage dump) also referenced `_stationGeometry`/
  `_stationPanelTextures` — per-system dictionaries covering every station, removed by the
  residency system's move to one-resident-station-at-a-time — adapted to read
  `ResidentStationVisual` instead.
- `Inferior.Game.Test/SystemMaterialLibraryTests.OrdinaryStationTextureFixtureRemainsByteIdentical`:
  a mega-stations-only regression fixture pinned against the pre-Brief-B5 neutral
  `StationBrightnessTuning` defaults. Master's Brief B5 (visually confirmed by Timo, see the
  station-brightness-tuning entry above) baked tuned, non-neutral defaults
  (`DefaultVariantValueFloor=0.2`, `DefaultVariantCompressionStrength=1`,
  `DefaultSaturationFalloff=1`), so ordinary-station texture bytes legitimately changed —
  recomputed the fixture hash rather than reverting the defaults.

Build clean (0 warnings), all 851 tests pass (709 + 81 + 38 + 23 across the four test projects)
post-merge. Not yet visually confirmed by Timo in-engine — the merge is a mechanical/textual
integration, not a substitute for an in-engine look, especially given the DataBus/residency
adaptations above touched debug-only panels (station brightness tuning, zone-type debug
overlay) that don't have test coverage of their own.

---

## A1 code-path inventory follow-through (2026-09-11 – 2026-09-12)

`Docs/architecture-inventory-A1.md` is a parallel-code-path inventory; twelve of its findings
have been acted on across two days, per Timo's explicit go-ahead (see the inventory's own §0
for the full list/rationale/what's still open). Worth carrying here since some of it changes
generated output, not just code structure:

- **Two deterministic-hash consolidations** — `StationGenerator.NameHash` and
  `StationTextureRegistry.HashPalette` both now route through `SeededRandom` instead of a
  hand-rolled/`GetHashCode()`-based hash. Each deliberately reshuffled generated output
  (station layouts, texture-palette pixel noise respectively) — expected per
  `!invariants.md` (procedural baselines are regenerated, not persisted), not a regression
  if an old screenshot/seed no longer matches exactly.
- `StationModuleMesh.AddQuad` gained winding/degeneracy validation, now gated behind
  `Debug.Assert` (dev-builds-only, matches the rest of the codebase's dev-check convention
  — compiles away entirely in Release).
- `FontHelper.Measure` bypasses fixed across `Inferior.UI` (`TextBox`/`TextBlock`/
  `SystemConsole`/`LedIndicator`/`UIRenderer`).
- Small `Inferior.Rendering` duplication cleanups: new `GpuBufferFactory`,
  `BasicEffectPresets`, `MeshRenderer.SetCoreParameters`, `SceneLighting.LightFactor` reuse
  in `CelestialBodyRenderer`, `DVec3.ToVector3()` consolidation. UV-sphere tessellation
  duplication (`MeshFactory.CreateSphere` vs. `CelestialBodyRenderer.BuildPlanetSphere`) was
  considered and explicitly deferred — Timo doesn't want to touch planet sphere generation
  before its planned overhaul.
- Fixed a real, independent generator bug while establishing Timo's stated "≥3 total
  landing sites per bay" floor: `MegastationLandingDistrictPlanner.Plan` previously produced
  as few as 1-2 sites for some seeds; now guaranteed ≥3 (`MegastationLandingDistrict.cs`).
- **Known, pre-existing, not-yet-fixed regression surfaced while verifying the above:**
  `MegastationMegaShelfTests.LargeBayCanAcceptMoreThanTwoBayWideShelvesWithoutOverlap` — a
  `WallIntegrated` shelf landing site's envelope can sit up to `SiteSeparation/2` (14 units)
  outside its shelf surface's usable bounds, because that candidate frame is expressed in
  the host wall's own local axes while `surface.Usable` is expressed in canonical station
  axes. A first fix attempt (tightening the containment check) regressed six other tests and
  was reverted. The real fix needs the `WallIntegrated` branch reworked to reserve its
  separation margin in the wall's own local frame — not done; documented in code at
  `MegastationLandingDistrict.cs` (`TryAddCandidate`).
- Solution-wide: Fast suite 709/709, full Slow suite 927/928 (the one known failure above)
  after every change in this pass. **Visually confirmed by Timo in-engine — no problems
  observed.**
- **Basis/frame construction from a normal (2026-09-12):** the real scope was ~20 sites, not
  the inventory's original 6 — new `Inferior.Rendering/ArbitraryReferenceAxis.For` shares the
  "pick a reference axis that isn't near-parallel to this direction" one-liner across 17
  production call sites, each keeping its own pre-existing threshold and downstream
  cross-product order (those genuinely differ by call site — not safely unifiable without a
  design decision that wasn't asked for). Behaviour-preserving: zero fixture changes needed.
- **Triangle winding, centralized (2026-09-12).** Timo named this as a recurring real bug
  ("winding bugs almost on every new item added... popped up regularly, last week two or
  three times"). A solution-wide search found **17 independent reimplementations** of the
  same winding-check pattern — several literally named `AddQuadFacing`/`AddTriangleFacing` in
  four different files with no shared origin — plus a **real, confirmed bug** in
  `StationModuleMesh.AddQuadProjected`: it only flipped the *stored lighting normal* when
  wrong, never the actual vertex order, so the real rendered/culled front face was never
  fixed at all. New `Inferior.Rendering/WindingCorrection.cs` plus
  `StationModuleMesh.AddQuadFacing`/`AddTriangleFacing`/`AddTriangleGradientFacing`/
  `AddTriangleWithUvFacing` are the one real, centralized implementation now; all 17 sites
  (megastations, Bolon, `ShippingContainerFactory`) and `AddQuadProjected` itself migrated
  onto it. Ship-hull-authoring code (`SemanticHullMeshBuilder`/`CockpitMeshBuilder`/
  `EngineMeshBuilder`) deliberately untouched — hand-authored data, not procedural decoration.
  Fast suite 709/709, full Slow suite 927/928 (the one known failure above, unaffected).
  **Visually confirmed in-engine by Timo.**

---

## `mega-stations` → `master` merge (2026-09-12)

The `mega-stations` branch (staged megastone LOD — see the "Single-station visual residency
+ staged megastation LOD" row above for the feature itself, already documented in detail by
that branch) merged into `master` cleanly, on top of all the A1 follow-through work above.
The two branches had diverged since `d61251a` — six A1 commits on `master`, one LOD commit on
`mega-stations` — with **7 files touched by both sides** (`ShippingContainerFactory.cs`,
`BolonMegastationSurfaces.cs`, `BolonMegastations.cs`, `MegastationLandingDistrict.cs`,
`MegastationPrototypeMeshBuilder.cs`, `StationTextureRegistry.cs`, this file). Git's
three-way merge resolved all of them with **zero conflicts** — verified not just textually
but semantically: the winding-correction centralization (`AddQuadFacing`/
`AddTriangleWithUvFacing`) survived intact, and the LOD branch's own new geometry code calls
straight into those centralized methods rather than needing its own fix, confirming the
merge order (A1 work first, then this merge) was the right one. Build clean, Fast suite
721/721 (up from 709 — the branch adds its own tests), full Slow suite 945/946 (the one
known `MegastationMegaShelfTests` failure already documented above, unaffected).

---

## Document map

| File | Where | Purpose |
|---|---|---|
| `!current-state.md` | Docs-ai | This file — active state, conventions, next steps |
| `architecture-map-ai.md` | Docs-ai | Flat one-line-per-file map of every project — "where do I look for X?" |
| `world-object-gravity-audit.md` | Docs-ai | W1g-B audit evidence and the approved/implemented W1g-C rail-coherent dynamics contract |
| `design-ai.md` | Docs-ai | Design decisions, philosophy, all major systems |
| `lore-ai.md` | Docs-ai | Lore reference — bands, species, drive, materials |
| `components-ai.md` | Docs-ai | Component specs, properties, units |
| `ship-ai.md` | Docs-ai | Ship classes, roles, hull system |
| `stations-ai.md` | Docs-ai | Station generation — architecture, modules, decoration |
| `station-lighting-pipeline-spec.md` | Docs | Agreed lighting/shadow pipeline design (v2, replaces failed experiment) |
| `Shadow_fail_retrospective.md` / `Shadow_fail_design_spec.md` | Docs-archive | Failed shadow experiment — historical only |
| `inferior-design.md` | Docs | Full design doc with rationale |
| `inferior-lore.md` | Docs | Full lore with narrative |
| `inferior-classes.md` | Docs-archive | Class sketches — may be stale; repo is authoritative |
| `inferior-design-persistence.md` | Docs-archive | Persistence design — implemented |
| `inferior-design-ui.md` | Docs-archive | UI design — implemented |
| `testing-ai.md` | Docs-ai | Fast/Slow test-tier policy and how to run each |
| `docking-ai.md` | Docs-ai | Docking system design — pad types, instrument, navigation, landing detection |
| `flat-hyperspace-ai.md` | Docs-ai | Flat hyperspace travel layer design |
| `object-designer.md` | Docs-ai | Beren JSON authoring / Object Designer tool reference |
| `ship-cockpits.md` | Docs-ai | Cockpits and cockpit mounts — authoritative |
| `ship-engines.md` | Docs-ai | Engine system design — installed engines as physical components |
| `ship-engines-thrust.md` | Docs-ai | Ship mass, engine harmonies, shared thrust/rotation, landing capability |
| `ship-mass-and-propulsion.md` | Docs-ai | Active reference for configured ship mass and installed-engine propulsion |
| `ship-sizes-and-mass-ai.md` | Docs-ai | Ship size classes and length ranges — authoritative |
| `ship-visual-system-design-spec.md` | Docs-ai | Ship visual architecture draft — semantic hulls, armour, attachment points |
| `sensor-array-design.md` | Docs | Ship Sensor Array design — draft under review, not yet authoritative |
| `Instrumentation-analysis.md` | Docs-ai | Sensors/modules → buses → instruments architecture, partly superseded by the telemetry-channel refactor it now notes inline |
| `megastation-service-channels.md` | Docs-ai | Service Channels (SC1-SC3) design notes |
| `bolon-b4a-review.md` | Docs-ai | Historical Bolon B4a checkpoint test-count record |
