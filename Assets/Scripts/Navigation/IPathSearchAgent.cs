using UnityEngine;

namespace Game.Navigation
{
    // One search at a time, so the pool can lend it to one query and take it back.
    public interface IPathSearchAgent
    {
        public bool IsSearching { get; }

        // The finished search's path, or null when there is none.
        public Vector3[] Result { get; }

        public void StartSearch(Vector3 start, Vector3 end);
        public void StopSearch();
    }
}
