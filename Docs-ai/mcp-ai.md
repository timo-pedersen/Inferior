# Inferior MCP developer interface (first version)

## Running and connecting

The endpoint is off by default. From the repository root:

```powershell
dotnet run --project Inferior.Game -- --mcp
```

Alternatively add `--mcp` to the game's launch arguments in an IDE. Once the game
has initialized, register the endpoint in Claude Code (run this in the repository):

```powershell
claude mcp add --transport http inferior http://127.0.0.1:8765/mcp
```

Restart the client if needed and check `/mcp`. A minimal probe:

> Use Inferior's get_ship_state and get_screenshot tools to inspect the live game.
> Do not change anything yet.

Then try a small maneuver in normal ship flight, with manual controls released:

> Read ship state and station proximity. Request a 500 ms, 0.1 forward thrust pulse,
> then read ship state and take another screenshot. Report what actually changed.

The game must remain running. Release remote control via `release_flight_controls`,
move the manual flight controls, or leave normal ship control. Releasing thrust is
not a brake; the ship retains its physical velocity and momentum.

## Tools

| Tool | Purpose |
| --- | --- |
| `get_ship_state` | One coherent simulation presentation generation: pose, velocity, flight mode, reference frame and nearest station proximity. |
| `get_world_objects` | Up to 32 closest free objects, from the same immutable generation as the ship. |
| `get_station_proximity` | Nearest station position, distance, ship position and LKM zone at one completed simulation tick. Separate tool calls can still observe different ticks; use the nested `nearestStation` in `get_ship_state` when these values must agree. |
| `get_screenshot` | PNG of the next rendered frame, returned as MCP image content. No clipboard or filesystem writes. |
| `set_flight_controls` | Continuous normalized forward/lateral/vertical/pitch/yaw/roll axes, duration 50-2000 ms. Unspecified axes default to zero. Waits for the lease to end and a subsequent simulation publication; reports applied tick count and before/after state. |
| `set_x_stop` | Explicit `enabled: true/false` for the existing reference-relative X-Stop brake/hold. Idempotent. Confirms the input operation, not that braking is complete; inspect `afterCompletion.xStopActive` and `relativeSpeedMs`. |
| `set_flight_assist` | Explicit `enabled: true/false`. Existing translational flight assist; rotational rate control remains assisted. Check `afterCompletion.flightAssistOn`. |
| `set_gear` | Absolute zero-based `gear` index; clamped by simulation to hardware and LKM limits. Check `afterCompletion.newtonianGear`, `maxNewtonianGear`, `gearCeilingMs`. |
| `show_message` | Latest developer-overlay message, one line of up to 320 printable characters. Persists until replaced. Acceptance is not a read receipt. |
| `get_messages` | Poll human messages with optional `afterId` (default 0); retained non-destructively, up to 32 entries. Returns `latestId` and `missedMessages`. |
| `release_flight_controls` | Clear the pending remote pilot lease. |

These are **developer diagnostics**, not an in-world pilot's instrument API. They expose
ground truth intentionally. A future player API must instead consume the appropriate
DataBus sensor/module publications and obey instrument limitations. Do not treat raw
diagnostic fields as sensor outputs or introduce live domain reads in the MCP layer.

## Ownership and limits

- `Inferior.Game/Mcp/InferiorMcpServer.cs`: opt-in ASP.NET Core Kestrel endpoint on
  IPv4 loopback port 8765. Stateless JSON responses for MCP's 2025 Streamable HTTP
  handshake revisions (`2025-03-26`, `2025-06-18`, `2025-11-25`). Supports initialize,
  ping, tools/list, tools/call, and notification acknowledgments. No SSE, sessions,
  resources, prompts or newer discovery-era protocol yet. Modern `server/discover`
  probes receive JSON-RPC Method not found so dual-era clients can fall back to
  the legacy handshake. This small transport is a
  pragmatic first version using the installed shared .NET framework; prefer the
  official MCP SDK when it can be restored and tested rather than growing a custom
  general-purpose MCP stack.
- `McpGameBridge`: projects only value fields from completed presentation
  records; `DVec3` is serialized explicitly as XYZ doubles. Screenshot requests are
  single-slot and time out after five seconds. Capture and encode execute at the end
  of `InferiorGame.Draw` on the graphics owner; rendering is never performed from the
  HTTP worker. Screenshots are actual frames, not guaranteed to match a separate
  diagnostic call's tick.
  Station proximity intentionally uses the post-physics sample bundled into the
  ship snapshot, not the pre-physics environment diagnostic. The latter remains
  available for investigating simulation timing; mixing it with the post-physics
  LKM classification could yield an apparent distance/zone contradiction.
- `McpPilotInput`: one bounded slot. MCP allows only one in-flight maneuver call;
  another call is rejected rather than silently replacing it. The main thread selects the
  pulse in `SystemSpaceState`'s normal Newtonian flight-control branch only when the
  human's continuous input and discrete flight toggles are neutral. Manual input,
  maps, UI mode, debug camera and other flight modes invalidate the slot. The chosen
  input flows through the normal `Simulation.SetInput` path. Its monotonic real-time
  expiry and cancellation token are checked by the sim independently of render progress;
  the simulation also checks its own flight mode. The simulation includes a retained
  request-ID receipt in the immutable ship snapshot, tracking ticks delivered to normal
  Newtonian physics. The tool waits asynchronously for a completed tick after expiry
  or cancellation and for the receipt to be inactive. It reports `completed`,
  `interrupted`, or `not_applied`; timeout/caller cancellation clears the lease.
  This is confirmation of input delivery, not proof of movement. Before/after states
  bracket the request, rather than claiming exact first/last applied-tick poses. The
  optional station-relative position delta is available only for the same station and
  system. X-Stop uses the normal simulation state transition and braking logic,
  not direct velocity assignment by MCP. Manual thrust still overrides X-Stop.
  Absolute assist/gear settings are also carried by the lease; the simulation
  owns application, LKM clamping and the normal harmony transition. No toggle
  edges are synthesized or repeated by the MCP worker.
- `McpMessages` and `McpOverlay`: bounded, session-local developer communication,
  separate from ship messages/telemetry. The game thread renders the latest
  agent/human messages and input receipt status, using the existing HUD render
  pass. In normal flight, Ctrl+Enter opens the composer, Enter sends, Esc cancels.
  Composing takes over the keyboard/mouse, cancels the lease and submits neutral
  input; it deliberately does not brake or pause the simulation. The MCP client
  must poll `get_messages` with its processed cursor; no server push or autonomous
  model wake-up exists. The overlay appears only with `--mcp` in system space.
- No separate ship, world state, physics or controller exists in MCP. No discrete
  module commands are exposed yet; future commands must use `CommandBus`.
- Explicit local opt-in only. Origin-bearing requests and non-loopback Host headers
  are rejected; no LAN listener, no CORS, no arbitrary command execution or files.
  There is no client authentication: other trusted local processes can call tools
  while the endpoint is enabled. Close the game or run without `--mcp` when not using it.
- Because the game references the ASP.NET Core shared framework, machines running
  this build need the .NET 10 ASP.NET Core runtime as well as the normal .NET runtime.

Tests: `Inferior.Game.Test/McpTests.cs` covers protocol shape, HTTP checks, argument
validation, manual takeover, simulation-side deadline/cancellation semantics, pulse
completion receipts, idempotent X-Stop/assist/gear, message delivery and composer input.
`StationRelocationTests` covers remote gear clamping in the innermost LKM zone. Live graphics
readback and successful client connection require an actual in-engine smoke test.
