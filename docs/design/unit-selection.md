---
id: DES-unit-selection
type: design
status: reviewed
summary: How the player selects and deselects a unit or building, and what selection is for.
code:
    [
        Assets/Scripts/Input/PlayerSelection.cs,
        Assets/Scripts/System/SelectSystem.cs,
        Assets/Scripts/System/HighlightSystem.cs,
        Assets/Scripts/Input/PlayerInputHandler.cs,
    ]
related: [DES-unit-movement]
---

# Selection

## Player experience

The player clicks something to choose it, sees that it is chosen, and can then give it orders.

## Behaviour today

- **Left-click** a selectable unit or building to select it. It is highlighted.
- Only one thing can be selected at a time. Clicking another replaces the selection.
- **Right-click** clears the selection (outside building placement).
- Clicks on the UI never select anything in the world.

## Planned

- **Multi-select:** drag a box to select several units; Shift + left-click adds a unit to the selection,
  or removes it if already selected.
  ([#11](https://github.com/OpenTowerRTS/OpenWorldTowerDefense/issues/11))
- **Information panel** for the selected thing: portrait, stats and health, plus skills for heroes.
  ([#23](https://github.com/OpenTowerRTS/OpenWorldTowerDefense/issues/23))
- **Enemies can be selected** to inspect them, once enemies exist.
  ([#10](https://github.com/OpenTowerRTS/OpenWorldTowerDefense/issues/10))
- **Buildings take orders**, for example to produce units. A building gains an ability by gaining the
  component for it, which is one reason the game uses ECS.
  ([#14](https://github.com/OpenTowerRTS/OpenWorldTowerDefense/issues/14))
