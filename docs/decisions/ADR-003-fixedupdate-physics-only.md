---
id: ADR-003
type: decision
status: accepted
summary: Only physics runs on FixedUpdate; commands, events, pathfinding and movement logic run on Update.
related: [ARCH-ecs-world, ARCH-commands-events, ADR-004]
---

# ADR-003: Only physics runs on FixedUpdate

Date: 2026-12-17

## Context

Movement resolution, pathfinding and path following run on `FixedUpdate` in a phase named
EventProcessing, while commands are written and read on `Update`. The command and event buffers are
therefore swapped across two clocks and gated by version counters. Unity runs zero, one or several
`FixedUpdate`s per frame, which makes "every command is handled exactly once" hard to show.
Raised in `docs/architecture/ecs-world.md`. Work: [#47](https://github.com/OpenTowerRTS/OpenWorldTowerDefense/issues/47).

## Options

1. Keep gameplay logic on `FixedUpdate`: fixed timestep for movement, but buffers stay split across clocks.
2. Gameplay logic on `Update`, physics on `FixedUpdate`: one clock for commands and events; movement
   math uses the frame's delta time.

## Decision

Option 2. `FixedUpdate` is only for physics and `Rigidbody2D` sync. Command processing, event
processing, pathfinding and path following run on `Update`.

There are four phases: Command processing, Event processing, Presentation (all on `Update`, in that
order) and Simulation (physics, on `FixedUpdate`). Presentation runs last because Unity renders after
`Update`: run first, it would show the state from before the frame's commands and movement. The
DataProcessing phase, which only holds the grid map system, is folded into Command processing.

A command or event that arrives in one frame is processed in the next, exactly once. Work that must
happen in the same frame uses a component change (seen by later phases at once) or a direct call to
the owning system (ADR-004), not the buffers.

## Consequences

- The physics sync step is the only system left on `FixedUpdate`; it applies the latest velocity,
  limited so that a unit does not pass the point that movement logic set with it.
- Command and event buffers can swap on `Update` alone. Their once-only guarantee is re-specified for
  the new timing; the planned TLA+ model of the cross-clock race may shrink or no longer be needed.
- The phase list in the ECS world architecture page is updated when the work lands.
