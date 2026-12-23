namespace Game.Navigation
{
    // Walking owns the movement target and the path. A direct call, not an event: a new order must stop
    // the unit in the same frame, and an event would let it walk one more frame.
    public interface IWalker
    {
        // Leaves the unit stopped with no movement target and no path. Only for units: the entity must
        // have a MovementComponent.
        public void Stop(EntityID entity);
    }
}
