---
id: ARCH-overview
type: architecture
status: draft
summary: Map of the architecture: the layers, how a player action flows through them, and which page covers each part.
related: [ARCH-ecs-world, ARCH-commands-events, ARCH-navigation, ARCH-ai-intent-workflow, ARCH-unity-integration]
---

# Architecture overview

## Layers

| Layer | What lives there | Page |
|---|---|---|
| Unity input and UI | `PlayerInputHandler`, build menu; turn clicks and keys into commands | `unity-integration.md` |
| World | Entities, components, command and event buffers, systems run in phases | `ecs-world.md` |
| Commands, events, outcomes | How work is requested, and how its result is reported | `commands-events-outcomes.md` |
| AI, intent, workflow | Planned: who decides what a unit does, and how that becomes commands | `ai-intent-workflow.md` |
| External services | Navigation (NavMeshPlus), physics; used by systems, not owned by the World | `navigation.md` |
| Unity presentation | `EntityView`, `Rigidbody2D`, sprites, health bars | `unity-integration.md` |

## A player action, end to end (today)

Move order, as an example:

1. `PlayerInputHandler` sees a left-click on ground and adds a `MoveCommand` to the World's command buffer.
2. `MovementCommandProcessingSystem` (Command phase, `Update`) stops the unit and asks `PathFindingSystem`
   for a path, which queries the navigation service.
3. `PathFindingSystem` (`Update`) picks up the finished path and reports it as a `PathFoundEvent`;
   on the next frame `MovementResolutionSystem` gives the unit its movement target and path.
4. `PathFollowingSystem` and `MovementResolutionSystem` (`Update`) set the unit's velocity and stop it on arrival.
5. `PhysicSyncSystem` (`FixedUpdate`) copies the velocity to the unit's `Rigidbody2D`, slowing a step that would pass the next point of its path, and Unity physics moves it.

## How to read the architecture pages

Each page has three parts:

- **Intended:** the agreed direction.
- **Today:** what the code does now.
- **Gaps:** where the two differ, or where the code looks fragile. Gaps are candidates for decisions,
  specs or fixes; none is a decision by itself.
