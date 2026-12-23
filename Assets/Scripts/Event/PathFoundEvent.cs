using UnityEngine;

namespace Game.Navigation
{
    // A path search found a complete, non-empty path for the entity's latest request.
    public readonly struct PathFoundEvent : IEvent
    {
        public EntityID Entity { get; }
        public Vector3 Destination { get; }
        public Vector3[] Path { get; }

        public PathFoundEvent(EntityID entity, Vector3 destination, Vector3[] path)
        {
            Entity = entity;
            Destination = destination;
            Path = path;
        }
    }
}
