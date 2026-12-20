using System.Collections.Generic;
using UnityEngine;

public readonly struct MoveCommand : ICommand
{
    public IReadOnlyList<EntityID> TargetEntityIDs { get; }
    public Vector3 TargetPosition { get; }

    // Spec: SPEC-unit-movement R-1
    // Callers pass the live selection, which can change before the command is processed.
    public MoveCommand(IEnumerable<EntityID> targetEntityIDs, Vector3 targetPosition)
    {
        TargetEntityIDs = new List<EntityID>(targetEntityIDs);
        TargetPosition = targetPosition;
    }
}
