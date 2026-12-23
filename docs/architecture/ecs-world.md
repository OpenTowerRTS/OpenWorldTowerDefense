---
id: ARCH-ecs-world
type: architecture
status: draft
summary: The custom World: what it owns and does not own, component storage, systems and execution phases.
code: [Assets/Scripts/WorldState/World.cs, Assets/Scripts/WorldState/WorldPhase.cs, Assets/Scripts/WorldState/GameBootstrap.cs, Assets/Scripts/Interface/System/IGameSystem.cs]
related: [ARCH-overview, ARCH-commands-events]
---

# ECS World

## Intended

The game uses a custom ECS, not Unity Entities (ADR-007: control, and a data model kept separate from
the simulation). It is not required to be pure ECS: Unity objects and
engine services are used where they fit, as long as ownership stays clear.

**The World owns:** entity identity and lifecycle, component storage, the command buffer, the event
buffer, and the execution context (it knows which systems run, and when).

**The World does not own:** system implementations or how they are composed, external services, or a
general service locator / dependency-injection container. Systems are composed outside the World, in a
composition root, and may depend on the World and on external services directly. A system may live in
another package or be a `MonoBehaviour`.

**Phases**, in order: Command processing, Event processing, Presentation, Simulation.
Only physics and `Rigidbody` sync run on `FixedUpdate`; everything else runs on `Update`
(ADR-003, only physics runs on FixedUpdate).

**Component storage:** one sparse-set pool per component type (`Type -> ComponentPool -> sparse set`).

**State is components** (ADR-004): a status or an in-flight command is a component added and removed
by one owning system. An entity skipped because another was removed during iteration is handled next tick.

**Services are passed in** (ADR-005): the composition root hands each system what it needs.

**Selection belongs to player control,** not to the World.

## Today

- `World` stores one `ComponentPool<T>` per type in `ComponentRegistry`: dense arrays plus an
  entity-to-index dictionary, with swap-remove. This matches the intended sparse-set direction.
- `World` also tracks which pools each entity is in, so unregistering an entity removes all its components.
- `GameBootstrap` is the composition root: it creates the systems, passes each the services it needs,
  and puts each into a phase. No system reads `GameBootstrap`; `Assets/Tests/Architecture` fails if one does.
  A system is registered in one place: the phase it runs in (`World.AddSystem(phase, system)`, or the
  phase's own `AddSystem`). The World has no separate type-to-system table.
- Selection lives in `PlayerSelection` (player control), created by `GameBootstrap` and passed to
  `SelectSystem`; the input handler reads it to give move orders. `HighlightSystem` keeps its own list of
  what it has highlighted. The World holds no selection state.
- Four phases, as intended. Loop rules: `specs/world-loop/spec.md`.

| Phase           | Clock         | Systems                                              |
| --------------- | ------------- | ---------------------------------------------------- |
| Command         | `Update`      | Select, Building, MovementCommandProcessing, GridMap |
| EventProcessing | `Update`      | MovementResolution, PathFinding, PathFollowing       |
| Presentation    | `Update`      | GridSnap, Highlight, HealthUI, Camera                |
| Simulation      | `FixedUpdate` | PhysicSync                                           |

MovementCommandProcessing calls PathFinding and MovementResolution directly, through `IPathRequests`
and `IWalker`, so a new order takes effect in the same frame (ADR-004). PathFinding reports a found
path as an event that MovementResolution reads the next frame; MovementResolution must run before
PathFinding so a path found for a replaced order is dropped.

`World.Update` swaps the command and event buffers, then runs Command, EventProcessing and
Presentation. `World.FixedUpdate` runs only Simulation and never touches the buffers.

## Gaps

- The `com.unity.entities` package is installed but unused (ADR-007, custom ECS instead of Unity Entities).
  ([#63](https://github.com/OpenTowerRTS/OpenWorldTowerDefense/issues/63))
