---
id: ARCH-commands-events
type: architecture
status: draft
summary: How commands request work, how events report it, and the planned one-outcome-per-command rule with activity IDs.
code:
    [
        Assets/Scripts/WorldState/CommandBuffer.cs,
        Assets/Scripts/WorldState/EventBuffer.cs,
        Assets/Scripts/WorldState/EventBus.cs,
        Assets/Scripts/WorldState/World.cs,
    ]
related: [ARCH-ecs-world, ARCH-ai-intent-workflow, ARCH-navigation, ADR-004, ADR-009]
---

# Commands, events and outcomes

## Intended

- The World owns a **command buffer** and an **event buffer**. Publish/subscribe on game state is not
  the general mechanism for these flows.
- A **command** is one concrete activity (move here, place this). It holds no AI or navigation policy.
- The chain is: an intent selects a state; the **state** creates the command; command processing turns it
  into component changes; systems carry out the activity and decide its result.
- **One active command per unit.** Replacing work is handled centrally, so a command type does not need
  to know about every other command it might conflict with.
- **One activity has exactly one outcome**: succeeded, failed or cancelled (ADR-009). A group command
  is split into one activity per unit. An outcome is only the final result, not every change along the way.
- An **activity ID** links an outcome to the behaviour waiting for it. The system that decides the
  outcome calls the registered callback at that moment; registrations are removed after delivery and
  when their entity is removed.
- **Events or callbacks** (ADR-004): events for hand-offs between systems, processed once with no
  hidden state; callbacks only for an instant reply to a waiting caller outside the ECS, such as an
  outcome. A direct call to another system is kept for changes that must happen in the same frame.
- The publish/subscribe `EventBus` is kept for now as possible future infrastructure.

## Today

- `CommandBuffer` and `EventBuffer` are double-buffered: writes go to one dictionary (per type), reads
  come from the other, and a swap exchanges them.
- Both buffers are swapped at the start of every `World.Update`; `FixedUpdate` never touches them.
  Each command and event is processed exactly once, at most one frame after it arrives
  (`specs/world-loop/spec.md`).
- `EventBus` (synchronous publish/subscribe) still exists in the World, but nothing uses it.
- No outcome events exist on `main`. An outcome bus (`ActivityOutcomeBus`) is in progress on the
  `AIFoundation` branch.

| Command                                                | Sent by              | Handled by                        |
| ------------------------------------------------------ | -------------------- | --------------------------------- |
| `CameraMoveCommand`, `CameraZoomCommand`               | `PlayerInputHandler` | `CameraSystem`                    |
| `SelectCommand`                                        | `PlayerInputHandler` | `SelectSystem`                    |
| `MoveCommand` (a list of units and a target point)     | `PlayerInputHandler` | `MovementCommandProcessingSystem` |
| `SelectBuildingToBuildCommand`                         | `IconsScrollView`    | `BuildingSystem`                  |
| `CancelBuildingToBuildCommand`, `PlaceBuildingCommand` | `PlayerInputHandler` | `BuildingSystem`                  |

| Event                    | Sent by             | Handled by                 |
| ------------------------ | ------------------- | -------------------------- |
| `HighlightEntitiesEvent` | `SelectSystem`      | `HighlightSystem`          |
| `PathFoundEvent`         | `PathFindingSystem` | `MovementResolutionSystem` |

## Gaps

- **Group orders are not split yet:** one `MoveCommand` drives several units with no per-unit activity.
- **No outcomes on `main`.** The prototype on `AIFoundation` does not remove callbacks after delivery or
  when an entity is removed. ([#65](https://github.com/OpenTowerRTS/OpenWorldTowerDefense/issues/65))
- **Not yet defined per command:** what counts as success or failure.
- **Building placement reaches into Unity** (see the Unity integration page); planned to report its
  result as an outcome instead.
