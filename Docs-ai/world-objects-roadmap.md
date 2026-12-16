# World objects — post-W1 roadmap

> AI-facing planning reference for the object/physics foundation after W1g-C.
> This document records agreed sequencing and architectural boundaries; it does not mark the
> planned stages as implemented. Use `!current-state.md` for current implementation status and
> `world-object-gravity-audit.md` for the implemented rail-coherent gravity contract.

---

## Goal and motivating acceptance story

The roadmap exists to make this end-to-end story possible without container-specific hacks:

> A container detaches from a ship, is hit and tumbles, collides with another ship and with a
> station mouth wall, bay wall, shelf, and building, is lit correctly by stellar and interior
> light, is captured by a drone or tractor, moved to a designated cargo area, and attached there
> or onto another container.

Containers are the first concrete user, not the architecture. The same foundations must support
other persistent physical objects without giving each object kind a separate simulation,
rendering, collision, lighting, or attachment path.

## Foundation already achieved

W1 established the following baseline:

- persistent, simulation-owned `WorldObject` identity and kinematic state;
- one coherent immutable presentation-snapshot boundary for ship and world-object state;
- free `WorldObject` translation and rotation;
- rail-coherent gravity with `DynamicsParent` kept distinct from control/reference selection;
- in-game verification of free objects moving under that gravity contract;
- stations remaining on deterministic Keplerian rails;
- an ownership model in which free objects may later persist independently of any local physics
  scene.

This baseline must remain intact as collision, attachment, and local rigid-body simulation are
added.

## Architectural model

### Persistent identity versus runtime representations

`WorldObject` is the persistent simulation entity. It owns identity and durable physical state.
Renderer resources, physics-body handles, broad-phase entries, and other local runtime artifacts
are replaceable representations keyed by that identity; they must never become the object's
identity or persistence boundary.

A future Jolt body is therefore a temporary representation of a `WorldObject` while that object
is admitted to an active local physics scene. Creating, rebuilding, sleeping, or discarding the
body must not create, replace, or destroy the logical object.

### Three separate relationships

Keep these concepts orthogonal:

| Concept | Examples | Determines |
|---|---|---|
| `DynamicsParent` | star, planet, moon | Patched-conic acceleration for a free object |
| `AttachmentParent` | ship anchor, station shelf, cargo-area anchor, another object | Pose and release kinematics while attached |
| Control/zero-speed reference | body, station, local circular orbit, target | The velocity the flight-control system tries to match |

A station can be an attachment or control reference without becoming a gravitational
`DynamicsParent`. Changing a zero-speed mode must not change a physical trajectory. Attachment
is a world relationship, not a physics-engine relationship.

Possible later control-reference modes include:

- body translational velocity;
- station point/orbital velocity;
- circular-orbit velocity at the ship's current altitude, with prograde/retrograde direction
  inferred from its current relative motion;
- target velocity.

These are control concepts only. They do not select gravity, alter rails, or define object
ownership.

## Planned sequence

### W1b — Attachments and Anchors

Introduce attachment as a first-class world relationship before adding a physics backend.

- Give every usable attachment anchor a stable identity.
- Store an attached object's local position and local orientation relative to its anchor.
- Do not independently integrate an attached object; derive its world pose from the parent and
  anchor transform.
- On detach, preserve the exact world pose and inherit the parent's point velocity:

  ```text
  v_detached = v_parent + omega_parent x r + v_release
  ```

  Here `r` is the world-space offset from the parent's origin to the release point, and
  `v_release` is any explicit release or impulse velocity.
- Inherit parent angular velocity, with any explicit release angular velocity applied by a clear
  contract.
- Support anchors on ships and stations, including shelves and designated container/cargo areas;
  keep the model capable of later anchoring to another container.
- Prove the boundary with an off-centre object on a rotating parent: it must follow while
  attached, then depart tangentially with continuous pose and correct point velocity.

Out of scope for W1b: Jolt, collision response, magnetic-force simulation, tractor servos, and
container-specific placement magic.

### W2 — Jolt Integration

Integrate Jolt as the rigid-body backend behind Inferior-owned abstractions.

- Start with one free container and simple collision shapes.
- Keep `WorldObject` as the authoritative identity and durable state.
- Admit objects only to a spatially limited active physics scene and synchronize through one
  explicit authority boundary.
- Treat physics handles and bodies as disposable runtime details.
- Keep celestial bodies and station orbital motion on the existing astronomical rail model; do
  not ask Jolt to simulate celestial or orbital bodies.

### W3 — Station Collision Proxies

Give active objects meaningful station geometry to collide with.

- Generate semantic collision proxies for bay floors, walls, mouths, shelves, and buildings.
- Prefer boxes, convex shapes, and compounds derived from semantic structure where they describe
  the playable surface adequately.
- Do not default to the full render mesh.
- Omit incidental greeble from collision unless a concrete gameplay need makes it significant.

The proxies must follow the same authoritative station-local transforms as presentation and
attachment anchors.

### W4 — Primitive Test Weapon / Impulse

Add the smallest interaction needed to exercise rigid-body behavior.

- Provide a minimal straight-ahead test weapon, ray tool, or impulse tool.
- Allow off-centre impulses so a container can acquire both linear velocity and spin.
- Use it to test impacts, tumbling, collision response, and authority transitions.

This is test infrastructure, not a full weapons-system design.

### W5 — Ship Rigid-Body Experiment

Evaluate Jolt ownership of ordinary Newtonian ship integration.

- Inferior flight controls continue to supply forces and torques.
- System slipstream remains Inferior's separate, limited-physics regime.
- Exactly one system owns the ship pose at any moment; mode transitions must transfer authority
  explicitly without parallel integration.
- Measure stability, control feel, determinism needs, collision behavior, and simulation-thread
  integration before committing to full rigid-body ownership.
- Retain a hybrid approach as the fallback if Jolt ownership of ordinary-space ship motion proves
  problematic.

This stage is an experiment, not a commitment to move every ship regime into Jolt.

### W6 — Dynamic Stellar Lighting and Shadows

Bring active dynamic objects into the existing stellar-lighting model.

- Containers, ships, and other applicable dynamic objects receive stellar light.
- They participate as stellar-shadow casters and receivers where appropriate.
- Reuse the existing stellar-shadow architecture and its authoritative transforms rather than
  creating an object-specific shadow system.
- Use the already accepted internal bay structures, which cast and receive stellar shadows, as
  the visual baseline.

### W7 — Dynamic Interior Lighting

Light moving objects correctly inside H1c interiors.

- Derive a runtime probe, irradiance, or equivalent sampling solution from the existing baked and
  static interior-light definitions.
- Preserve the accepted H1c lighting character while allowing an object to move through the bay.
- Do not initially require every interior light to become a fully dynamic point light.
- Dynamic-object shadow casting from internal lights is not an initial requirement.

The result should make a container's illumination change coherently as it moves from stellar
light through the entrance and into interior light.

### W8 — Tractor, Capture, and Reattachment

Complete the free-to-attached gameplay loop.

- A tractor or drone can acquire a free rigid body and move or servo it toward a selected anchor.
- The object stays a persistent `WorldObject` throughout capture.
- Transition back to `Attached` only when position, orientation, relative velocity, and any other
  defined tolerances are satisfied.
- Make magnetic container placement and stacking semantics concrete here, using the attachment
  model established in W1b.

Do not hide failed alignment or capture behind an identity swap or teleport to a different
container representation.

## Later and deferred work

- Persistence, dormancy, discovery, and beacons for objects left anywhere in a system.
- Cheaper long-term propagation for distant or unattended free objects; neither 60 Hz rigid-body
  simulation nor 60 Hz gravity integration should continue forever when no active gameplay needs
  it.
- Container-on-container compound assemblies if gameplay and performance require them.
- Full weapon, debris, salvage, and mining ecosystems.
- Broader plant/building visual expansion, postponed until the object/physics foundation is
  solid.

## Principles and non-goals

- Do not turn `WorldObject` into a giant inheritance hierarchy or a home-grown ECS.
- Physics and render identities must not become object identity.
- Local physics scenes are transient and spatially limited: roughly a few kilometres to about
  10 km around active gameplay, with larger bounds only where a demonstrated case requires them.
- Astronomical rails remain separate from local rigid-body physics.
- Preserve simulation-thread ownership and immutable, coherent presentation snapshots.
- Preserve batching and performance. Many logical objects must not imply one draw call per
  object; use instancing, grouping, or another measured strategy when scale requires it.
- Prefer capability-based participation over container-, category-, or identity-specific paths.
- Do not let attachment, gravity parentage, control reference, physics activation, rendering
  residency, or persistence collapse into one state enum.
- Visual megastation feature growth is secondary until this foundation is solid.

## Roadmap completion criterion

The sequence succeeds when the motivating story works through general world-object,
attachment, physics, collision, lighting, and capture contracts, and a second object kind can use
those contracts without copying a container-only pipeline.
