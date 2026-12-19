using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// This is driving the waypoint to waypoint movement in Path Component
public class PathFollowingSystem : IGameSystem, IUpdatableSystem
{
    private World _world;
    public void Initialize(World world)
    {
        _world = world;
        _world.AddSystem(this);
        Debug.Log("PathFollowingSystem initialized");
    }

    public void Shutdown() => Debug.Log("PathFollowingSystem shutdown");

    public void Update(float deltaTime)
    {
        IEnumerable<EntityID> entities = _world.GetEntitiesWithComponent<PathComponent>();
        Debug.Log($"PathFollowingSystem processing: {entities.Count()} entities");
        foreach (EntityID entityId in entities)
        {
            ref PathComponent pathComponent = ref _world.GetComponentFromEntity<PathComponent>(entityId);
            int currIndex = pathComponent.CurrentPathIndex;
            int pathLength = pathComponent.PathPoints.Length;
            if (pathComponent.CurrentPathIndex == pathLength)
            {
                continue;
            }

            if (_world.GetEntityObject(entityId, out GameObject entityObject))
            {
                // Move forward if are at the way point
                ref MovementComponent movementComponent = ref _world.GetComponentFromEntity<MovementComponent>(entityId);
                if (pathComponent.ShouldAdvanceNextFrame)
                {
                    pathComponent.ShouldAdvanceNextFrame = false;
                    currIndex += 1;
                    pathComponent.CurrentPathIndex += 1;
                }

                if (currIndex < pathLength && HasReachedOrPassed(entityObject.transform.position, pathComponent.PathPoints[currIndex], movementComponent.CurrSpeed))
                {
                    pathComponent.ShouldAdvanceNextFrame = false;
                    currIndex += 1;
                    pathComponent.CurrentPathIndex += 1;
                }

                if (currIndex < pathLength)
                {
                    Vector2 toWaypoint = (Vector2)pathComponent.PathPoints[currIndex] - (Vector2)entityObject.transform.position;
                    movementComponent.CurrSpeed = toWaypoint.normalized * movementComponent.MaxSpeed;
                    pathComponent.ShouldAdvanceNextFrame = movementComponent.MaxSpeed * deltaTime > toWaypoint.magnitude;
                }

            }
        }
    }

    private const float ReachedDistance = 0.001f;

    // Physics moves the unit only on physics ticks, which at high frame rates are many frames apart, so
    // a unit can step past its waypoint between two checks. Moving away from it means it was passed.
    // Only x and y count: path points sit at the navigation mesh's depth and 2D physics never moves in z.
    private static bool HasReachedOrPassed(Vector2 position, Vector2 waypoint, Vector2 velocity)
    {
        Vector2 toWaypoint = waypoint - position;
        return toWaypoint.sqrMagnitude <= ReachedDistance * ReachedDistance
            || (velocity != Vector2.zero && Vector2.Dot(toWaypoint, velocity) <= 0f);
    }
}
