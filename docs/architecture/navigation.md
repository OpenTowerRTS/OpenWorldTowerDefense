---
id: ARCH-navigation
type: architecture
status: draft
summary: Pathfinding as an external NavMeshPlus service queried asynchronously, and how ECS systems turn paths into movement.
code:
    [
        Assets/Scripts/Monobehaviour/NavigationSystemManager.cs,
        Assets/Scripts/Monobehaviour/DefaultPathFinder.cs,
        Assets/Scripts/Interface/Service/IPathFinder.cs,
        Assets/Scripts/System/MovementCommandProcessingSystem.cs,
        Assets/Scripts/System/PathFindingSystem.cs,
        Assets/Scripts/System/PathFollowingSystem.cs,
        Assets/Scripts/System/MovementResolutionSystem.cs,
        Assets/Scripts/System/PhysicSyncSystem.cs,
    ]
related: [DES-unit-movement, ARCH-ecs-world, ARCH-commands-events]
---

# Navigation

## Intended

- Use **NavMeshPlus** behind `IPathFinder` (ADR-011): it works in 2D, avoids writing our own A\*, and
  stays close to Unity's 3D navigation.
- Navigation is an **external service**, not owned by the World. Systems use it; the World does not
  manage its lifecycle. No large service-locator layer just to pass it around.
- **Asynchronous queries:** submit a path query and get a request ID, poll or receive the result later,
  cancel by request ID. Request states: pending, completed, unreachable.
- The service runs a **pool of NavMesh agents** used only to compute paths; the pool size is configurable
  ([#64](https://github.com/OpenTowerRTS/OpenWorldTowerDefense/issues/64)).
- **A NavMesh agent never moves the unit.** ECS systems take the path, compute velocity, and the unit
  moves through its `Rigidbody` velocity (not by setting the transform).
- When buildings change the map, the NavMesh is marked dirty and rebuilt.
- **Grid and NavMesh each have one job.** The grid is only for placing buildings (snapping, tile
  occupancy). Units move only on the NavMesh; they never snap to or occupy tiles, and the grid never
  decides where units can walk. Buildings reach the NavMesh as colliders. A placement check that a unit
  is in the way ([#58](https://github.com/OpenTowerRTS/OpenWorldTowerDefense/issues/58)) looks at unit
  positions, not grid occupancy.

## Today

- `NavigationSystemManager` (a `MonoBehaviour`) finds or creates the `NavMeshSurface`, builds it on
  start, and rebuilds the whole mesh in `Update` when marked dirty. `PhysicSyncSystem` marks it dirty
  when it adds a collider to a newly placed building.
- `DefaultPathFinder` implements `IPathFinder` with a pool of 4 agents and a first-in, first-out queue.
  Each `Update` it collects finished agents and assigns waiting queries. A complete path returns its
  corners; a partial path is reported as unreachable.
- The caller creates the request ID; submitting does not return one.
- ECS side:
    1. `MovementCommandProcessingSystem` (`Update`): sets the movement target, cancels any previous
       request, adds a path request component, submits the query.
    2. `PathFindingSystem` (`FixedUpdate`): on completion stores the path; on unreachable drops the
       request and the movement target.
    3. `PathFollowingSystem`: points the velocity at the next waypoint.
    4. `MovementResolutionSystem`: on arrival removes the target and path and zeroes velocity.
    5. `PhysicSyncSystem`: copies velocity to `Rigidbody2D.linearVelocity`.

## Gaps

Found by reading the code; not yet confirmed in play. Each has an issue.

- **Cancelling can throw.** `cancelPathQuery` assumes the request is assigned to an agent. A second move
  order that arrives while the first query is still queued, or finished but not yet read, hits a missing
  key. Cancelling must work in every state. ([#42](https://github.com/OpenTowerRTS/OpenWorldTowerDefense/issues/42))
- **Some results never arrive.** Only complete and partial paths produce a result. An invalid path
  leaves the request pending forever; it should remove the request. ([#43](https://github.com/OpenTowerRTS/OpenWorldTowerDefense/issues/43))
- **An ignored order does not keep the old one intact.** If a moving unit gets an unreachable order, the
  target and request are dropped but the old path stays. At the path's end velocity is never reset,
  because only a unit with a movement target is checked for arrival, so it drifts. ([#44](https://github.com/OpenTowerRTS/OpenWorldTowerDefense/issues/44))
- **Two routes to the same service:** queries go through the injected path finder, cancellation through
  the static `GameBootstrap.NavigationSystemManager` (against ADR-005). ([#48](https://github.com/OpenTowerRTS/OpenWorldTowerDefense/issues/48))
- **No movement check:** any selected entity gets a move order, including ones without a movement
  component, which breaks `PathFollowingSystem`. ([#45](https://github.com/OpenTowerRTS/OpenWorldTowerDefense/issues/45))
- **Stale paths:** a path is not invalidated when a new building blocks it (TODO in the code). ([#53](https://github.com/OpenTowerRTS/OpenWorldTowerDefense/issues/53))
- **Full NavMesh rebuilds** happen once per newly placed building, on the main thread. To try: update only
  the area around the building, or carve with an obstacle; smaller separate meshes if neither works.
  ([#52](https://github.com/OpenTowerRTS/OpenWorldTowerDefense/issues/52))
- **Partial paths are treated as unreachable;** the design wants the unit to go as close as it can. ([#39](https://github.com/OpenTowerRTS/OpenWorldTowerDefense/issues/39))
