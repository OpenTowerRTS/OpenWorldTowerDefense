using UnityEngine;

namespace Game.Navigation
{
    // The path search owns the path request. A direct call, not an event: the request must exist in the
    // same frame as the order, so the order replaces the old search at once and walking can tell a path
    // found for the old order from one for the new order.
    public interface IPathRequests
    {
        // Replaces and cancels any search already running for the entity. A complete, non-empty result is
        // reported as a PathFoundEvent; any other result ends the request silently.
        public void RequestPath(EntityID entity, Vector2 start, Vector2 destination);
    }
}
