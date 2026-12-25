using System.Collections.Generic;

namespace Game.PlayerControl
{
    // What the player has chosen to give orders to. Owned by player control, not the World (ADR-008),
    // and a list so it can hold several entities once multi-select exists.
    public sealed class PlayerSelection
    {
        private readonly List<EntityID> _selected = new();

        public IReadOnlyList<EntityID> Selected => _selected;

        public void SelectOnly(EntityID entity)
        {
            _selected.Clear();
            _selected.Add(entity);
        }

        public void Remove(EntityID entity) => _selected.Remove(entity);

        public void Clear() => _selected.Clear();
    }
}
