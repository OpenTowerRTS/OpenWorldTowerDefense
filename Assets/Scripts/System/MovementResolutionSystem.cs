using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class MovementResolutionSystem : IGameSystem, IUpdatableSystem
{
    private World _world;
    public void Initialize(World world)
    {
        _world = world;
        _world.AddSystem(this);
        Debug.Log("MovementResolutionSystem initialized");
    }

    public void Shutdown() => Debug.Log("MovementResolutionSystem shutdown");
    public void Update(float deltaTime)
    {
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
                    //Debug.Log($"Reset Movement for Entity: {entityId}");
                    _world.RemoveComponentFromEntity<MovementTargetComponent>(entityId);
                    _world.RemoveComponentFromEntity<PathComponent>(entityId);
                    movementComponent.CurrSpeed = Vector3.zero;
                    movementComponent.ShouldStopNextFrame = false;
                }
                movementComponent.ShouldStopNextFrame = movementComponent.CurrSpeed.magnitude * deltaTime > dist;
            }
        }
    }
}
