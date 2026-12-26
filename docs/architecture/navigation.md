---
id: ARCH-navigation
type: architecture
status: draft
summary: Pathfinding as an external NavMeshPlus service queried asynchronously, and how ECS systems turn paths into movement.
code:
    [
        Assets/Scripts/Monobehaviour/NavMeshService.cs,
        Assets/Scripts/Monobehaviour/DefaultPathFinder.cs,
        Assets/Scripts/Navigation/PathQueryPool.cs,
        Assets/Scripts/Navigation/IPathSearchAgent.cs,
        Assets/Scripts/Interface/Service/IPathFinder.cs,
        Assets/Scripts/Event/PathFoundEvent.cs,
        Assets/Scripts/Interface/System/IPathRequests.cs,
        Assets/Scripts/Interface/System/IWalker.cs,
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

- `NavMeshService` (a `MonoBehaviour`) finds or creates the `NavMeshSurface`, builds it on
  start, and rebuilds the whole mesh in `Update` when marked dirty. `PhysicSyncSystem` marks it dirty
  when it adds a collider to a newly placed building.
- `DefaultPathFinder` implements `IPathFinder` with a pool of 4 agents and a first-in, first-out queue.
  It is a thin Unity bridge: it creates the NavMesh agents and forwards every call to `PathQueryPool`,
  plain C# that keeps the queued, running and finished queries and lends agents through
  `IPathSearchAgent`, so EditMode tests drive it with fake agents. Each `Update` the pool collects
  finished agents and assigns waiting queries. A complete path returns its
  corners; a partial or invalid path, one with no corners, or a destination the
  NavMesh agent refuses (such as a point inside an obstacle) is reported as unreachable. Cancelling
  works whether the query is queued, running or finished.
- The caller creates the request ID; submitting does not return one.
- ECS side:
    Each movement component has one owning system (ADR-004). Movement is the only feature that
    requests paths; other features will issue move commands.
    1. `MovementCommandProcessingSystem` (Command phase): skips entities without a movement component,
       then calls `IWalker.Stop` and `IPathRequests.RequestPath`. Both are direct calls because a new
       order must stop the unit and replace its search in the same frame. It adds or removes no
       component itself.
    2. `MovementResolutionSystem` owns the movement target and the path. Each `Update` it first starts
       a walk for every `PathFoundEvent` from the frame before, unless the unit was removed or has a
       path request again (a newer order); then it stops units that arrived. It runs before path
       finding, so a newer order's request is still there when the old path is checked, and before
       path following, so a unit whose path ends where it stands never moves.
    3. `PathFindingSystem` owns the path request. A request replaces any earlier one for the unit and
       submits the query. Each `Update` it drops finished requests and emits a `PathFoundEvent` for a
       usable path only. It also cancels the query of a unit being removed.
    4. `PathFollowingSystem`: points the velocity at the next waypoint, and sets that waypoint as the
       point the unit must not move past.
    5. `PhysicSyncSystem`: copies velocity to `Rigidbody2D.linearVelocity`, limited so that a physics
       step ends on that point rather than beyond it. It only reads `MovementComponent`.

## Gaps

Found by reading the code; not yet confirmed in play. Each has an issue.

- **Stale paths:** a path is not invalidated when a new building blocks it (TODO in the code). ([#53](https://github.com/OpenTowerRTS/OpenWorldTowerDefense/issues/53))
- **Full NavMesh rebuilds** happen once per newly placed building, on the main thread. To try: update only
  the area around the building, or carve with an obstacle; smaller separate meshes if neither works.
  ([#52](https://github.com/OpenTowerRTS/OpenWorldTowerDefense/issues/52))
- **Partial paths are treated as unreachable;** the design wants the unit to go as close as it can. ([#39](https://github.com/OpenTowerRTS/OpenWorldTowerDefense/issues/39))
