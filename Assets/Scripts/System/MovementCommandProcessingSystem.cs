using System.Collections.Generic;
using UnityEngine;

public class MovementCommandProcessingSystem : IGameSystem, IUpdatableSystem
{
    private World _world;
    private readonly IPathFinder _pathFinder;
    public MovementCommandProcessingSystem(IPathFinder pathFinder) => _pathFinder = pathFinder;
    public void Initialize(World world)
    {
        _world = world;
        _world.AddSystem(this);
        Debug.Log("MovementCommandProcessingSystem initialized");
    }

    public void Shutdown() => Debug.Log("MovementCommandProcessingSystem shutdown");

    public void Update(float deltaTime)
    {
        if (!_world.Commands.GetCommands(out List<MoveCommand> movementCommands))
        {
            return;
        }

        // Spec: SPEC-unit-movement R-3
        // Commands are handled in arrival order, so a later order replaces an earlier one.
        foreach (MoveCommand command in movementCommands)
        {
            foreach (EntityID entityId in command.TargetEntityIDs)
            {
                // Spec: SPEC-unit-movement R-2 INV-4 R-13
                // Entities that cannot move, and units removed since the click, ignore the order.
                if (!_world.TryGetComponentFromEntity(entityId, out MovementComponent _) ||
                    !_world.GetEntityObject(entityId, out GameObject entityObject))
                {
                    continue;
                }

                EndCurrentOrder(entityId);
                RequestPath(entityId, entityObject.transform.position, command.TargetPosition);
            }
        }
    }

    // Spec: SPEC-unit-movement R-4
    // The unit stops and forgets the old order whether it was waiting or walking, so neither its path
    // nor a late search result can be used.
    private void EndCurrentOrder(EntityID entityId)
    {
        if (_world.TryGetComponentFromEntity(entityId, out PathFindingRequest request))
        {
            _pathFinder.cancelPathQuery(request.requestId);
            _world.RemoveComponentFromEntity<PathFindingRequest>(entityId);
        }

        if (_world.TryGetComponentFromEntity(entityId, out PathComponent _))
        {
            _world.RemoveComponentFromEntity<PathComponent>(entityId);
        }

        if (_world.TryGetComponentFromEntity(entityId, out MovementTargetComponent _))
        {
            _world.RemoveComponentFromEntity<MovementTargetComponent>(entityId);
        }

        ref MovementComponent movement = ref _world.GetComponentFromEntity<MovementComponent>(entityId);
        movement.CurrSpeed = Vector3.zero;
        movement.ShouldStopNextFrame = false;
    }

    // Spec: SPEC-unit-movement R-5
    private void RequestPath(EntityID entityId, Vector2 start, Vector2 destination)
    {
        PathFindingRequest request = new(start, destination, RequestIdGenerator.GenerateID());
        _world.AddComponentToEntity(entityId, request);
        _pathFinder.submitPathQuery(new PathQuery(request.StartPosition, request.EndPosition, request.requestId));
    }
}
