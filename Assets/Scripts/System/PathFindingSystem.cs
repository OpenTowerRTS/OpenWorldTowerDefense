using System.Collections.Generic;
using Game.Navigation;
using UnityEngine;

// The only system that adds or removes PathFindingRequest, so a search is cancelled whenever its request
// goes away and a result is never reported for a request that no longer exists.
public class PathFindingSystem : IGameSystem, IUpdatableSystem, IPathRequests
{
    private World _world;

    private readonly IPathFinder _pathFinder;

    public PathFindingSystem(IPathFinder pathFinder) => _pathFinder = pathFinder;

    public void Initialize(World world)
    {
        _world = world;
        _world.EntityUnregistering += OnEntityUnregistering;
        Debug.Log("PathFindingSystem initialized");
    }

    public void Shutdown()
    {
        _world.EntityUnregistering -= OnEntityUnregistering;
        Debug.Log("PathFindingSystem shutdown");
    }

    public void RequestPath(EntityID entity, Vector2 start, Vector2 destination)
    {
        // Spec: SPEC-unit-movement R-4
        CancelPath(entity);
        PathFindingRequest request = new(start, destination, RequestIdGenerator.GenerateID());
        _world.AddComponentToEntity(entity, request);
        _pathFinder.submitPathQuery(new PathQuery(request.StartPosition, request.EndPosition, request.requestId));
    }

    private void CancelPath(EntityID entity)
    {
        if (CancelSearch(entity))
        {
            _world.RemoveComponentFromEntity<PathFindingRequest>(entity);
        }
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
                _world.Events.AddEvent(new PathFoundEvent(entityId, request.EndPosition, path));
            }
        }
    }

    // Spec: SPEC-unit-movement R-13
    // The World removes the request itself once the entity is gone.
    private void OnEntityUnregistering(EntityID entity) => CancelSearch(entity);

    private bool CancelSearch(EntityID entity)
    {
        if (!_world.TryGetComponentFromEntity(entity, out PathFindingRequest request))
        {
            return false;
        }

        _pathFinder.cancelPathQuery(request.requestId);
        return true;
    }
}
