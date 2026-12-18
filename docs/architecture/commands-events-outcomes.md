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
related: [ARCH-ecs-world, ARCH-ai-intent-workflow, ARCH-navigation, ADR-009]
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
- The publish/subscribe `EventBus` is kept for now as possible future infrastructure.

## Today

- `CommandBuffer` and `EventBuffer` are double-buffered: writes go to one dictionary (per type), reads
  come from the other, and a swap exchanges them.
- The command buffer is swapped at the end of each `FixedUpdate` that runs. The event buffer is swapped
  by `Update`, but only after both clocks have seen the current version.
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

| Event                    | Sent by        | Handled by        |
| ------------------------ | -------------- | ----------------- |
| `HighlightEntitiesEvent` | `SelectSystem` | `HighlightSystem` |

## Gaps

- **Buffer timing is subtle.** Commands are written and read during `Update` but swapped only by a
  `FixedUpdate` that runs, and both clocks skip work based on version counters. Unity runs zero, one or
  several `FixedUpdate`s per frame. Whether every command is handled exactly once has not been shown.
  ADR-003 moves this work to `Update` ([#47](https://github.com/OpenTowerRTS/OpenWorldTowerDefense/issues/47)),
  which removes most of the cross-clock race; re-check after that whether a TLA+ model is still needed.
- **Group orders are not split yet:** one `MoveCommand` drives several units with no per-unit activity.
- **The move order holds the live selection list,** not a copy.
  ([#46](https://github.com/OpenTowerRTS/OpenWorldTowerDefense/issues/46))
- **No outcomes on `main`.** The prototype on `AIFoundation` does not remove callbacks after delivery or
  when an entity is removed. ([#65](https://github.com/OpenTowerRTS/OpenWorldTowerDefense/issues/65))
- **Not yet defined per command:** what counts as success or failure.
- **Building placement reaches into Unity** (see the Unity integration page); planned to report its
  result as an outcome instead.
