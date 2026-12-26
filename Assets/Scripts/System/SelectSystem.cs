using System.Collections.Generic;
using Game.PlayerControl;

public class SelectSystem : IUpdatableSystem, IBaseGameSystem
{
    private readonly PlayerSelection _selection;
    private World _world;

    public SelectSystem(PlayerSelection selection) => _selection = selection;

    public void Initialize(World world)
    {
        _world = world;
        // Spec: SPEC-unit-selection INV-1
        _world.EntityUnregistering += _selection.Remove;
    }

    public void Shutdown()
    {
        _world.EntityUnregistering -= _selection.Remove;
        _selection.Clear();
    }

    // For now, only allowed to select one entity and selection cleared when selecting another entity.
    public void Update(float deltaTime)
    {
        if (_world.Commands.GetCommands(out List<SelectCommand> _selectCommands) && _selectCommands.Count > 0)
        {
            foreach (SelectCommand command in _selectCommands)
            {
                if (command.TargetEntityID is not EntityID targetEntityID)
                {
                    _selection.Clear();
                }
                // Spec: SPEC-unit-selection R-1 INV-1
                else if (_world.IsRegistered(targetEntityID))
                {
                    _selection.SelectOnly(targetEntityID);
                }

                // A copy, so a later change to the selection cannot rewrite what this event highlights.
                _world.Events.AddEvent(new HighlightEntitiesEvent(new List<EntityID>(_selection.Selected)));
            }
        }
    }
}
