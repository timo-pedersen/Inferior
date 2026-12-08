# Inferior — Sensor Array Design

> **Status: draft for review (2026-12-08).** Not yet authoritative. Replaces the chat-generated
> "Inferior sensor array — proposed design" of the same date. Once Timo accepts it, a compact
> `Docs-ai/sensor-array-ai.md` will be derived from it and the invariant changes in
> [Appendix A](#appendix-a--draft-invariant-changes) will be applied to `Docs-ai/!invariants.md`.
>
> Sections marked **Proposal** are a suggested default that still needs Timo's decision.
> Sections marked **Open** have no proposed answer yet.

---

## 1. Purpose

Each ship has one simulation-owned **Sensor Array**. It is the ship's single source for
*instrument values*: periodic readings from sensors and from components (temperatures, charge,
power, pressures, spectra, scan results). Cockpit instruments read the array and nothing else
(with a short, explicit list of exceptions; see §11).

The array replaces the routine sensor/instrument telemetry carried today on
`DataBus.ScalarTelemetry`, `VectorTelemetry`, `SpectrumTelemetry`, `TelemetryInfo`, `DeviceInfo`
and `DeviceState`.

Goals:

- One authoritative, coherent place for instrument values, with metadata and quality.
- Sampling at fixed simulation-time intervals, usually well below the 60 Hz simulation rate.
- Values that degrade gracefully: a gauge can show *initializing*, *partial* or *stale*
  instead of going blank. This is deliberate gameplay, not error handling.
- No steady-state managed allocation on the polling path (see §10).

Non-goals (for now):

- User expressions or computed outputs in the cockpit.
- Trend history. The array holds the latest reading per output; history is a possible later
  extension (§14).
- Redesigning the UI controls themselves. That is a separate task (§13).

---

## 2. Bus vs. array

| | DataBus / CommandBus | Sensor Array |
|---|---|---|
| Nature | Real-time and event traffic | Periodic instrument values |
| Rate | Every tick (60 Hz) or per event | Per PollGroup, e.g. 0.1–10 s |
| Retention | Per topic policy (event/state) | Latest reading per output |
| Examples | Commands, system messages, alerts, radar contacts, docking aid | Temperatures, charge, pressure, gravity, spectra, scan results |
| Producer | Anyone on the simulation side | Registered sensors and components |
| UI access | Explicit exceptions only (radar, docking) | All ordinary instruments |

`CommandBus` keeps its current role: discrete UI actions that affect the simulation (start
scan, cancel scan, clear fault) are commands.

`DataBus.SystemMessages` keeps its role for events. The array may *publish* events there, for
example when an output crosses into a critical band (§9.4).

---

## 3. Ownership and threading

- The simulation thread owns the array: registrations, the poll schedule, device state,
  current readings, and observed min/max.
- Sensors and components advance their own state in their own `Tick` (power, initialization
  progress, scan progress, faults). The array never ticks them.
- The array reads at PollGroup boundaries on the simulation thread, after all sensor and
  component ticks for that simulation step (ordering in §8.3).
- After a poll that changed anything, the array publishes a **snapshot** for UI readers.
  A reader always sees one complete, coherent snapshot: names, values, quality and device state
  from the same poll. Snapshot mechanics are in §10.
- The UI never calls into the array, a sensor, or a component. It reads the latest snapshot.
- The sensor-array snapshot is its own publication, separate from the presentation generation
  in invariant §2. It carries instrument values, not spatial/rendering facts, and the two are
  never combined.

**Proposal — simulation-side consumers.** Simulation code that needs an *instrument* value
(e.g. an alert rule) reads the array's live store directly on the simulation thread.
Simulation code that needs *physical truth* for control (autopilot, physics, landing support's
geometry) keeps reading simulation state directly; it is not an instrument consumer.

---

## 4. Identity and addressing

### 4.1 Address

An output is addressed as:

```text
<mount>/<output>
```

- `<mount>` identifies **where** the instrument is installed on this ship.
- `<output>` is a stable output ID declared by the instrument model (e.g. `Flux`,
  `CoreTemperature`, `Spectrum`, `PeakWavelength`).

Addresses are stable across save/load and independent of display names. A cockpit binding
stores the address only.

### 4.2 Slot-mounted instruments

Larger sensors and all components occupy hull slots. `HullSlot.SlotId` is already documented
as a stable persistence key and `Ship.SystemsTopology` is already authoritative for occupancy,
so the mount for a slotted instrument is its slot ID:

```text
SensorFwdPort/Flux
MainReactor/CoreTemperature
```

Fixed (non-slot) components in `ShipSystemTopology` use their existing fixed node ID.

Consequences for the player:

- Swapping a radiation sensor for another model in the same slot keeps every cockpit binding,
  as long as the new model declares an output with the same ID and a compatible type.
- Three identical radiation sensors are told apart by *where* they are: "Radiation — fwd port",
  "Radiation — aft", not "2" and "3". Placement can matter physically (shielding, exposure),
  and redundancy lets the player spot a damaged or drifting unit by disagreement.

### 4.3 Small, slotless instruments — **Open**

Timo wants the option for the player to add any number of small instruments (e.g. temperature
probes) without dedicated slots. Two candidate schemes:

- **A. Instrument mount points.** Hulls (and possibly components) expose many small mount
  points with stable IDs, e.g. `Probe.ReactorBay.3`. The player picks a mount when installing.
  Keeps "address = where" uniformly and gives probes a physical meaning (what they measure
  depends on where they sit). Costs hull authoring work.
- **B. Ship-local serial numbers.** Each slotless instrument gets a persistent serial when
  installed, e.g. `probe:7`. Serials are never reused within a ship's lifetime. Simple, but
  the address says nothing about location, so the player must label probes to tell them apart.

Either way the player can set a display label on any instrument; labels are presentation data
and never part of the address.

### 4.4 Installation generation

Every installation gets an **installation generation**: a ship-local counter incremented on
each install, persisted with the ship. The array stores it with each registration.

Anything that refers to work in progress (a pending scan result, a retained reading) carries
the generation it came from. When the array sees a result whose generation does not match the
current registration at that mount, it discards it. This is what prevents an old unit's
result from appearing on its replacement, without changing the address.

### 4.5 Uninstall

Uninstalling removes the registration, clears its readings and observed min/max, and bumps
nothing else. Cockpit bindings to that address remain stored and show **Unavailable** (§9.1)
until something compatible is installed at the same mount.

---

## 5. Registration

### 5.1 Who registers

- **Sensors**: everything in `Inferior.Gameplay/Sensors` today, once installed on a ship.
- **Components**: any component that exposes observable values (temperature, charge, power,
  efficiency, damage). This replaces `ComponentSensor` publishing to the bus.

Registration happens in the installation code path, against the ship's array, not from a
constructor or a static.

### 5.2 What an entry declares

Per instrument (device):

| Field | Meaning |
|---|---|
| Mount | Address prefix (§4) |
| Installation generation | §4.4 |
| Model name | e.g. "Baluns Solar Sensor X2000" |
| Manufacturer | |
| Display label | Player-editable; defaults to model + mount label |
| Category | **Open** — optional, only if the browser needs it |

Per output:

| Field | Meaning |
|---|---|
| Output ID | Stable within the model |
| Display name | Can change freely |
| Value kind | §6 |
| Quantity / unit | Existing `PhysicalQuantity`; values are raw SI (invariant §4) |
| Display range | Gauge scale, optional |
| Severity bands | Optional; §9.3 |
| PollGroup | §8.1 |
| Read group | Outputs read together in one call; §8.2 |

Metadata is available from registration onward: before the first sample and while the device
is unpowered. Browsing metadata never triggers a read.

Two units of the same model have independent state and may use different model settings
(noise, range) while sharing an implementation. Models declare their own outputs; a solar
sensor can expose its own electronics temperature alongside its spectrum.

---

## 6. Values

### 6.1 `ValueVariant` — **Proposal, design pending**

A reading carries exactly one typed payload. Required kinds:

| Kind | Notes |
|---|---|
| `Double` | Default numeric kind. All physical values, raw SI. |
| `Bool` | A bar maps false/true to empty/full. |
| `String` | Non-numeric status, or a short message from the instrument. |
| `DoubleArray` | Typed array, e.g. spectral line wavelengths. |
| `Series` | X/Y series, e.g. spectrum (wavelength vs. intensity). |

`Int` is dropped until a concrete output needs it. Peak wavelength is a `Double` in metres;
nanometres are presentation.

Proposed shape: a `readonly struct` with a kind tag, a `double` field for `Double`/`Bool`, and
one reference field for `String`/`DoubleArray`/`Series`. Scalars therefore never box.
Reference payloads must be immutable (`string` is; arrays and series are wrapped or exposed
read-only and never written after publication).

### 6.2 Reading

| Field | Meaning |
|---|---|
| Value | `ValueVariant`; may be absent (`NoValue`) |
| Quality | §7.2 |
| Sample time | Simulation time when the value was *acquired*. Unchanged when the same result is read again. |
| Severity | Derived from bands, if the output has bands |
| Observed min/max | Over valid numeric samples since install; reset on replacement. A manual reset is **Open**. |
| Installation generation | §4.4 |

---

## 7. Device state and value quality

The two are separate, and neither blocks the other.

### 7.1 Device state — a hint

Device state tells the array (and the player) whether a read is *worth* doing. It never blocks
a read. The array may skip calling the device's measurement for a state where nothing new can
come out of it, but the output still gets a reading with an honest quality.

States (union of passive and active):

| State | Meaning |
|---|---|
| `Unpowered` | No usable power. |
| `Initializing` | Powered, warming up. Readings may be `Partial` or `NoValue`. |
| `Running` | Passive: measuring normally. |
| `Ready` | Active: idle, can accept a scan; may hold a completed result. |
| `Charging` | Active: charging capacitor for a scan. |
| `Scanning` | Active: acquiring; previews may be `Partial`. |
| `Faulted` | Fault latched until cleared. |

This replaces the current `DeviceOperationalStatus` (`Unavailable`, `PowerOff`, `PowerOn`,
`Initializing`, `Running`, `Faulted`). `Unavailable` moves to the binding level (§9.1).

### 7.2 Value quality

| Quality | Meaning |
|---|---|
| `NoValue` | Nothing has ever been acquired since install, or the value was cleared. |
| `Partial` | Current acquisition in progress; the value is a usable preview. |
| `Valid` | A complete, current measurement. |
| `Stale` | A retained value the device can no longer refresh (unpowered, faulted, or a previous scan shown while a new one runs). |
| `Bad` | **Open** — saturation or known-corrupt data, if gameplay needs it. |

**Open — when does a passive value become `Stale`?** Proposal: when the device leaves
`Running` (it can no longer refresh). An age-based rule ("older than N poll periods") is
possible too but adds a second rule; only add it if a case needs it.

### 7.3 Base class

Sensors and instrumented components derive from a common base (working name
`InstrumentDevice`) that owns:

- the state machine (§7.4, §7.5) and its transitions on power and fault events;
- the read contract used by the array (§8.2);
- the quality rules: when the device is not in a measuring state, the base class returns the
  retained value marked `Stale` (or `NoValue`) **without** calling the subclass's measurement.

A subclass implements only *measure* (and, for active devices, scan work). Quality behaviour
is therefore identical across all instruments.

**Open:** components already derive from `ShipComponent`. Either `ShipComponent` gains this
behaviour, or components hold an instrument object by composition (as `ComponentSensor` does
today). Composition is the smaller change.

### 7.4 Passive device

```mermaid
stateDiagram-v2
    [*] --> Unpowered
    Unpowered --> Initializing: Power available
    Initializing --> Running: Initialization complete
    Initializing --> Unpowered: Power lost
    Running --> Unpowered: Power lost
    Initializing --> Faulted: Fault
    Running --> Faulted: Fault
    Faulted --> Initializing: Fault cleared, powered
    Faulted --> Unpowered: Fault cleared, unpowered
```

- Devices with no initialization work go straight from `Unpowered` to `Running`.
- Devices that need no bus power start in `Running`.
- "Passive" describes how the device acquires its reading; its electronics may still need power.
- Faults latch until cleared (via a command, repair, or a later damage system).

### 7.5 Active scanner

```mermaid
stateDiagram-v2
    [*] --> Unpowered
    Unpowered --> Initializing: Power available
    Initializing --> Ready: Initialization complete
    Ready --> Charging: Scan requested
    Charging --> Scanning: Required charge reached
    Charging --> Ready: Cancel
    Scanning --> Ready: Scan complete (result retained)
    Scanning --> Ready: Cancel (scan discarded)

    Initializing --> Unpowered: Power lost
    Ready --> Unpowered: Power lost
    Charging --> Unpowered: Power lost
    Scanning --> Unpowered: Power lost

    Initializing --> Faulted: Fault
    Ready --> Faulted: Fault
    Charging --> Faulted: Fault
    Scanning --> Faulted: Fault

    Faulted --> Initializing: Fault cleared, powered
    Faulted --> Unpowered: Fault cleared, unpowered
```

- **Scan** and **Cancel** arrive as commands on `CommandBus`. A Scan request in any state other
  than `Ready` is rejected; the rejection is visible through device state, not a callback.
- The capacitor charges from the power actually delivered (existing `PowerCapacitor`, where
  possible). If charging power drops to zero while the electronics stay powered, the device
  stays in `Charging` until power returns or the player cancels.
- Charge progress is an ordinary output (e.g. `ChargeFraction`).
- Power loss or a fault during `Charging`/`Scanning` discards the scan in progress. Stored
  charge: **Open** (drains, or kept by the capacitor model).
- `Ready` covers both "never scanned" and "completed result available".

---

## 8. Polling

### 8.1 PollGroups

Initial set, in simulation time: **0.1, 0.5, 1, 2, 5, 10 s**.

- Every output of a registered device is read on its PollGroup's schedule, whether or not
  anything displays it. There is no demand registration.
- A group is due when `simTime >= nextDue`; then `nextDue += period` (no drift).
- At high time scales a group may be due several times in one simulation step; it is polled
  at most once per step.
- **Proposal:** groups are phase-staggered at startup so that not every group fires on the
  same step.

### 8.2 Read contract

- The array calls each due **read group** once per poll. A read group returns all its related
  outputs together (e.g. spectrum, peak wavelength and line list from one acquisition), so
  they are mutually consistent.
- Two gauges on the same output share one reading; the UI never causes extra reads.
- The read is a plain synchronous call on the simulation thread. It writes into storage
  provided by the array (no allocated return objects for scalar outputs).

### 8.3 Ordering within a simulation step

```text
physics / environment update
→ component and sensor Tick (state machines, scan progress)
→ array: poll due groups, collect completed scans
→ array: publish snapshot if anything changed
```

### 8.4 Completed scans

Within one step, the scanner and the array run on the same thread, so the result cannot
disappear between "completed" and "seen".

**Proposal:** the scanner keeps a monotonic `CompletedScanSequence` and retains the latest
completed result with the sequence number and installation generation. Every simulation step
(not per PollGroup), the array compares the sequence with the last one it collected; on a
change it collects the result once. This makes a final result visible on the next snapshot,
even if the panel is closed, independent of the preview PollGroup.

During `Scanning`, the scan outputs are read at their normal PollGroup cadence and carry
`Partial` quality. The scanner models the limiting factor (noise, integration time) so the
preview improves as acquisition progresses. A spectrum may be drawable before a reliable peak
or line list exists; those outputs stay `NoValue` or `Partial` until they are meaningful.

**Open — what is shown during the next acquisition?** Proposal: the previous completed result
stays visible marked `Stale` until the first `Partial` preview of the new scan replaces it.

---

## 9. Presentation semantics

### 9.1 Binding states

A cockpit binding (an address) resolves against the snapshot to one of:

| Situation | Shown as |
|---|---|
| No device at the mount | Unavailable (binding kept) |
| Device present, output not declared by this model | Unavailable (binding kept) |
| Output present | Value and/or quality indication |

A control resolves its output once per snapshot and reads value, quality, severity and device
state together.

### 9.2 Scale, severity and quality are different things

- **Display range** sets the gauge scale. A value outside it is a *display overflow*, not an
  error.
- **Severity** says whether the measured condition is normal, warning or critical. A `Valid`
  reading can be critical.
- **Quality** says how trustworthy the measurement is.

### 9.3 Severity bands

Bands are declared per output (normal / warning / critical, typically rendered green / yellow /
red). Severity is derived from the bands by the array, never by the UI. This replaces
`TelemetryBand` and `ComponentSensor.SafeRange`.

### 9.4 Alerts — **Proposal**

When an output's severity changes, the array publishes a `SystemMessages` event on the bus.
Alerts therefore work without any panel being open, and the bus keeps its event role.

### 9.5 Cockpit example

The player browses the outputs of a "Baluns Solar Sensor X2000" in slot `SensorDorsal` and
picks compatible controls:

| Output | Kind | Example control |
|---|---|---|
| `Spectrum` | Series (wavelength m, intensity) | Plot |
| `Lines` | DoubleArray (wavelengths, m) | Line markers or list |
| `PeakWavelength` | Double (m) | Needle or bar, shown in nm |
| `Temperature` | Double (K) | Bar, shown in °C |
| `ChargeFraction` | Double (0–1) | Bar |

---

## 10. Snapshot and allocation

Requirement: **no steady-state managed allocation** on the poll/publish path. Clumsy but
allocation-free beats elegant and allocating.

**Proposal:**

- The array pre-allocates its storage at registration: one slot per output in flat arrays of
  structs (value, quality, sample time, severity, min/max). Registration and uninstall may
  allocate; polling may not.
- Snapshots are a small ring (e.g. 3) of pre-allocated buffers with the same layout. Publishing
  copies changed entries into the next buffer and swaps a published generation number.
- Readers use a sequence check: read the generation, read the entries they need, re-read the
  generation; on mismatch, retry from the newest buffer. Scalar data never tears, and a slow
  reader never blocks the simulation.
- Reference payloads (`String`, `DoubleArray`, `Series`) are immutable objects. They are
  allocated only when the value actually changes (e.g. once per completed scan, or when a
  status string changes), never per poll.
- If the ring proves too tight (a reader holding a buffer while the simulation laps it at high
  time scale), the retry handles correctness; the fallback is a larger ring.
- Metadata (names, ranges, bands) is a separate immutable object rebuilt only on
  install/uninstall/rename, referenced by the snapshot.

The final mechanism must be validated with `GC.GetAllocatedBytesForCurrentThread()` tests in the
style of `BusAllocationTests`, not assumed.

---

## 11. Consumers and exceptions

- **Ordinary cockpit instruments** read only the array snapshot, through Inferior-specific
  binding code in `Inferior.Game`. The generic controls in `Inferior.UI` stay value-driven and
  know nothing about the array.
- **Explicit exceptions** that may stay on the bus because they are genuinely real-time:
  radar contacts, docking/landing aid. Each must be listed in the invariants (Appendix A).
- **Simulation-side consumers**: see §3.

---

## 12. Persistence

Persisted per ship (as part of ship configuration, not live objects — invariant §8):

- installed instruments with mount, model, installation generation and player label;
- the ship-local installation generation counter;
- slotless serial counter, if scheme B (§4.3) is chosen;
- cockpit bindings (addresses only).

Not persisted: readings, quality, min/max, snapshots. After load, devices restart through their
state machines and outputs begin at `NoValue`.

**Open:** whether device state (e.g. a latched fault) survives save/load. Probably yes for
faults once a damage system exists.

---

## 13. Relationship to existing code

| Existing | Fate |
|---|---|
| `PassiveSensor` (publishes to `ScalarTelemetry` every tick) | Becomes the measurement/noise part of a passive `InstrumentDevice`; publishing removed. |
| `SolarSpectrumSensor` (countdown, publishes on completion) | First active scanner on the new state machine; subscribes to Scan/Cancel commands. |
| `ComponentSensor` (`Func<double>` + ranges + bus) | Replaced by component output registration; `SafeRange` → severity bands. |
| `TelemetryInfo`, `TelemetryBand`, `PublicationInfo` | Evolve into array output metadata; removed from the bus once unused. |
| `DeviceInfo`, `DeviceState`, `DeviceOperationalStatus` | Replaced by array device entries and the §7.1 states. |
| `DataBus` telemetry channels | Kept only for listed real-time exceptions; removed when empty. |
| `AnalogueNeedle`, `InstrumentMeter`, `SpectrumGraph` (subscribe to the bus themselves, against invariant §13) | Separate UI task: make them value-driven and bind via `Inferior.Game`. |

**Design/code mismatch to resolve:** sensors are currently fields of `SpaceSimulation`
(`_gravity`, `_atmPressure`, `_solarSpectrum`, …) and are not installed on the ship. The array
is per ship and registration happens at installation, so sensors must become installed
equipment (slotted or slotless, §4) before or during migration.

---

## 14. Migration plan

1. Apply the invariant changes (Appendix A) and derive `Docs-ai/sensor-array-ai.md`.
2. Decide `ValueVariant` (§6.1) and the base class shape (§7.3).
3. **First slice:**
   - `SensorArray` in `Inferior.Gameplay` with registration, addressing, PollGroups, live store
     and snapshot publication; allocation tests.
   - Migrate one passive sensor (`GravitySensor`) and the active `SolarSpectrumSensor`, which
     exercise both read paths.
   - One Inferior-specific cockpit binding for each.
   - Tests covering producer, array contract, snapshot, and a consumer binding (as invariant
     §13 already requires for instrument paths).
4. Migrate remaining sensors, then component instrumentation.
5. UI control cleanup (separate task).
6. Remove unused telemetry channels and types.

Possible later extensions, not designed: trend history per output, voted/derived outputs
(e.g. median of three redundant sensors), user-configurable PollGroup per instrument.

---

## 15. Open decisions

1. Slotless instruments: mount points (A) or serials (B) — §4.3.
2. `ValueVariant` final shape; whether `Bad` quality exists — §6.1, §7.2.
3. When a passive value becomes `Stale` — §7.2.
4. Base class vs. composition for components — §7.3.
5. Capacitor charge on power loss/fault — §7.5.
6. What is shown during a new acquisition — §8.4.
7. Severity-band boundaries and representation; manual min/max reset — §6.2, §9.3.
8. Optional instrument category for the browser — §5.2.
9. Fault persistence across save/load — §12.
10. Exact real-time exception list (radar, docking aid, anything else?) — §11.

---

## Appendix A — Draft invariant changes

To be applied to `Docs-ai/!invariants.md` once this design is accepted.

### §12 — add

> Instrument values are **state with quality**, held by the ship's Sensor Array (latest reading
> per output). Bus channels carry events and genuinely real-time data. Time-series history of
> instrument values is not currently provided.

### §13 — replace the data path

```text
simulation-owned state / SensorData provider
    -> sensor or component (instrument device: state machine, noise, power, timing)
    -> ship Sensor Array (periodic poll, quality, severity, coherent snapshot)
    -> Inferior-specific binding
    -> value-driven UI control
```

Replace "publish their observable result to the appropriate message bus" with:

> Sensors and components register their observable outputs with the ship's Sensor Array at
> installation. The array reads them at fixed simulation-time intervals (PollGroups) and
> publishes an immutable, coherent snapshot. Device state is advisory and never blocks a read;
> every reading carries its own quality.

Replace the HUD/snapshot rule with:

> Cockpit instruments read instrument values only from the Sensor Array snapshot. They must not
> read live sensors, components, simulation objects, or the presentation snapshot for
> instrument values. Approved real-time exceptions on the DataBus: radar contacts, docking aid
> (list maintained here).

Keep unchanged: command rules, generic UI boundary, subscription lifetimes, the exception
procedure, and the test requirement (now: producer, array contract, snapshot, consumer binding).
