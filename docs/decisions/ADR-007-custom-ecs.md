---
id: ADR-007
type: decision
status: accepted
summary: Use our own ECS World instead of Unity Entities, for control and to keep the data model separate from simulation; remove the unused Entities package.
related: [ARCH-ecs-world]
---

# ADR-007: Custom ECS instead of Unity Entities

Date: 2026-12-17

## Context

Gameplay runs on a custom `World` (`Assets/Scripts/WorldState/World.cs`). The `com.unity.entities`
package is installed but unused.

## Options

1. **Unity Entities:** fast at scale and supported by Unity, but it decides how data is stored,
   scheduled and baked, and it is heavy for a 2D prototype.
2. **Custom World:** we control storage, phases and buffers, and the data model stays separate from the
   systems that simulate it. We maintain it ourselves.

## Decision

Option 2. The reasons are control, and a clean split between the data model (components in the World)
and the simulation (systems). Remove the Entities package.

## Consequences

- Agents must not write `Unity.Entities` code.
- Removing the package goes through the Unity Package Manager, not a hand edit.
