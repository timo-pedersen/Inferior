# Inferior — Architecture Map

> A flat table of contents to the codebase: one line per file, what it is, nothing more.
> Distinct from `!current-state.md`, which tracks *why* things changed and what's
> in progress — this doc only answers "where do I look for X?" Regenerate wholesale when
> it drifts noticeably from `git ls-files`; don't hand-patch it per brief.

---

## Assets

Loose source assets, separate from MonoGame compiled Content.

**Ships/**

- `beren.ship.json` — versioned authoring source for the Beren hull; loaded by both the game and `Inferior.ObjectDesigner`.

---

## Inferior.Core

Foundation layer — no dependencies on any other Inferior project.

**DataBus/**

- `Bus.cs` — generic thread-safe pub/sub channel (`Bus<T>`): `Publish` enqueues off-thread, `Drain` dispatches on main thread.
- `BusSubscription.cs` — `IDisposable` wrapper pairing one `Bus<T>` subscribe/unsubscribe into a single disposable.
- `CommandBus.cs` — reverse-direction string-command channel (UI → sim thread), drained on the sim thread.
- `ComponentCommand.cs` — `readonly record struct` payload for `CommandBus` (`Topic` + optional `double Value`).
- `DataBus.cs` — static hub declaring the 11 named channels (`SystemMessages`, `ScalarTelemetry`, `VectorTelemetry`, `SpectrumTelemetry`, `TelemetryInfo`, `DeviceInfo`, `DeviceState`, `ShipSystemsTopology`, `Radar`, `RadarLost`, `Target`) and `Drain()`.
- `RadarContact.cs` — `RadarContact` record + `ContactType` enum for radar/targeting data.
- `RangeValue.cs` — `readonly record struct` (Low, High) — an instrument's operating envelope.
- `SystemMessage.cs` — `SystemMessage` record + `SystemMessagePriority` enum for the System bus / console / HUD alerts.
- `Topics.cs` — static string-constant topic names for all DataBus channels.
- `TelemetryChannel.cs` — `TelemetryChannel<T>`: typed telemetry channel layered over `Bus<T>`, adding a common sample envelope.
- `TelemetryContracts.cs` — telemetry metadata enums (`TelemetryValueKind`, `PhysicalQuantity`, `TelemetryReferenceFrame`) and related contract types.
- `TelemetrySample.cs` — `TelemetrySample<T>`: one observation with session-local `SimulationTime` and channel `Sequence`.
- `TopicPolicy.cs` — per-bus dispatch/retention/replay policy enums (`DispatchMode`, `RetentionMode`, `ReplayMode`) and `TopicPolicy` (e.g. `LatestState`).
- `ShipSystemsTopology.cs` — ship power-diagram snapshot contract for the `ShipSystemsTopology` channel (node stages/kinds, consumed by the engineering panel).

**Math/**

- `DMath.cs` — double-precision math helpers (e.g. orbital angle).
- `DVec3.cs` — double-precision 3D vector; used for all universe-space coordinates.
- `CoordinateTransforms.cs` — pure double-precision coordinate transforms for universe-scale positions.
- `Units.cs` — physical constants and unit-formatting helpers (AU, G, `FormatSpeed`, etc.).

**Random/**

- `SeededRandom.cs` — deterministic seeded PRNG used throughout procedural generation.

**Simulation/**

- `GameClock.cs` — sim-time clock (SimTime, in-game date), advanced once per tick.
- `Noise.cs` — noise generator library (Simplex1, White, Pink, Periodic, Spike).

**Time/**

- `GameDate.cs` — immutable absolute-day date value with ordering and day arithmetic.
- `GameCalendar.cs` — proleptic-Gregorian civil conversion, validation, arithmetic, and weekday operations.
- `GalacticEraTimeline.cs` — Galactic Era overlay, fixed initial game date, strict canonical formatting/parsing, and Era-boundary validation.
- `GameDateJsonConverter.cs` — numeric JSON persistence for `GameDate.AbsoluteDay`.

**World/**

- `WorldObjectId.cs` — strongly typed GUID-backed identity, including stable SHA-256 semantic derivation for regenerated objects; independent of render and future physics handles.
- `WorldObject.cs` — minimal mutable simulation state (`DVec3` position/linear velocity, quaternion orientation, universe-space angular velocity) plus immutable value snapshot.
- `WorldObjectRegistry.cs` — simulation-owned add/remove/lookup/enumeration authority, immutable snapshot creation, and collision-free semi-implicit Euler translation plus angular integration through a caller-supplied current-state acceleration.

**Root**

- `GameState.cs` — `GameStateId` enum, `StateTransition`, abstract `GameState` base class, `GameStateMachine`.
- `PowerPriority.cs` — enum (Critical/High/Normal/Low) consumed by `PowerPriorityManager`.

---

## Inferior.Galaxy

Procedural universe generation. Depends on Core only.

- `GalaxyGenerator.cs` — procedurally generates the fixed galaxy (`StarCount` = 20,480; spiral-arm + core distribution).
- `LandingPad.cs` — single pad on a station exterior: size, occupancy, local position/orientation.
- `OrbitalBody.cs` — orbital mechanics host: Keplerian elements, atmosphere, rotation, child bodies.
- `PlanetData.cs` — planet record: type, temperature, atmosphere composition, wind.
- `PlanetFactory.cs` — generates Keplerian elements + `PlanetData` from orbital position and star class.
- `PlanetType.cs` — enums for planet types and atmospheric composition categories.
- `Star.cs` — star data: spectral class, mass, radius, luminosity, lighting/map styling.
- `StarMap.cs` — read-only query layer over the star array (radius search, nearest-N, name lookup).
- `StarPhysics.cs` — derives stellar radius from mass/class; approximates core pressure via virial theorem.
- `StarSystem.cs` — full system generator and authoritative hierarchical rail service: body/station position and velocity, recursive rail acceleration, free-object rail-coherent acceleration, station point velocity, and 0.90-enter/1.10-exit Hill-scale dynamics-parent selection.
- `StarterSystemSelector.cs` — single canonical starter star/station selection (nearest G/K to galactic origin with ≥3 stations; largest-size starter station), replacing two duplicated implementations and a by-name lookup.
- `Station.cs` — space station data: orbit, size, services, landing pads, orientation, generation factory.

---

## Inferior.Gameplay

Simulation domain model. Depends on Core, Galaxy.

**Components/**

- `ArtificialGravityComponent.cs` — artificial gravity/inertial dampening, critical-priority battery backup.
- `ComponentSensor.cs` — single named instrumentation point publishing readings + ranges to DataBus.
- `ComponentStatus.cs` — enum: PowerOff, PowerOn, Initializing, Running.
- `ConnectorComponent.cs` — power cable between bus and consumer with wire-gauge throughput limits.
- `ConverterComponent.cs` — power-band transformer routing one power type to another via efficiency factor.
- `CoolantSystem.cs` — thermal transport medium carrying heat from components to a heat sink, with leakage.
- `EngineComponent.cs` — main propulsion: throttleable thrust, downthrust, optional gyro power generation.
- `ExhaustSystem.cs` — accumulates degenerate matter from engine operation, reduces efficiency when blocked.
- `ExternalLightsComponent.cs` — running/landing lights; battery-backed, player-controlled.
- `FlyabilityMonitor.cs` — registration-based configuration checks, posts warnings to the system bus.
- `GyroComponent.cs` — optional rotation-authority booster using Red Alpha power from paired engines.
- `HyperspaceHeatSink.cs` — central thermal mass + dissipation to hyperspace; saturation triggers EM burst.
- `InternalLightsComponent.cs` — cabin lighting; always active, can drop to emergency minimum-draw mode.
- `LifeSupportComponent.cs` — cabin pressure/temperature/oxygen; long battery duration.
- `ShieldComponent.cs` — directed-energy shield absorbing damage from a capacitor; charges off the power bus.
- `ShipComponent.cs` — abstract base for all installed components (power, startup, lifecycle).
- `ThermalNode.cs` — per-component thermal state; temperature = stored heat / capacity, with failure thresholds.
  - `Power/PowerBus.cs` — passive energy buffer between reactor and consumers; throughput + capacity limits.
  - `Power/PowerCapacitor.cs` — reusable joule-based energy storage (buses, components, reactor output).
  - `Power/PowerPriorityManager.cs` — distributes bus power to registered consumers in priority order.
  - `Power/PowerReactor.cs` — primary power generator: throttleable output, heat production, output capacitor.
  - `Power/PowerTypeEnum.cs` — power bands: Standard, RedAlpha, ShieldAlpha, ShieldTheta, ArtificialGravity.

**Hull/**

- `HullDefinition.cs` — immutable hull-class template: component slots, physical cockpit mounts, mass, size, aerodynamics, and optional designed-single-engine propulsion efficiencies.
- `HullDefinitionLibrary.cs` — static registry of hull definitions, looked up by stable `HullTypeId`.
- `AriesHullDefinitionFactory.cs` — Aries hull metadata, semantic geometry, component slots, and its physical C2 cockpit mount.
- `CosmoHullDefinitionFactory.cs` — compact no-cargo Cosmo sport hull: C1 top cockpit, dorsal single Needle H2 mount, tapered octagonal semantic geometry.
- `AsteriskHullDefinitionFactory.cs` — compact one-container Asterisk hull, front cargo-door assembly, starboard C2 cockpit mount, and single port H2 engine mount.
- `BerenHullDefinitionFactory.cs` — thin loader-backed adapter for `Assets/Ships/beren.ship.json`.
- `AntegaHullDefinitionFactory.cs` — 99 m, 120-container civilian hauler with segmented forward hatch, dorsal aft C5 bridge mount, and four external Atlas H10 engine mounts.
- `HullSlot.cs` — single component-install location with category restriction and max-class soft cap.
- `SlotCategory.cs` — enum restricting component types per slot (Reactor, Engine, Shield, Sensor, etc.).
- `AttachmentCapability.cs` — `[Flags]` enum of what a hull attachment point accepts (Engine, Weapon, Sensor, Utility, LandingGear, NavigationLight, ...).
- `HullSurfaceRole.cs` — semantic role enum for hull surfaces (PanelSeat, ExposedStructure, EngineMount, CockpitFrame, CockpitGlass, CargoDoor, ServiceSurface, ...).
- `SemanticHullGeometry.cs` — semantic hull geometry records (`SemanticHullVertex`, `SemanticHullFace`, `HullDimensions`, ...) consumed by `SemanticHullMeshBuilder` and authoring conversion.

**Hull/Authoring/**

- `HullAuthoringDtos.cs` — schema-versioned loose JSON DTOs for ship/hull authoring assets, including semantic geometry, cargo, mounts, and slots.
- `ShipAuthoringConverter.cs` — converts between authoring DTOs and runtime `HullDefinition` / semantic hull records.
- `ShipAuthoringJson.cs` — deterministic JSON options, asset path probing, load/save, and authoring validation diagnostics.

**Engines/**

- `EngineInstallationGenerator.cs` — installs one engine instance on one authored mount, including handed geometry and physical interface validation; default construction loops this operation for any mount count.
- `EnginePairGenerator.cs` — mirrored-pair validation/generation retained for workflows that specifically require a paired installation.
- `EngineDefinitionLibrary.cs` — stable registry for manufactured engine variants, currently Mule H2, Needle H2, and Atlas Civilian Drive H10.
- `AtlasEngineDefinitionFactory.cs` — 58.4 m large civilian H10 drive geometry, design intent, lights, and aft exhaust metadata.
- `MuleEngineDefinitionFactory.cs` / `NeedleEngineDefinitionFactory.cs` — Mule H2 and Needle H2 engine variant definitions (geometry, design intent, variant IDs).
- `EngineVariantDefinition.cs` — manufactured engine variant definition plus `EngineMountStandardIds`.
- `EngineDesignIntent.cs` — `EngineDesignIntent` record and `EngineIntentRating` enum describing a variant's intended role/qualities.
- `EngineVisualDefinition.cs` / `EngineVisualGeometry.cs` — engine visual definition, visual mode/state, and module-local mesh parts/triangles/material roles.
- `EnginePresentationSnapshot.cs` — immutable per-engine/per-mount presentation state published for rendering (exhaust glow etc.).
- `EngineMount.cs` — live hull-owned engine socket and its installed engine instance.
- `EngineDefinition.cs` — immutable engine-family data including validated SI mass, maximum forward thrust, directional fractions, rotational torque, harmony count/endpoints, and quadratic harmony resolution.
- `EngineInstance.cs` — unique installed engine condition and simulation-owned selected harmony state.

**Cockpit/**

- `CockpitDefinitions.cs` — cockpit mount/module definitions plus mount-class, facing, and installation-rotation enums.
- `CockpitDefinitionLibrary.cs` — immutable cockpit-module registry containing the Aries roof canopy, Cosmo C1 sport cockpit, Asterisk starboard command blister, Beren underslung command pod, and Antega C5 civilian bridge.
- `CockpitCommandTopics.cs` — command-bus topic constants for canopy and internal cockpit lights.
- `InstalledCockpit.cs` — simulation-owned installation/runtime state and mount → installation → module camera-pose resolution.
- `CockpitVisualGeometry.cs` — immutable module-local cockpit mesh parts and material roles owned by cockpit definitions.
- `AriesCivilianCockpitGeometryFactory.cs` — C2 mounting body, housing, canopy, frame, dark backing, and light geometry for the Aries civilian cockpit.
- `CosmoC1CockpitGeometryFactory.cs` — compact C1 top sport cockpit geometry: low canopy, housing, frame, backing, and independent light geometry.
- `AsteriskStarboardCockpitGeometryFactory.cs` — compact C2 side-blister housing, forward/outward glass, frame, backing, and independent light geometry.
- `BerenUnderslungCockpitGeometryFactory.cs` — full downward-mounted C2 command pod with collar, housing, faceted canopy, frame, backing, and independent light geometry.
- `AntegaCivilianBridgeGeometryFactory.cs` — broad keyed C5 bridge plug, armoured base and housing, framed forward/side glazing, backing, and restrained light geometry.
- `CockpitPresentationSnapshot.cs` — immutable installed-cockpit root pose and light state published for rendering.

**Physics/**

- `CelestialBody.cs` — runtime star/planet/moon representation: position, mass, rotation state.
- `SimWorld.cs` — container of all live massive/orbital bodies; nearest-star/body queries for sensors.

**SensorData/**

- `EMP.cs` — thread-safe EMP detonation tracking with inverse-square falloff decay over time.
- `Environment.cs` — static query interface for world state; decouples sensors from world representation.
- `GravityCalculations.cs` — pure functions computing net gravitational acceleration from nearby bodies.

**Sensors/**

- `AtmosphericPressureSensor.cs` — passive atmospheric pressure reader; silent in vacuum.
- `ExternalPressureSensor.cs` — passive hull external-pressure measurement with white/pink noise.
- `ExternalTemperatureSensor.cs` — passive skin temperature near stellar photosphere or deep space.
- `GravitySensor.cs` — passive gravity field magnitude + direction, selective noise on strength.
- `LandingPadData.cs` — immutable snapshot of a targeted landing pad (position, normal, size, bay ID).
- `LandingSupportSystem.cs` — computes landing approach geometry, publishes to HUD, damage-based noise.
- `MagneticFieldSensor.cs` — passive magnetic field strength/direction; significant near neutron stars.
- `PassiveSensor.cs` — reusable sensor template applying white/pink noise and external noise sources.
- `PlanetaryCoordinateSensor.cs` — computes/publishes altitude, lat/lon, heading, speeds, temp, pressure.
- `RadiationSensor.cs` — passive total ionizing flux from stellar sources at ship position.
- `SolarSpectrumSensor.cs` — active scan-on-command sensor, publishes normalized spectral bins after a delay.
- `SolarHeatSensor.cs` — passive radiometer for incoming bolometric stellar heat irradiance; no main-bus power, separate from radiation and spectrum instruments.

**Ship/**

- `Ship.cs` — the unique physical object in the universe: position, velocity, normalized orientation, simulation-owned ship-local angular velocity, components, and configuration.
- `ShipPropulsion.cs` — per-engine harmony/directional resolution, shared translational-envelope allocation, installation-oriented force aggregation, hull efficiency, lowest-engine speed ceiling, applied acceleration, snapshots, and diagnostic hover estimates.
- `ShipRotation.cs` — validated box-derived pitch/yaw/roll inertias, torque/inertia angular acceleration, assisted target-rate resolution, and bounded angular-velocity stepping.
- `ShipPresentationBounds.cs` — gameplay-owned composite ship-local bounds from authored hull vertices plus transformed installed engine and cockpit geometry; cached by configuration revision for simulation inertia and presentation framing.
- `SizeClass.cs` — hull class ratings: Small, Medium, Large, Capital.
- `ShipSystemTopology.cs` — simulation-owned functional configuration of one ship: slot occupancy, bus ports, and connections.

**Root**

- `FlatHyperspaceConstants.cs` — tunable 2D hyperspace travel: speed, disturbance field, dropout, alignment.
- `FlightConstants.cs` — shared Newtonian/slipstream physics constants: thrust taper, reverse ceiling ratio, station zones, X-stop, and assisted-rate limits; Newtonian harmony endpoints are engine-owned.
- `FlightMode.cs` — enum: Docked, SystemNewtonian, SystemSlipstream, AtmosphericNewtonian, AtmosphericSlipstream, EnteringFlatHyperspace, FlatHyperspace.
- `HyperspacePlane.cs` — 2D hyperspace plane defined by ship up-vector + position; projects stars onto the plane.
- `PlayerInput.cs` — immutable input snapshot (translation, lift-channel selection, normalized assisted rotation commands, toggles), read once per sim tick.
- `Simulation.cs` — 60 Hz background sim loop: clock, environment, physics, power, damage, radar, publish.

---

## Inferior.Rendering

3D rendering utilities and the per-subsystem GPU-mesh owners extracted this session. Depends on Core, Gameplay. 28 source files (re-verified against `git ls-files Inferior.Rendering` on 2026-12-16).

- `Camera3D.cs` — quaternion free-look camera, origin-shift rendering, `RenderScale` constant (`1e-9`), `ToRenderSpace`.
- `ArbitraryReferenceAxis.cs` — shared "pick an axis not near-parallel to this direction" primitive for building a basis from a single direction.
- `BasicEffectPresets.cs` — shared unlit vertex-colour `BasicEffect` preset for debug lines/grid overlays.
- `CelestialBodyRenderer.cs` — star/planet body+glow+atmosphere drawing, orbit rings, planet-sphere GPU meshes (own UV-sphere tessellation, independent of `MeshFactory.CreateSphere`).
- `ChamferedBox.cs` — generic axis-aligned chamfered-box geometry (6 faces/12 edge chamfers/8 corners) from one canonical 24-vertex set, auto-corrected winding.
- `DetailLevel.cs` — render detail-tier enum (accepted by several draw calls, not yet used for LOD branching).
- `DynamicLitMaterialSettings.cs` — named specular presets (Off/Subtle/Default/Strong/Tight) for `DynamicLit*` draw calls.
- `EngineMeshBuilder.cs` / `EngineGpuMesh.cs` — build and upload authored engine visual geometry, including the mirrored-across-hull-X winding flip.
- `GeometryBuilder.cs` — face/winding helpers (`AddConvexFace`/`AddFace`), `BuildDynamic` (VertexPositionNormalColorTexture, White baked, ship hull/nacelle/pylon), `BuildBaked` (VertexPositionColor, currently no callers).
- `GpuBufferFactory.cs` — shared VertexBuffer/IndexBuffer creation for the semantic-hull, cockpit, and engine GPU-mesh uploaders.
- `MeshFactory.cs` — sphere/ring/billboard-quad/box mesh generation. `CreateSphere` is used (star sphere); `CreateBox`/`CreateQuad` are dead code (zero callers) — early prototype geometry that predates station generation, superseded in spirit by `ChamferedBox`/`StationGenerator.PrepareBoxHullMesh`, never wired up or removed.
- `MeshRenderer.cs` — draws over the shared `LitSurface.fx` effect (Content/Effects/LitSurface.fx): `DrawDynamicLit` / `DrawBakedColorLit`, plus station-only shadowed variants for Phase B (`DynamicLitShadowed`, `BakedColorLitShadowed`). DynamicLit callers share explicit specular/shininess, material-map, bump-strength and render-space eye-position binding; the default eye remains `Vector3.Zero` for origin-shifted `Camera3D` passes. `DrawDecalLit` (projected surface markings): same ambient+N·L lighting, real texture alpha output instead of DynamicLit's hard-coded 1.0 — caller sets an alpha-blend `BlendState` and a small `presentationDepthBias` (decals sit exactly on their receiver surface).
- `RingPrimitive.cs` — shared ring-mesh scratch buffer + draw, used by celestial-body and station orbit rings.
- `SceneLighting.cs` — scene-level directional light parameters (SunDirection/Ambient/SunColour) shared by all 3D passes; `LightFactor(normal)` is the canonical N·L-vs-ambient formula.
- `SemanticHullMeshBuilder.cs` / `SemanticHullGpuMesh.cs` — build and upload authored semantic ship-hull geometry from `SemanticHullGeometry`, grouped by render role (structural/engine-mount/cargo-door/cockpit frame/cockpit glass); validates winding against the author-declared outward normal.
- `ShipMeshRenderer.cs` — owns and draws ship hulls plus installed engine/cockpit child modules through the same DynamicLit material/effect path. Cockpit rendering consumes the simulation-published root pose and definition-owned geometry. Object Designer can pass an in-memory hull override, local render scale and preview eye position, then invalidate the semantic mesh cache after edits. Also owns a small baked-line debug-glyph renderer (surface-role axis labels), independent of the station bitmap-font/`PlanarTextGeometry` text path.
- `CockpitMeshBuilder.cs` / `CockpitGpuMesh.cs` — validate and upload definition-owned cockpit triangles into material-separated GPU parts.
- `SkyboxRenderer.cs` — starfield background: `Build` (static)/`Load`/`Draw`.
- `SurfaceMarkingProjector.cs` — `readonly record struct` describing a projected surface marking's 2D coordinate frame (Origin/Right/Up/Forward) plus finite width/height/depth, atlas UV region, and tint; `Create` derives a validated proper-handed frame from a projection direction + up-reference.
- `SurfaceMarkingGeometry.cs` — `Project`: clips receiver triangles against a `SurfaceMarkingProjector`'s volume (Sutherland-Hodgman in projector-local space) and emits new, separate decal geometry — the receiver mesh itself is never modified. Generic: no knowledge of containers/ships/stations; an optional per-triangle predicate is the receiver-selection hook.
- `StationBrightnessTuning.cs` — live-tunable decoration-brightness multiplier, variant value floor, compression strength, and saturation falloff for station texture generation; baked defaults after Brief B5.
- `SunTuning.cs` — live-tunable sun glare/disc parameters (glare layer alphas, size multiplier, disc floor pixels) backing the sun tuning panel.
- `Type1HullFactory.cs` — builds the Type-1 (legacy fallback) ship hull/nacelle/pylon meshes, used only when a hull has no `VisualGeometry`.
- `VertexPositionNormalColorTexture.cs` — the shared lit-mesh vertex format (position/normal/colour/UV/`ArtificialLight`).
- `WindingCorrection.cs` — the one centralized "does this triangle/quad face the intended direction, and if not flip it" implementation (A1 winding consolidation).

---

## Inferior.UI

Self-contained UI framework. Depends on Core only.

**Root**

- `Alignment.cs` — horizontal/vertical text alignment enums.
- `BlinkClock.cs` — global timer driving synchronized LED blink phases across all `LedIndicator`s.
- `Control.cs` — base class for all UI controls: hierarchy, layout, overflow-aware clipping/hit testing, input routing, theme support.
- `FontHelper.cs` — safe font wrappers, sanitizing text before measuring/drawing to prevent crashes.
- `InputState.cs` — immutable per-frame input snapshot (mouse, keyboard, typed chars) with edge detection.
- `OverflowMode.cs` — overflow behavior enum for visible vs clipped control contents.
- `SpritePrimitives.cs` — shared static `DrawText`/`DrawRect`/`DrawRectBorder` helpers.
- `TextFilters.cs` — profanity filter, case-preserving.
- `Thickness.cs` — immutable four-sided layout spacing value.
- `Theme.cs` — visual style config (colours, fonts, geometry); `InferiorDark`/`Light` presets.
- `UIManager.cs` — root UI system: top-level controls, overlay controls/popups, focus, hover, input routing, draw order.
- `UIRenderer.cs` — centralized drawing backend: primitives, buttons, windows, textboxes, clipping, and custom-content SpriteBatch suspension/restoration.
- `UiCustomDrawContext.cs` — graphics-device and clip payload passed to custom UI surface render callbacks.

**Controls/**

- `AnalogueNeedle.cs` — 180° sweep gauge, self-subscribes to DataBus via `Topic`.
- `Button.cs` — clickable button, Space/Enter activation, `Clicked` event.
- `ChoiceGroup.cs` — authoritative mutually-exclusive selection group backed by toggle buttons.
- `DiagramCanvas.cs` — generic value-driven box-and-line diagram; knows nothing about ships, buses, or topics.
- `CollapsiblePanel.cs` — titled panel that can hide/show arranged child content.
- `EdgePanelHost.cs` — sliding edge-mounted panel with tab strip (left/right/top/bottom).
- `GridPanel.cs` — fixed/auto/star row-column layout container.
- `InstrumentMeter.cs` — horizontal bar meter, animated smoothing, self-subscribes via `Topic`.
- `Label.cs` — non-interactive text label, left/centre/right alignment.
- `LedIndicator.cs` — standalone LED lamp: colour ranges, blinking, easing brightness transitions.
- `MenuControls.cs` — simple menu bar, menu buttons, popup menus, and menu items.
- `Panel.cs` — simple container with optional background/border and content padding.
- `ScrollPanel.cs` — clipped vertical scrolling container.
- `StackPanel.cs` — horizontal/vertical stack layout container.
- `SystemConsole.cs` — scrolling message log, priority-coloured, word-wrap/clip line-break modes.
- `TextBlock.cs` — wrapped multiline read-only text control.
- `TextBox.cs` — full text input: selection, multiline, clipboard, scrolling, swear filtering.
- `ToggleButton.cs` — two-state button with pending/confirmed indicator for async feedback; includes `ExclusiveButtonGroup`.
- `Window.cs` — draggable titled window with close button.

**Controls.Cockpit/**

- `CockpitRail.cs` — bottom-anchored sliding panel: tab strip, side wings, connector LEDs.
- `DirectionBall.cs` — 3D direction-vector sphere; filled/hollow dots for front/rear hemispheres.
- `DockingInstrument.cs` — landing aid encoding lateral offset/height/heading/pitch via circle deformation.
- `HudAlertDisplay.cs` — centre-screen alert overlay for system messages, priority-based auto-dismissal.
- `LandingRadarPanel.cs` — top-down approach radar, relative ship position vs. landing pad.
- `RadarDisplay.cs` — tactical radar: range scales, log mode, exclusion zones, LED status.
- `SpectrumGraph.cs` — smoothed filled-area graph for solar/stellar spectrum (Catmull-Rom interpolation).

---

## Inferior.ObjectDesigner

Standalone MonoGame engineering tool for versioned loose object/ship authoring. Depends on Core, Gameplay, Rendering, UI. Copies the game-built Content output and the loose Beren JSON asset into its output directory.

- `Program.cs` — entry point, runs `ObjectDesignerGame`.
- `DesignerSurfaceControl.cs` — UI-owned 2D/3D editor surface bounds and clipping container.
- `Controls/IncidentFaceRow.cs` — list row control for incident-face lookup/cycling in the inspector.
- `ObjectDesignerGame.cs` — Beren editor shell: menu/toolbar, draw-order-separated 3D render-target preview, active orthographic projection, mutually-exclusive projection/constraint choices, multi-select vertex pick/drag/marquee/pan/zoom, numeric coordinate edits, save/reload, diagnostics/status panels, and reuse of `ShipMeshRenderer`.
- `Content/Content.mgcb` — reference content manifest retained for source clarity; the project currently copies built game content instead of invoking a second content build.

**Editing/**

- `ProjectionKind.cs` — top/side/front orthographic projection enum.
- `OrthographicProjection.cs` — screen/model projection math, projection axes, and axis labels.
- `OrthographicNavigation.cs` — orthographic view pan/zoom navigation math.
- `OrthographicVertexHitTester.cs` — screen-space vertex hit testing (`VertexHitCandidate`) for orthographic views.
- `MetricGrid.cs` — metric grid-line generation (`MetricGridLine`) with spacing/opacity for orthographic views.
- `LinearSnapMode.cs` — `LinearSnapMode` enum and `LinearSnap` helpers for snapped vertex translation.
- `EditCommands.cs` — `IEditCommand`, single/multi-vertex move commands, and undo/redo clean-state tracking.
- `VertexDragOperation.cs` — immutable drag-start snapshot for grouped vertex translation: selected stable IDs, original positions, active vertex, constraint mode/reference data, mouse start, and fixed active-face plane data for Face mode.
- `ObjectDesignerSession.cs` — loaded document/session owner: multi-selection, active vertex, active face, last-valid preview hull, rebuild, validation, save/reload, incident-face lookup/cycling, overlay data, and stable-ID vertex mutation.

## Inferior.UI.Test

- `BasicControlInteractionTests.cs` — xUnit coverage for command buttons, toggle buttons, topmost text-box hit regions, disabled controls, and clipped input.
- `ClippingHitTestingTests.cs` — xUnit coverage for single/nested clipping, empty intersections, drawing/input clip agreement, and `OverflowMode.Visible` hit policy.
- `InstrumentedCompositionTests.cs` — fake render-context ordering tests for custom-content suspension/resume, following sibling draw calls, nested clip balance, custom failure cleanup, empty custom clips, and overlay ordering.
- `LayoutControlTests.cs` — xUnit coverage for stack/grid arrangement, Object Designer-like region allocation, resize minima, collapsed panel input behavior, and exclusive choice groups.
- `PanelTraversalTests.cs` — xUnit coverage for visible/hidden/empty sibling traversal and nested depth-first draw order.
- `ZOrderHitTestingTests.cs` — xUnit coverage for overlapping sibling/root z-order, hidden/disabled top controls, and deterministic hit order.
- `InstrumentedCompositionTests.cs` — fake render-context ordering tests for custom-content suspension/resume, following sibling draw calls, nested clip balance, and overlay ordering.

## Inferior.ObjectDesigner.Test

- `DesignerSurfaceControlTests.cs` / `ObjectDesignerCompositionFixtureTests.cs` / `ObjectDesignerEditingTests.cs` — xUnit coverage for designer surface layout/clipping invariants, Object Designer-like composition, command history, multi-selection, save blocking, stable IDs, and projection math.

## Inferior.Gameplay.Test

- `BerenAuthoringJsonTests.cs` — xUnit coverage for Beren authoring JSON load/rejection/round-trip, structured diagnostics, and semantic triangulation.

---

## Inferior.Persistence

Pure IO, no live objects. Depends on Core only.

**Data/**

- `CockpitLayoutRecord.cs` — serializable cockpit-layout snapshot (positions, config).
- `ConsumablesRecord.cs` — serializable reactor fuel/coolant/fuel-rod quantities.
- `HullElementStateRecord.cs` — serializable hull-panel integrity/identity by face.
- `InstalledComponentRecord.cs` — serializable mounted-component record (damage, power, settings).
- `InstalledCockpitRecord.cs` — serializable cockpit installation, rotation, and light state.
- `LogEntryRecord.cs` — serializable timestamped ship-log entry with type and hash chain.
- `ShipRecord.cs` — top-level serializable record bundling all persistent ship state.

**Root**

- `IShipLogRepository.cs` — interface: append/retrieve/validate/delete ship logs.
- `IShipRepository.cs` — interface: load/save/delete/list ship records.
- `LocalFileShipLogRepository.cs` — NDJSON log storage, 32KB pagination, SHA-256 hash chaining + validation.
- `LocalFileShipRepository.cs` — JSON file storage for ship records under the career directory.
- `ShipRecordMigrator.cs` — schema-version validation stub for future `ShipRecord` migrations.
- `ShipSummary.cs` — lightweight record exposing ship ID/hull type/name for list views.

---

## Inferior.Game

Entry point; references everything. Depends on Core, Galaxy, Gameplay, Persistence, Rendering, UI.

**Root**

- `InferiorGame.cs` — MonoGame game class: owns the state machine, window mode, simulation lifecycle; global Ctrl+C rising-edge screenshot trigger (captured at end of `Draw()` via `Platform.HostServices`).
- `Program.cs` — entry point, instantiates and runs `InferiorGame`.
- `EngineDebugConfigurations.cs` — debug engine-configuration cycle (Mule H2 pair → Needle H2 pair → none) with HUD notification text.
- `Properties/AssemblyInfo.cs` — assembly attributes (e.g. `InternalsVisibleTo` for tests).
- `Content/Effects/` — compiled HLSL effects: `LitSurface.fx` (shared lit-surface shader: DynamicLit/BakedColorLit/shadowed/DecalLit techniques), `ShadowCaster.fx` (StationMap depth caster), `Atmosphere.fx` (analytic chord-length atmosphere shell), `EngineExhaustGlow.fx` (engine exhaust glow pulses).
- `SpaceSimulation.cs` — sim-thread authority for the player ship and general `WorldObjectRegistry`; deterministically creates free shipping-container objects on system install, owns their independent `DynamicsParent` state, initializes station releases with centre velocity plus `omega x r`, and integrates rail-coherent gravity at the explicitly retained object-state timestamp. At the completed-tick boundary it atomically publishes one immutable `SimulationPresentationSnapshot` containing the same-generation ship and world/container snapshots; world rebuilds never publish out of band. Also owns ship physics, canonical station relocation, and player-hull cycling.
- `Ships/PlayerShipCycleCatalog.cs` — stable Aries -> Cosmo -> Asterisk -> Beren -> Antega -> Aries order used by the simulation-owned cockpit control.
- `TargetingSystem.cs` — maintains radar contacts, nav target, and hyperspace target for the player.

**States/** — game states + payloads

- `SystemSpaceState.cs` — primary file: fields, ctor, `OnEnter`/`OnExit`/`OnResize`/`Update`/`Draw`/`HandleKeyboard`. In-system 3D flight (all `FlightMode` variants). `Update` reads one `SimulationPresentationSnapshot` and derives both frame ship/camera and world-object state from that generation.
- `SystemSpaceState.CalibrationCube.cs` — fixed-position 10m lighting test-card cube near the starter station: six axis-coded face albedos + labels, rails orientation, `DrawDynamicLit`.
- `SystemSpaceState.CelestialBodies.cs` — nearly empty; one Stations-owned texture helper left (`CreateNavGlowTexture`).
- `SystemSpaceState.Containers.cs` — main-thread container GPU-resource cache and draw path keyed by `WorldObjectId`; consumes simulation snapshots for transforms and never owns container kinematics.
- `SystemSpaceState.Helpers.cs` — coordinate math, reference-frame tracking, proximity speed scale, near-clip, `EnterSystem`; system change invalidates resident presentation resources before replacing lightweight system data; starter-station relocation plan (`StarterSystemSelector`-selected station, 500 m stand-off), `SystemMapStationArrivalStandOffMeters` (2 km), and the calibration-cube `RailsOrientation` helper.
- `SystemSpaceState.StationResidency.cs` — presentation owner for the lightweight station visual catalogue, asynchronous CPU preparation request/token, render-thread upload, zero-or-one `StationVisualPackage`, bounded residency diagnostics, actual/conservative bounds, and idempotent disposal of all station-owned CPU/GPU/texture/shadow resources. Simulation/system data remains authoritative for station identity and orbit.
- `SystemSpaceState.Ship.cs` — spawn/input mapping, bounds-centred third-person camera math, cockpit-layout capture.
- `ChaseCameraState.cs` — persistent chase/orbital direction, radius, and roll; enforces a generic minimum framing radius from snapshot-published composite ship bounds.
- `SystemSpaceState.Shadows.cs` — renders the resident package's StationMap only (none when no detailed station is resident): lazy 8192² standard / 16384² mega target owned by that package, CullNone caster pass, fitted station-local light camera, F6/F7/F8/F9 diagnostics. Hull/deco caster buffers and exact caster bounds are package-owned and disposed on residency change. `HasMeshFactoryHull` is the GraphicsDevice-free decision for MeshFactory hull casters; a safety warning catches modules with no hull caster.
- `SystemSpaceState.Skybox.cs` — star hover/click hyperspace-target selection (rendering itself lives in `SkyboxRenderer`).
- `SystemSpaceState.Stations.cs` — lightweight dots/orbit rings for every station; detailed hull/deco/glass/glow drawing only for the resident package. Actual resident bounds gate far/mid/near tier intersection so the complete mesh is not blindly submitted to all passes.
- `SystemSpaceState.Targeting.cs` — `FeedRadarContacts`/`UpdatePadTargetPosition` (world state → targeting system).
- `SystemSpaceState.ShipPositionMarker.cs` — debug own-ship position marker/axes and post-relocation ship-render diagnostic.
- `SystemSpaceState.Specular.cs` — Brief S1 specular presets (`K` cycles Off/Subtle/Default/Strong/Tight; default Tight).
- `SystemSpaceState.SystemMaterials.cs` — installs the system-lifetime M1 `SystemMaterialLibrary` and publishes its diagnostics.
- `SystemSpaceState.ZoneDebug.cs` — Ctrl+F4 zone-type debug overlay reading `PlacedModule.DebugZones`.
- `CockpitLayout.cs` — snapshot of open cockpit panels + active tabs, persisted across state transitions.
- `GalaxyMapPayload.cs` — return-to-flight payload for `GalaxyMapState` (star, time, spawn pos/orient).
- `GalaxyMapState.cs` — top-level galaxy map: camera, star selection, search, jump targeting; first-entry default system comes from `StarterSystemSelector.SelectStar`.
- `SystemMapPayload.cs` — transition payload from `SystemSpaceState` to `SystemMapState`.
- `SystemMapState.cs` — 2D orbital map of a star system: zoom/pan, time compression, nav selection.
- `SystemSpacePayload.cs` — entry payload for `SystemSpaceState` (spawn location, nav targets).

**Input/**

- `StationCycleController.cs` — debug station-cycle (Ctrl+F12 rising edge): orders system stations, issues relocation requests by `PersistenceId` via the canonical relocation path.
- `StationCyclePlatformInput.cs` — platform chord detection helper for the cycle control.
- `ShipInputMapper.cs` — keyboard/mouse → `PlayerInput` mapping (thrust axes, rising-edge toggles: V assist, G slipstream, X X-Stop, Z afterburner).
- `MouseLookRebaser.cs` — mouse-look pitch/horizontal input with cursor rebasing.
- `CockpitLightDebugInput.cs` — F1 / Ctrl+F1 canopy and Shift+F1 internal cockpit-light debug toggles.
- `EngineDebugCyclePlatformInput.cs` — platform chord detection for the debug engine-configuration cycle.

**Platform/**

- `HostServices.cs` — host-system (OS) concerns kept out of game/simulation code; `SaveScreenshot(GraphicsDevice)` reads the backbuffer on the render path, backgrounds the PNG encode/file write to `Screenshots/`.

**Hyperspace/**

- `FlatHyperspaceController.cs` — owns flat-hyperspace flight: preamble alignment, travel, drop-out, overlay.
- `GridHyperspaceSheetRenderer.cs` — draws the two hyperspace corridor-wall sheets.
- `IHyperspaceSheetRenderer.cs` — sheet-renderer interface + `PlaneBasis` struct.

**UI/**

- `CockpitUI.cs` — fields, constructor (full instrument/panel/rail construction), `Dispose`, lifecycle, subscriptions, and the CTRL-panel `NEXT SHIP` command button.
- `CockpitUI.DirectionBalls.cs` — direction-ball updates, radar-contact notify.
- `CockpitUI.Hud.cs` — 2D HUD drawing (`DrawHud`, atmo panel, projected ship-forward reticle, UI-tree/alert draw).
- `ShipForwardReticleProjector.cs` — pure camera-originated ship-forward ray projection with viewport-edge clamping; independent of velocity and ship-centre convergence.
- `CockpitUI.Targeting.cs` — targeting HUD drawing, radar/landing-radar/targeting-dirball updates.
- `DriveInstrumentPanel.cs` — right cockpit-rail wing: drive mode, Newtonian engine harmony or slipstream harmonic, and speed readouts.
- `EngineeringPanel.cs` — Inferior-specific adapter between the ship-engineering bus projection and the generic `DiagramCanvas`; subscribes only while its edge panel is open.

**ShipBuilder/**

- `ShipBuilder.cs` — fluent builder for constructing `Ship` from `ShipRecord`; resolves hull-authored cockpit and engine defaults, installing each configured engine mount independently (other component/persistence mapping remains mostly stubbed).
- `ShipExtensions.cs` — mapping between the `Ship` domain object and `ShipRecord` persistence.
- `ShipPersistenceService.cs` — async load/save bridge between `Ship` and `IShipRepository`.

**Containers/**

- `CommodityType.cs` — enum of cargo types (Food, Electronics, Fuel, Weapons, Contraband).
- `ShippingContainer.cs` — immutable container-specific domain data keyed by `WorldObjectId`; contains no mutable transform or render buffers.
- `ShippingContainerGeometry.cs` — generated CPU mesh arrays used only by the presentation side.
- `ShippingContainerFactory.cs` — creates container domain data and deterministically generates its separate mesh representation; geometry is shared by free-object rendering and station-baked decoration.
- `ContainerSurfaceMarking.cs` — proof-case placement of a `SurfaceMarkingProjector` ("TEST 123") onto a container's Z+ inset face (the face with real seeded recessed cells — Y+/Y- are plain); the only container-aware part of the marking pipeline, everything else in `Inferior.Rendering` is generic.

**Station/** — procedural station generation

- `BitmapFonts.cs` — 5×7 pixel bitmap font glyphs (A–Z, 0–9, space, hyphen, plus) with lit-pixel queries; the glyph source both `PlanarTextGeometry` and `TexturePainter` read.
- `DockingBayHull.cs` — `MeshFactory`-built docking-bay hull: chamfered walls, door frame, throat, interior walls; pad-driven sizing via `DockingBayLayout`.
- `DockingBayLayout.cs` — `DockingBayLayout.Compute`: seeded pad-mix envelope/door-dimension derivation for docking bays.
- `PlacedModule.cs` — a placed station module: transform, decoration meshes, lights, ports.
- `PlanarTextGeometry.cs` — the sole low-level bitmap-font-to-mesh authority for text on any planar 3D surface (containers, tanks, docking-bay signage, calibration cube, landing pads, megastation identity/pad markings). `DeriveFrame` guarantees a proper-handed `(right, up, normal)` triple from a caller-supplied surface normal + reading direction, throwing rather than emitting a reflected frame — see `Docs/architecture-inventory-A1.md` for where mirroring can still arise from a caller's own choice of reading direction.
- `StationArchetypes.cs` — port-scoring/category-biasing growth strategies (cluster, linear-spine, hub-spoke).
- `StationCableGenerator.cs` — routes cable bundles between greeble connectors on module faces.
- `StationDecorator.cs` + `.Antennas.cs`/`.Containers.cs`/`.Faces.cs`/`.Greebles.cs`/`.Lights.cs`/`.Panels.cs`/`.Pipes.cs`/`.Structures.cs`/`.Tanks.cs`/`.Windows.cs`/`.Zones.cs` — adds per-module decoration (windows, hatches, antennas, dishes, lights, pipes, tanks, containers, panel seams, zoning); split into 11 `partial` files by section, pure move, see `!current-state.md`'s "StationDecorator mechanical split" entry. `StationDecorator.cs` itself holds `Decorate`/policy/AO; tags `mesh.CurrentDecorClass` before each pass call (Phase C); `DecorCastingPolicy` is the static `DecorClass → bool` casting-policy table (with `C1Classes`.. `C4Classes` rollout groupings), the executable form of `Docs/station-lighting-pipeline-spec.md`'s documented casting policy.
- `StationIndustrialPrimitives.cs` — shared industrial-greeble primitives (tank core/cap geometry, vent framing) factored out of `StationDecorator.Tanks.cs` for reuse by megastation infrastructure.
- `StationWindowVisuals.cs` — window/porthole/cupola visual geometry helpers used by `StationDecorator.Windows.cs` and megastation window placement.
- `StructuralTrussFactory.cs` — stateless reusable box/triangular manufactured lattice geometry, used by megastation wall/ceiling trusses and shelf structures.
- `StationGenerator.cs` — builds stations by port-to-port module attachment and collision detection. `PrepareCpu` creates module/decor geometry, flat/AO variants, megastation geometry, procedural texture pixels, final vertex/index arrays, shadow-caster selections/bounds, and the ordered station upload plan without a `GraphicsDevice`. The legacy standalone `Generate` convenience path still uses `UploadPrepared`; dynamic residency uses the frame-budgeted session instead.
- `StationModuleDefinition.cs` — hull definition for a module: bounding box, category, ports, mesh factory, weight.
- `StationModuleMesh.cs` — CPU-side mesh accumulator for quads/triangles in local module space. Phase C: `DecorClass` enum + `CurrentDecorClass`/`DecorClassRanges`; every index-appending call records its range via `RecordDecorClassRange`; `PrepareIndexRanges` performs the same compact remap as `BuildIndexRanges` but returns final CPU arrays for worker-side upload preparation; `ComputeFaceRangeBounds`/`ComputeIndexRangeBounds` return module-local AABBs used by shadow fitting.
- `StationModuleRegistry.cs` — registry of all module types (hab, cargo, docking, science, connector).
- `StationPort.cs` — attachment point on a module: size, category filters, terminal/docking flags.
- `StationPreparationTask.cs` — station-specific worker boundary and exactly-once task observation handle. Request-token `OperationCanceledException` becomes a normal cancelled outcome inside the delegate; unrelated exceptions remain fault outcomes. Normal polling and reset/state-exit detachment are the two explicit observation paths.
- `StationProfile.cs` — generated station attributes: economy, age, wealth, population.
- `StationTextureRegistry.cs` — deterministic procedural panel texture-pixel preparation plus render-thread upload helpers; station variants are package-owned, not globally cached.
- `StationVisualResidency.cs` — GraphicsDevice-free `StationVisualResidencyPolicy` (default 200 km load / 250 km unload with visual-class overrides), deterministic hysteresis/request-sequence state machine, and the zero-or-one disposable package slot used by `SystemSpaceState`.
- `StationVisualUpload.cs` — station-specific 2 ms cooperative upload scheduler, ordered resource metadata, accumulated/frame/operation timing, oversized-operation detection, resource ownership transfer, and frame-budgeted cancellation/failure cleanup. It contains no `GraphicsDevice` dependency and is exercised directly by lifecycle tests.
- `MegastationVisualLod.cs` — projected-size point/macro/complete megastation LOD policy and hysteresis state (independent of render depth tiers).
- `StationYagiAntenna.cs` — Yagi antenna element builder: randomized geometry and placement.
- `SurfaceTexture.cs` — enum of surface types (CleanPanel, TechPanel, Glass, etc.).
- `TexturePainter.cs` — CPU pixel-buffer text drawing using `BitmapFonts` (class name inside is `TextPainter`).
- `TextMarkingAtlas.cs` — builds/caches one shared RGBA `Texture2D` per (text, pixelScale) from `TextPainter`, for use as a `SurfaceMarkingProjector.AtlasRegion` source; RGB=white glyph, alpha=coverage, transparent elsewhere. Process-lifetime cache, no disposal path (simplification noted in the file itself).
- `TexturePalette.cs` — per-economy colour scheme (base/accent/grime, panel noise/contrast).

**Station/Megastations/** — occupancy-generated megastation structural path plus the presentation layers built on top of it. 49 source files; this section was significantly incomplete (20/49 listed) until the A1 inventory pass (2026-09-11) — one-liners below for the newly-added files are name/class-derived, not individually deep-read the way `Inferior.Rendering`'s were; treat as a locator, verify against the file for anything load-bearing.

*Structural massing (Prototypes A→C2, see `!current-state.md`):*

- `ConnectivityValidation.cs` — GraphicsDevice-free validation of occupied-volume connected components and sealed empty cavities.
- `BoundaryMeshValidation.cs` — CPU-side final-array mesh validation for finite vertices, bounds, degenerates, duplicate triangles, open/non-manifold edges, T-junctions, and sliver components.
- `BoundaryTopology.cs` — exact-grid boundary face/edge/vertex topology classification and conservative chamfer eligibility.
- `BoundaryTopologySignature.cs` — canonical semantic SHA-256 signature for boundary topology and chamfer eligibility.
- `CornerRegionGenerator.cs` — plans and applies eight shared corner-region masses around the structural core.
- `EdgeRegionGenerator.cs` — plans and applies twelve shared edge-region profiles plus face-region support shoulders.
- `ExteriorSpace.cs` — flood-fills externally accessible empty cells and tests exposed structural faces.
- `MegastationMassingSignature.cs` — canonical SHA-256 signatures for accepted megastation occupancy/massing regression fixtures.
- `MegastationPrototypeGenerator.cs` — CPU/GPU entry point for megastation generation, diagnostics, and single-module station-model wrapping.
- `MegastationPrototypeMeshBuilder.cs` — consumes regularised occupancy boundary topology, validates sharp/final meshes, and emits the current render mesh with debug colour modes.
- `MegastationPrototypeSettings.cs` — generation settings, development-selection source, and generator/seed compatibility version declarations.
- `MegastationSeed.cs` — stable semantic FNV-style seed derivation for megastation subsystems.
- `RegionPlans.cs` — stable region identities and edge/corner plan records.
- `SliceGrid.cs` — deterministic non-uniform rectilinear grid, core ranges, exterior layers, and cell coordinate helpers.
- `StructuralOccupancy.cs` — compact per-cell occupancy flags, owner metadata, and stable region ids.
- `StructuralVolumeGenerator.cs` — fills the current cuboid structural core occupancy baseline.
- `SurfacePatch.cs` — exposed-face patch records and patch-local coordinate discovery.
- `TopologyRegularisation.cs` — `TopologyRegulariser`: C0's material-only topology-regularisation pass between raw massing and mesh generation.
- `UrbanGrowth.cs` — monotonic face-interior district/depth-map growth for each major surface patch.
- `UrbanStyle.cs` — station-wide style tendencies and deterministic per-face settings modifiers.
- `MegastationDevelopmentPolicy.cs` — one authority for the development-time ordinary-vs-megastation decision (which stations in the galaxy become megastations).

*Zoning, presentation substrate, materials:*

- `SemanticZoning.cs` — Z1 deterministic semantic-zone assignment from exact boundary topology (`MegastationSemanticZoningResult`).
- `MegastationWindows.cs` — `MegastationWindowPlanner`: Z2a deterministic habitation-window geometry.
- `MegastationLighting.cs` — `MegastationLightingPlanner`: Z2b topology/role-driven glow lights.
- `MegastationPlanarRegions.cs` — canonical CPU-side connected coplanar substrate shared by G1 attachments, G2a infrastructure, Fabric, mega-greeble, and Service Channels.
- `MegastationSurfaceFeatureIndex.cs` — generation-local projection of windows/light fixtures into each planar region's UV frame for fast planner queries.
- `MegastationAttachments.cs` — `MegastationAttachmentTransform`: G1 attached secondary-structure (module-as-greeble) placement/transform.
- `MegastationInfrastructure.cs` — `MegastationInfrastructurePlanner`: G2a native machinery-housing/ventilation/tank installations.
- `MegastationMegaGreebles.cs` — `MegastationMegaGreeblePlanner`: mega-greeble solar arrays (`SurfaceArray`, `RadialSolarWing`) and parabolic dishes — locked, see `!current-state.md`.
- `MegastationFabricStructures.cs` — `MegastationFabricPlanner`: Fabric architectural layer (`UtilityHall`/`SteppedBlock`/`Warehouse`/`TechnicalTower`/`MachineryBlock`/`ServiceCompound`).
- `SystemMaterialLibrary.cs` — M1 shared system-lifetime material library (`DullStructuralMetal`/`PaintedCoatedMetal`/`HeavyIndustrialPlate`/`CleanTechnicalAlloy`), reused by structural hull and Fabric.
- `MegastationServiceChannels.cs` — SC1/SC2/SC2a deterministic planar network planner (primary trunks, light/channel-rich secondary composition, turns, covered utility-junction variants, dead ends and bridges), full-footprint support/reservation rejection, false-trench and node visible/caster emission, M1 material grouping, diagnostics, and Debug route/node lines.
- `MegastationChannelComposition.cs` — SC3: derives buildable G2/Fabric relationships from the authoritative SC2 channel plan, making those layers channel-aware.

*Flight interior, entrances, artificial lighting (H1 series):*

- `MegastationInteriors.cs` — `MegastationInteriorPlanner`: H1/H1a/H1b protected flight cavity, exterior throat, and the thick-walled tube replacing the raw excavation.
- `MegastationApproachFixtures.cs` — H1e's accepted crown/face-mounted approach-guidance-beam fixture, shared by both mount styles.
- `MegastationArtificialLighting.cs` — H1c-A/B static per-vertex artificial interior lighting (direct sources + weak bounce term).
- `MegastationArtificialOcclusion.cs` — H1c-C generation-only visibility scene for static artificial light against structural mass and major occluders.
- `MegastationInteriorHaze.cs` — H1h distance-based interior colour-separation presentation policy (halted proof of concept, not finalized atmosphere).

*Landing infrastructure and Mega Shelves (L series):*

- `MegastationLandingDistrict.cs` — `MegastationLandingPadAssemblyStandards`: Landing Site/pad geometry, frontage, markings, and identity placards (includes several `PlanarTextGeometry.Add` call sites).
- `MegastationBayHabitation.cs` — `MegastationBayHabitationPlanner`: L3a/L3b sparse habitation windows and facility/gallery selection on bay walls.
- `MegastationBayFacilities.cs` — `MegastationBayWallCompositionPlanner`: coordinates habitation/facility/truss/cable/utility wall composition into one plan (L3b.2).
- `MegastationBayStructuralTrusses.cs` — `MegastationBayStructuralTrussPlanner`: L3d-A deterministic wall/ceiling truss fields via the shared truss factory.
- `MegastationBayUtilities.cs` — `MegastationBayUtilityPlanner`: L3d-B cable-trunk/branch/junction-box networks anchored to wall frames.
- `MegastationBaySecondaryUtilities.cs` — `MegastationBaySecondaryUtilityPlanner`: L3d-C rigid pipe banks, transverse supports, manifolds, vents, hatches, ladders.
- `MegastationMegaShelves.cs` — macro-structural shelf planner: Cantilever/Corner/FullSpan shelf families (L4a-c).
- `MegastationBookcases.cs` — stacked multi-level Bookcase shelf composition (L4d-g).
- `MegastationShelfLighting.cs` — L4f shelf-owned static work floods and paired obstacle beacons.

*Bolon (separate molecular-vessel megastation archetype):*

- `BolonMegastations.cs` — `BolonVesselRelationshipMode` + B1: low-degree molecular graph of joined C60 pressure vessels.
- `BolonMegastationSurfaces.cs` — `BolonSurfacePresentationPlanner`: B2 vessel-wide surface-history material regions.
- `BolonPentagonalUtilities.cs` — `BolonPentagonalUtilityPlanner`: B3a pentagonal reinforcement collars/irises/rosettes.
- `BolonAmbassadorBay.cs` — B4a/B4a.1: one deterministic flyable ambassador bay on a reserved hex face, with H1e-style approach beams and a rear visitor port.

---

## Inferior.Game.Test

- Test files are not listed exhaustively; use `git ls-files '*Tests.cs'` for the full set.

- Test execution is repository-wide and tiered by `Directory.Build.props`: `dotnet test Inferior.slnx`
  uses `TestProfiles/Fast.runsettings` and excludes `[Trait("Category", "Slow")]`; passing
  `-p:RunSlowTests=true` selects `TestProfiles/All.runsettings`. Slow tests cover production-scale
  generation, seed sweeps and broad preparation/integration. See `testing-ai.md` for commands and
  classification/verification policy.
- `MegastationPrototypeTests.cs` — xUnit coverage for the occupancy-generated megastation prototype: slice grid, exterior flood fill, face/edge/corner ownership, connectivity, massing signatures, version/seed compatibility, and mesh sanity.
- `StationVisualResidencyTests.cs` — GraphicsDevice-free boundary/hysteresis, deterministic selection/tie, explicit supersession, system reset, stale-result rejection, visual-class override, zero-or-one package, lightweight-data independence, and repeated-disposal coverage.
- `ShipRecordContainmentTests.cs` — xUnit test enforcing that `ShipRecord` only appears in `ShipBuilder`/`ShipExtensions`/`ShipPersistenceService`.
- `WorldObjectFoundationTests.cs` — GraphicsDevice-free identity, registry, free-motion, immutable snapshot, simulation-owned multi-container coverage, synchronous presentation-generation coherence, and a real-background-simulation torn-generation regression probe.
- `WorldObjectGravityTests.cs` — generated period/rail-acceleration agreement, 10-minute/1-hour/6-hour station-coincident integration and timestep convergence, explicit current-state-time regression, Hill-scale dynamics-parent transitions, station `omega x r` release velocity, and X-Stop/reference independence.
