using System.Collections.Generic;
using UnityEngine;

public class PathFindingSystem : IGameSystem, IUpdatableSystem
{
    private World _world;

    private readonly IPathFinder _pathFinder;
    public PathFindingSystem(IPathFinder pathFinder) => _pathFinder = pathFinder;
    public void Initialize(World world)
    {
        _world = world;
        _world.AddSystem(this);
        _world.EntityUnregistering += CancelSearch;
        Debug.Log("PathFindingSystem initialized");
    }

    public void Shutdown()
    {
        _world.EntityUnregistering -= CancelSearch;
        Debug.Log("PathFindingSystem shutdown");
    }

    public void Update(float deltaTime)
    {
        IEnumerable<EntityID> entities = _world.GetEntitiesWithComponent<PathFindingRequest>();
        foreach (EntityID entityId in entities)
        {
            PathFindingRequest request = _world.GetComponentFromEntity<PathFindingRequest>(entityId);
            PathRequestStatus status = _pathFinder.TryGetPathResult(request.requestId, out Vector3[] path);
            if (status == PathRequestStatus.Pending)
            {
                continue;
            }

            _world.RemoveComponentFromEntity<PathFindingRequest>(entityId);

            // Spec: SPEC-unit-movement R-7 R-8
            // An unreachable or unusable result leaves the unit stopped, with no order.
            if (status == PathRequestStatus.Completed && path is { Length: > 0 })
            {
                // Spec: SPEC-unit-movement R-6
                _world.AddComponentToEntity(entityId, new MovementTargetComponent(request.EndPosition));
                _world.AddComponentToEntity(entityId, new PathComponent(path, 0));
            }
        }
    }

    // Spec: SPEC-unit-movement R-13
    private void CancelSearch(EntityID entityId)
    {
        if (_world.TryGetComponentFromEntity(entityId, out PathFindingRequest request))
        {
            _pathFinder.cancelPathQuery(request.requestId);
        }
    }
}
