---
id: ADR-008
type: decision
status: accepted
summary: The World holds gameplay data only; Unity owns position, and components never hold sprites or UI references (asset IDs at most).
related: [ARCH-unity-integration, ARCH-ecs-world]
---

# ADR-008: The World holds gameplay data only

Date: 2026-12-17

## Context

Movement and presentation both touch Unity objects. Two copies of the same state (for example an ECS
transform mirroring the Unity transform) drift apart, and presentation references in components tie
the simulation to Unity assets.

## Decision

- **Unity owns position.** There is no `TransformComponent`. ECS systems compute velocity and targets;
  Unity physics moves the object; systems read the position back from the Unity object.
- **No presentation references in components.** A component may hold an asset ID; the UI or view layer
  looks up the sprite, portrait or prefab from it.
- Keep World data as pure gameplay data as far as practical.

## Consequences

- Systems that need position read it through the entity's Unity object.
- UI such as the selection information panel resolves its own assets from IDs.
