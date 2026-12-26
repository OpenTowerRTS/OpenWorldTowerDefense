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
                if (currIndex < pathLength && HasReachedOrPassed(entityObject.transform.position, pathComponent.PathPoints, currIndex))
                {
                    currIndex += 1;
                    pathComponent.CurrentPathIndex += 1;
                }

                if (currIndex < pathLength)
                {
                    Vector2 waypoint = pathComponent.PathPoints[currIndex];
                    Vector2 toWaypoint = waypoint - (Vector2)entityObject.transform.position;
                    movementComponent.CurrSpeed = toWaypoint.normalized * movementComponent.MaxSpeed;
                    // Spec: SPEC-unit-movement R-9 R-14
                    movementComponent.DoNotMovePast = waypoint;
                }

            }
        }
    }

    private const float ReachedDistance = 0.001f;

    // A collision can push a unit past its waypoint. Being at or beyond the waypoint along its path segment
    // means it was passed. The segment, not the velocity, decides: velocity can still point at an earlier
    // waypoint, and on a sharp turn that would skip this one.
    // Only x and y count: path points sit at the navigation mesh's depth and 2D physics never moves in z.
    private static bool HasReachedOrPassed(Vector2 position, Vector3[] path, int index)
    {
        Vector2 waypoint = path[index];
        Vector2 toWaypoint = waypoint - position;
        if (toWaypoint.sqrMagnitude <= ReachedDistance * ReachedDistance)
        {
            return true;
        }

        Vector2 segmentDirection = SegmentDirection(path, index);
        return segmentDirection != Vector2.zero && Vector2.Dot(toWaypoint, segmentDirection) <= 0f;
    }

    // The segment ending at this waypoint; for the first point, the segment leaving it, since the path starts there.
    private static Vector2 SegmentDirection(Vector3[] path, int index)
    {
        if (index > 0)
        {
            return (Vector2)path[index] - (Vector2)path[index - 1];
        }

        return path.Length > 1 ? (Vector2)path[1] - (Vector2)path[0] : Vector2.zero;
    }
}
