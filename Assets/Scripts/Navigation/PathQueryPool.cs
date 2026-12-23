using System.Collections.Generic;
using UnityEngine;

namespace Game.Navigation
{
    // Lends a fixed set of search agents to queued path queries, one query per agent.
    // A query is queued, then running (holds an agent), then finished (holds a result until read).
    public sealed class PathQueryPool : IPathFinder
    {
        private readonly HashSet<RequestId> _live = new();
        private readonly Queue<PathQuery> _queued = new();
        private readonly Queue<IPathSearchAgent> _idleAgents = new();
        private readonly Dictionary<RequestId, IPathSearchAgent> _running = new();
        private readonly Dictionary<RequestId, Vector3[]> _results = new();
        private readonly List<RequestId> _finishedThisUpdate = new();

        public int IdleAgentCount => _idleAgents.Count;

        public void AddAgent(IPathSearchAgent agent) => _idleAgents.Enqueue(agent);

        public void Update()
        {
            CollectFinished();
            StartQueued();
        }

        public void submitPathQuery(PathQuery request)
        {
            _live.Add(request.requestId);
            _queued.Enqueue(request);
        }

        public PathRequestStatus TryGetPathResult(RequestId requestId, out Vector3[] pathResult)
        {
            if (!_results.Remove(requestId, out pathResult))
            {
                return PathRequestStatus.Pending;
            }

            // Spec: SPEC-unit-movement R-8
            return pathResult != null ? PathRequestStatus.Completed : PathRequestStatus.Unreachable;
        }

        public void cancelPathQuery(RequestId requestId)
        {
            // Spec: SPEC-unit-movement R-4 R-13
            // A queued query stays in the queue and is skipped when its turn comes.
            // Only a running query holds an agent; a queued or finished one has none to free.
            _live.Remove(requestId);
            if (_running.Remove(requestId, out IPathSearchAgent agent))
            {
                agent.StopSearch();
                _idleAgents.Enqueue(agent);
            }

            _results.Remove(requestId);
        }

        private void CollectFinished()
        {
            _finishedThisUpdate.Clear();
            foreach ((RequestId requestId, IPathSearchAgent agent) in _running)
            {
                if (!agent.IsSearching)
                {
                    _results[requestId] = agent.Result;
                    _finishedThisUpdate.Add(requestId);
                }
            }

            foreach (RequestId requestId in _finishedThisUpdate)
            {
                _running.Remove(requestId, out IPathSearchAgent agent);
                _live.Remove(requestId);
                _idleAgents.Enqueue(agent);
            }
        }

        private void StartQueued()
        {
            while (_queued.Count > 0 && _idleAgents.Count > 0)
            {
                PathQuery query = _queued.Dequeue();
                if (!_live.Contains(query.requestId))
                {
                    continue;
                }

                IPathSearchAgent agent = _idleAgents.Dequeue();
                agent.StartSearch(query.StartPosition, query.EndPosition);
                _running[query.requestId] = agent;
            }
        }
    }
}
