---
id: ADR-004
type: decision
status: accepted
summary: Adding and removing components is how entity and in-flight command state is represented; each state component has one owning system, and a removal during iteration may delay another entity by one tick.
related: [ARCH-ecs-world, ARCH-navigation]
---

# ADR-004: Components represent state

Date: 2026-12-17

## Context

Movement is tracked by adding and removing a movement target, a path request and a path. The handoff
preferred "a clear state model" over this. Separately, removing a component while a system iterates
that component's pool can delay one entity to the next tick (swap-remove in a lazily enumerated
dense array). Raised in `docs/architecture/ecs-world.md`.

## Options

1. **Components as state:** a status is a component (for example `PoisonComponent`) handled by its own
   system. Adding a new status touches no central code.
2. **One state component with an enum** (for example `MovementState`): one field, but every system that
   changes state writes it, so the result depends on system order.

## Decision

Option 1, with two rules:

- **One owner per state component.** One system adds and removes each state component. Other systems
  may read it or ask the owner for a change. A state component used by several features (for example a
  path request) belongs to the system that provides that capability, not to any one feature.
- **How to ask an owner.** Use a command or event for a hand-off between systems: it is processed once,
  at most a frame later, and needs no hidden state (path finding reports a found path as an event, and
  walking starts the walk on its own turn). Call the owner's interface directly only when the change
  must happen in the same frame, and say why where the interface is declared (a new order stops the
  unit at once). Use a callback only for an instant reply to a waiting caller outside the ECS, such as
  an activity outcome (ADR-009).
- **Write down combinations.** When several components together track one process (movement target,
  path request, path), its spec lists the allowed combinations, and tests check them. The unit-drift bug
  ([#44](https://github.com/OpenTowerRTS/OpenWorldTowerDefense/issues/44)) is an invalid combination
  (a path with no movement target) that nothing caught.

Structural changes during iteration stay as they are: an entity skipped because of a removal is
handled on the next tick, and that delay is accepted.

## Consequences

- Systems and tests must tolerate a one-tick delay for an entity after another entity's removal.
  Tests should not assume every entity finishes in the same tick.
- Specs that use several state components for one process need a combinations section.
- The coding conventions say this instead of "do not add and remove components as a state model".
