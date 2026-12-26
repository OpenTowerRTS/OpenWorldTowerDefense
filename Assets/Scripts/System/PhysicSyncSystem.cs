using System;
using System.Collections.Generic;
using System.Linq;
using NavMeshPlus.Components;
using UnityEngine;

public class PhysicSyncSystem : IGameSystem, IFixedUpdatableSystem
{
    private World _world;
    private readonly Action _markNavMeshDirty;

    public PhysicSyncSystem(Action markNavMeshDirty) => _markNavMeshDirty = markNavMeshDirty;

    public void Initialize(World world)
    {
        _world = world;
        Debug.Log("PhysicSyncSystem initialized");
    }

    public void Shutdown() => Debug.Log("PhysicSyncSystem shutdown");
    public void FixedUpdate(float fixedDeltaTime)
    {
        SyncVelocities(fixedDeltaTime);
        ApplyColliderRequests();
    }

    private void SyncVelocities(float fixedDeltaTime)
    {
        // Only object that is movable (aka have MovementComponent) need to sync with Unity RigidBody
        IEnumerable<EntityID> entities = _world.GetEntitiesWithComponent<MovementComponent>();
        Debug.Log($"PhysicSyncSystem: {entities.Count()} entities");
        foreach (EntityID entityId in entities)
        {
            if (_world.GetEntityObject(entityId, out GameObject entityObject) && entityObject.TryGetComponent(out Rigidbody2D rb) && _world.TryGetComponentFromEntity(entityId, out MovementComponent movementComponent))
            {
                rb.linearVelocity = LimitVelocity(rb.position, movementComponent.CurrSpeed, movementComponent.DoNotMovePast, fixedDeltaTime);
            }
        }
    }

    // Spec: SPEC-unit-movement R-9 R-14
    // Applied on every physics step, because a slow frame runs several steps with the same velocity.
    private static Vector2 LimitVelocity(Vector2 position, Vector2 velocity, Vector2? doNotMovePast, float fixedDeltaTime)
        => doNotMovePast is Vector2 limit
            ? Vector2.ClampMagnitude(velocity, Vector2.Distance(position, limit) / fixedDeltaTime)
            : velocity;

    private void ApplyColliderRequests()
    {
        IEnumerable<EntityID> entitiesWithPhysicRequest = _world.GetEntitiesWithComponent<PhysicColliderRequest>();
        foreach (EntityID entityId in entitiesWithPhysicRequest)
        {
            if (_world.GetEntityObject(entityId, out GameObject entityObject) && _world.TryGetComponentFromEntity<PhysicColliderRequest>(entityId, out PhysicColliderRequest physicRequest))
            {
                ApplyColliderRequest(entityId, entityObject, physicRequest);
            }
            else
            {
                Debug.LogWarning($"PhysicSyncSystem: EntityID {entityId} has PhysicColliderRequest but no GameObject or missing PhysicColliderRequest component");
                _world.RemoveComponentFromEntity<PhysicColliderRequest>(entityId);
            }
        }
    }

    private void ApplyColliderRequest(EntityID entityId, GameObject entityObject, PhysicColliderRequest physicRequest)
    {
        switch (physicRequest.ShapeType)
        {
            case PhysicShapeType.Grid:
                BuildGridCollider(entityId, entityObject);
                break;
            case PhysicShapeType.None:
                break;
            case PhysicShapeType.Circle:
                break;
            case PhysicShapeType.Box:
                break;
            case PhysicShapeType.Polygon:
                break;
            default:
                Debug.LogWarning($"PhysicSyncSystem: EntityID {entityId} has unsupported PhysicShapeType {physicRequest.ShapeType}");
                break;
        }
        _world.RemoveComponentFromEntity<PhysicColliderRequest>(entityId);
        if (entityObject.TryGetComponent(out NavMeshModifier navMeshModifier))
        {
            // Mark NavMesh is dirty if the entity has a NavMeshModifer. This ensure the NavMesh is rebuilt
            _markNavMeshDirty();
        }
    }

    private void BuildGridCollider(EntityID entityId, GameObject entityObject)
    {
        if (!_world.TryGetComponentFromEntity<GridOccupancyComponent>(entityId, out GridOccupancyComponent gridOccupancyComponent))
        {
            return;
        }
        if (!entityObject.TryGetComponent<PolygonCollider2D>(out PolygonCollider2D polygonCollider))
        {
            polygonCollider = entityObject.AddComponent<PolygonCollider2D>();
        }
        Vector2Int entityGridPosition = Vector2Int.FloorToInt(GridUtils.WorldToGrid(entityObject.transform.position));
        List<Vector2> expanded = GridUtils.ExpandGridTilesToWorldPoints(gridOccupancyComponent.occupiedTiles.Select(tile => tile - entityGridPosition).ToList());
        List<Vector2> points = MeshUtils.ConvexHull(expanded);
        polygonCollider.SetPath(0, points);
    }
}
