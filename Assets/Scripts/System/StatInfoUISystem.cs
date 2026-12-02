using UnityEngine;

public class StatInfoUISystem : IGameSystem, IUpdatableSystem
{
    private World world;

    public void Initialize(World world)
    {
        this.world = world;
        world.AddSystem(this);
    }

    public void Shutdown() { }

    public void Update(float deltaTime)
    {
        if (StatInfoPanel.Instance == null)
        {
            return;
        }

        // 1. Hide panel if nothing is selected
        if (world.selectedEntities.Count == 0)
        {
            StatInfoPanel.Instance.HidePanel();
            return;
        }

        // 2. Show the panel and get the first selected entity
        StatInfoPanel.Instance.ShowPanel();
        EntityID selectedId = world.selectedEntities[0];

        // 3. Update Basic Info (Name, Type, Avatar)
        if (world.TryGetComponentFromEntity(selectedId, out EntityInfoComponent info))
        {
            StatInfoPanel.Instance.NameText.text = info.EntityName;
            StatInfoPanel.Instance.TypeText.text = info.EntityType;

            if (info.Avatar != null)
            {
                StatInfoPanel.Instance.AvatarImage.sprite = info.Avatar;
                StatInfoPanel.Instance.AvatarImage.enabled = true;
            }
            else
            {
                StatInfoPanel.Instance.AvatarImage.enabled = false;
            }
        }

        // 4. Update Combat Stats
        if (world.TryGetComponentFromEntity(selectedId, out StatComponent stats))
        {
            StatInfoPanel.Instance.AttackText.text = $"ATK: {stats.BaseAttack}";
            StatInfoPanel.Instance.SpeedText.text = $"SPD: {stats.BaseSpeed}";
            StatInfoPanel.Instance.RangeText.text = $"RNG: {stats.AttackRange}";
            StatInfoPanel.Instance.DefenseText.text = $"DEF: {stats.PhysicalDefense} / {stats.MagicDefense}";
        }

        // 5. Update Health
        if (world.TryGetComponentFromEntity(selectedId, out HealthComponent health))
        {
            StatInfoPanel.Instance.HealthText.text = $"HP: {health.CurrentHealth} / {health.MaxHealth}";
        }
    }
}
