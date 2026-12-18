---
id: DES-building-placement
type: design
status: reviewed
summary: The player picks a building from the build menu and places it on free grid tiles.
code:
    [
        Assets/Scripts/System/BuildlingSystem.cs,
        Assets/Scripts/Monobehaviour/BuildingSystemManager.cs,
        Assets/Scripts/Input/PlayerInputHandler.cs,
        Assets/Scripts/UI/IconsScrollView.cs,
    ]
related: [DES-unit-movement]
---

# Building placement

## Player experience

The player chooses a building, sees where it will go, and places it where there is room.

## Behaviour today

- Click a building icon in the build menu to enter **placement mode**. A grid appears, and a preview
  shadow of the building follows the cursor, snapped to the grid.
- Tiles the building cannot use show **red**. A tile cannot be used if another building occupies it.
- **Left-click** places the building if every tile it needs is free. It appears instantly, at no cost,
  and placement mode ends.
- If any tile is taken, nothing is placed and placement mode stays on.
- **Right-click** cancels placement mode.
- Buildings can go anywhere on the map.
- Placed buildings block units; paths go around them.

## Planned

- A unit standing on the spot blocks placement.
  ([#58](https://github.com/OpenTowerRTS/OpenWorldTowerDefense/issues/58))
- Terrain marks some tiles as unbuildable. There is no terrain yet.
  ([#62](https://github.com/OpenTowerRTS/OpenWorldTowerDefense/issues/62))
- Buildings cost resources. ([#59](https://github.com/OpenTowerRTS/OpenWorldTowerDefense/issues/59))
- Workers construct buildings over time.
  ([#60](https://github.com/OpenTowerRTS/OpenWorldTowerDefense/issues/60))
- Place several in a row, rotate, remove or sell.
  ([#61](https://github.com/OpenTowerRTS/OpenWorldTowerDefense/issues/61))
