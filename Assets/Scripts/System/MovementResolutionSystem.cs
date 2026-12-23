using System.Collections.Generic;
using Game.Navigation;
using UnityEngine;

// The only system that adds or removes MovementTargetComponent and PathComponent, so a unit walks only
// with both and stops whenever they go. It starts a walk itself when a path is found.
public class MovementResolutionSystem : IGameSystem, IUpdatableSystem, IWalker
{
    private World _world;
    public void Initialize(World world)
    {
        _world = world;
        Debug.Log("MovementResolutionSystem initialized");
    }

    public void Shutdown() => Debug.Log("MovementResolutionSystem shutdown");

    // Spec: SPEC-unit-movement INV-1
    public void Stop(EntityID entity)
    {
        if (_world.TryGetComponentFromEntity(entity, out MovementTargetComponent _))
        {
            _world.RemoveComponentFromEntity<MovementTargetComponent>(entity);
        }

        if (_world.TryGetComponentFromEntity(entity, out PathComponent _))
        {
            _world.RemoveComponentFromEntity<PathComponent>(entity);
        }

        ref MovementComponent movement = ref _world.GetComponentFromEntity<MovementComponent>(entity);
        movement.CurrSpeed = Vector3.zero;
        movement.ShouldStopNextFrame = false;
    }

    public void Update(float deltaTime)
    {
        // Spec: SPEC-unit-movement R-11
        // Walks start before the arrival check, so a unit whose path ends where it stands stops before
        // path following can give it a velocity.
        StartFoundWalks();

        // Spec: SPEC-unit-movement INV-4
        // Only units get a movement target, so every entity here has a MovementComponent.
        IEnumerable<EntityID> entities = _world.GetEntitiesWithComponent<MovementTargetComponent>();
        // Debug.Log($"MovementResolutionSystem: processing {entities.Count()} entities");
        foreach (EntityID entityId in entities)
        {
            MovementTargetComponent movementTarget = _world.GetComponentFromEntity<MovementTargetComponent>(entityId);
            if (_world.GetEntityObject(entityId, out GameObject entityObject))
            {
                // Spec: SPEC-unit-movement R-11
                // Check if we reach the target and remove all the Movement related component.
                // Or if we reach the end of the path
                // Only x and y count: 2D physics never moves a unit in z.
                float dist = Vector2.Distance(entityObject.transform.position, movementTarget.TargetPosition);
                ref MovementComponent movementComponent = ref _world.GetComponentFromEntity<MovementComponent>(entityId);
                // Debug.Log($"MovementResolutionSystem: distance of entity {entityId}: {dist} with stop={movementComponent.ArrivalRadius}");
                if (dist < movementComponent.ArrivalRadius || movementComponent.ShouldStopNextFrame ||
                    (_world.TryGetComponentFromEntity(entityId, out PathComponent pathComponent) && pathComponent.CurrentPathIndex == pathComponent.PathPoints.Length))
                {
                    Stop(entityId);
                }
                movementComponent.ShouldStopNextFrame = movementComponent.CurrSpeed.magnitude * deltaTime > dist;
            }
        }
    }

    // Spec: SPEC-unit-movement R-6
    private void StartFoundWalks()
    {
        if (!_world.Events.GetEvents(out List<PathFoundEvent> foundPaths))
        {
            return;
        }

        foreach (PathFoundEvent found in foundPaths)
        {
            if (IsStillWaitingForThisPath(found.Entity))
            {
                _world.AddComponentToEntity(found.Entity, new MovementTargetComponent(found.Destination));
                _world.AddComponentToEntity(found.Entity, new PathComponent(found.Path, 0));
            }
        }
    }

    // Spec: SPEC-unit-movement R-4 R-13
    // A path is found one frame before it is read here. A unit removed in between has no MovementComponent.
    // A unit given a new order in between has a path request again, because this system runs before path
    // finding reads results in the same frame (GameBootstrap). Either way the path belongs to an order
    // that has ended.
    private bool IsStillWaitingForThisPath(EntityID entity)
        => _world.TryGetComponentFromEntity(entity, out MovementComponent _) &&
           !_world.TryGetComponentFromEntity(entity, out PathFindingRequest _);
}
