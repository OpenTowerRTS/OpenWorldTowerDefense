using System.Collections.Generic;
using Game.Navigation;
using UnityEngine;

public class MovementCommandProcessingSystem : IGameSystem, IUpdatableSystem
{
    private World _world;
    private readonly IPathRequests _pathRequests;
    private readonly IWalker _walker;

    public MovementCommandProcessingSystem(IPathRequests pathRequests, IWalker walker)
    {
        _pathRequests = pathRequests;
        _walker = walker;
    }

    public void Initialize(World world)
    {
        _world = world;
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

                // Spec: SPEC-unit-movement R-4 R-5
                // The unit stops and forgets the old order whether it was waiting or walking: the new
                // request replaces the old search, so neither its path nor a late result can be used.
                // When the path is found, walking starts the walk itself.
                _walker.Stop(entityId);
                _pathRequests.RequestPath(entityId, entityObject.transform.position, command.TargetPosition);
            }
        }
    }
}
