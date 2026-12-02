using UnityEngine;

public class EntityInfoComponentAuthor : MonoBehaviour, IComponentAuthor
{
    [Header("UI Display Info")]
    public string EntityName = "Unknown Entity";
    public string EntityType = "Unit";
    public Sprite Avatar;

    public void RegisterToWorld(World world, EntityID entityId)
    {
        EntityInfoComponent infoComponent = new()
        {
            EntityName = EntityName,
            EntityType = EntityType,
            Avatar = Avatar
        };

        world.AddComponentToEntity(entityId, infoComponent);
    }
}
