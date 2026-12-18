---
id: DES-camera
type: design
status: reviewed
summary: How the player pans and zooms the top-down camera.
code:
    [
        Assets/Scripts/System/CameraSystem.cs,
        Assets/Scripts/Input/PlayerInputHandler.cs,
    ]
related: [DES-game-concept]
---

# Camera

## Player experience

The player looks down on the map and moves the view freely to watch the base and send units around.

## Behaviour today

- **Pan** with WASD or the arrow keys, or by moving the mouse within 25 pixels of a screen edge.
- Holding **Alt** turns edge panning off, so the mouse can rest at the edge without moving the view.
- Panning runs at a constant speed. Moving diagonally is not faster than moving straight.
- **Zoom** with the mouse wheel, between a closest and a farthest limit. Zoom always centres on the
  middle of the screen, not the cursor, for consistency.

## Planned

- Stop at the map edges; today the camera pans forever.
  ([#54](https://github.com/OpenTowerRTS/OpenWorldTowerDefense/issues/54))
- Pan speed scales with zoom, so panning feels the same zoomed in or out.
  ([#55](https://github.com/OpenTowerRTS/OpenWorldTowerDefense/issues/55))
- Follow the hero during open-world exploration.
  ([#56](https://github.com/OpenTowerRTS/OpenWorldTowerDefense/issues/56))
