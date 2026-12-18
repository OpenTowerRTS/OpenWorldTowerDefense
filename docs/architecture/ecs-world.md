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

**Phases**, in order: Presentation, Command processing, Event processing, Simulation.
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
- `GameBootstrap` is the composition root: it creates the systems and puts each into a phase.
  Each system also registers itself in the World's type-to-system table in `Initialize`.
- Selection state lives in the World as two lists (`selectedEntities`, `highlightEntities`), a quick
  stand-in until the player controller exists.
- There are five phases, not four:

| Phase           | Clock         | Systems                                        |
| --------------- | ------------- | ---------------------------------------------- |
| Presentation    | `Update`      | GridSnap, Highlight, HealthUI, Camera          |
| Command         | `Update`      | Select, Building, MovementCommandProcessing    |
| DataProcessing  | `Update`      | GridMap                                        |
| EventProcessing | `FixedUpdate` | MovementResolution, PathFinding, PathFollowing |
| Simulation      | `FixedUpdate` | PhysicSync                                     |

`World.Update` runs Presentation, Command, DataProcessing. `World.FixedUpdate` runs EventProcessing,
Simulation, then swaps the command buffer. Both skip their work when they have already seen the
current event-buffer version (details: `commands-events-outcomes.md`).

## Gaps

- **Movement and pathfinding run on `FixedUpdate`,** against ADR-003.
  ([#47](https://github.com/OpenTowerRTS/OpenWorldTowerDefense/issues/47))
- **Five phases instead of four:** DataProcessing is to be folded into Command processing (ADR-003).
  ([#47](https://github.com/OpenTowerRTS/OpenWorldTowerDefense/issues/47))
- **Systems reach services through static `GameBootstrap` fields** (Building, Highlight,
  MovementCommandProcessing, PhysicSync), against ADR-005.
  ([#49](https://github.com/OpenTowerRTS/OpenWorldTowerDefense/issues/49))
- **Systems are registered twice:** in the World's system table and in a phase list.
  ([#50](https://github.com/OpenTowerRTS/OpenWorldTowerDefense/issues/50))
- **Selection lives in the World.** ([#51](https://github.com/OpenTowerRTS/OpenWorldTowerDefense/issues/51))
- **Movement's allowed component combinations are not written down** (ADR-004).
  ([#44](https://github.com/OpenTowerRTS/OpenWorldTowerDefense/issues/44))
- The `com.unity.entities` package is installed but unused (ADR-007, custom ECS instead of Unity Entities).
  ([#63](https://github.com/OpenTowerRTS/OpenWorldTowerDefense/issues/63))
