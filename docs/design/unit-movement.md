---
id: DES-unit-movement
type: design
status: reviewed
summary: The player orders a selected unit to a destination; it walks there around obstacles, and an unreachable order is ignored.
code:
    [
        Assets/Scripts/Input/PlayerInputHandler.cs,
        Assets/Scripts/System/MovementCommandProcessingSystem.cs,
    ]
related: [DES-unit-selection, ARCH-navigation]
---

# Unit movement

## Player experience

Select a character and click a destination. The character moves there, avoiding obstacles.

## Behaviour

- With a unit selected, **left-click** on open ground to send it there.
- Only units that can move take the order; a selected building ignores it.
- The unit walks around buildings and other obstacles, and stops when it arrives.
- A new order replaces the old one at once: the unit stops, then walks as soon as its new path is found.
- **Unreachable destination (today):** the order is ignored and the unit stays stopped.

## Planned

- **Go as close as possible** instead of ignoring an unreachable order.
  ([#39](https://github.com/OpenTowerRTS/OpenWorldTowerDefense/issues/39))
- **Group moves in formation**, so units do not pile onto one point. Needs multi-select first.
  ([#39](https://github.com/OpenTowerRTS/OpenWorldTowerDefense/issues/39),
  [#11](https://github.com/OpenTowerRTS/OpenWorldTowerDefense/issues/11))
- **Re-route when a new building blocks the path,** without checking every path every tick.
  ([#53](https://github.com/OpenTowerRTS/OpenWorldTowerDefense/issues/53))
- **Feedback for an ignored order** (marker or cursor).
  ([#57](https://github.com/OpenTowerRTS/OpenWorldTowerDefense/issues/57))
