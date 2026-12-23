using System.Collections.Generic;
using UnityEngine;

public class HighlightSystem : IUpdatableSystem, IGameSystem
{
    private World _world;
    private readonly List<EntityID> _highlighted = new();

    public void Initialize(World world)
    {
        _world = world;
        Debug.Log("HighlightSystem initialized");
    }

    public void Shutdown() => _highlighted.Clear();

    public void Update(float deltaTime)
    {
        //Debug.Log("HighlightSystem Update called");
        if (_world.Events.GetEvents(out List<HighlightEntitiesEvent> highlightEvents) && highlightEvents.Count > 0)
        {
            Debug.Log($"HighlightSystem received {highlightEvents.Count} HighlightEntitiesEvent(s)");
            foreach (HighlightEntitiesEvent highlightEvent in highlightEvents)
            {
                IReadOnlyList<EntityID> entityIDs = highlightEvent.EntityIDs;

                // unhighlight previously highlighted entities
                foreach (EntityID entityId in _highlighted)
                {
                    // Logic to unhighlight the entity, e.g., remove highlight component or change material
                    if (_world.GetEntityObject(entityId, out GameObject entityObject))
                    {
                        if (entityObject.TryGetComponent(out HighlightDisplay display))
                        {
                            display.SetHighlight(false);
                        }
                    }
                }
                _highlighted.Clear();
                _highlighted.AddRange(entityIDs);
                Debug.Log($"HighlightSystem received HighlightEntitiesEvent for EntityIDs: {string.Join(", ", entityIDs)}");
                foreach (EntityID entityID in _highlighted)
                {
                    // Logic to highlight the entity, e.g., add highlight component or change material
                    if (_world.GetEntityObject(entityID, out GameObject entityObject))
                    {
                        if (entityObject.TryGetComponent(out HighlightDisplay display))
                        {
                            display.SetHighlight(true);
                        }
                    }
                }
            }
        }
    }
}

