using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Game.Tests.Movement
{
    // Answers only when a test says so, so a test controls where a path result lands relative to
    // orders, walking and removal. Like the real path finder, it drops answers to cancelled searches.
    internal sealed class FakePathFinder : IPathFinder
    {
        private readonly Dictionary<RequestId, (PathRequestStatus Status, Vector3[] Path)> _answers = new();
        private bool _nextUnreachableOnSubmit;

        public List<PathQuery> Submitted { get; } = new();
        public HashSet<RequestId> Cancelled { get; } = new();

        public PathQuery Latest => Submitted[^1];
        public IEnumerable<PathQuery> Live => Submitted.Where(query => !Cancelled.Contains(query.requestId));

        public void submitPathQuery(PathQuery request)
        {
            Submitted.Add(request);
            if (_nextUnreachableOnSubmit)
            {
                _nextUnreachableOnSubmit = false;
                AnswerUnreachable(request);
            }
        }

        // A path finder may answer before the next frame; this answers the next search as it is submitted.
        public void AnswerNextUnreachableOnSubmit() => _nextUnreachableOnSubmit = true;

        public void cancelPathQuery(RequestId requestId)
        {
            Cancelled.Add(requestId);
            _answers.Remove(requestId);
        }

        public PathRequestStatus TryGetPathResult(RequestId requestId, out Vector3[] pathResult)
        {
            if (_answers.Remove(requestId, out (PathRequestStatus Status, Vector3[] Path) answer))
            {
                pathResult = answer.Path;
                return answer.Status;
            }

            pathResult = null;
            return PathRequestStatus.Pending;
        }

        public void AnswerStraight(PathQuery query) =>
            Answer(query, PathRequestStatus.Completed, new[] { query.StartPosition, query.EndPosition });

        public void AnswerUnreachable(PathQuery query) => Answer(query, PathRequestStatus.Unreachable, null);

        public void Answer(PathQuery query, PathRequestStatus status, Vector3[] path)
        {
            if (!Cancelled.Contains(query.requestId))
            {
                _answers[query.requestId] = (status, path);
            }
        }

        // A result that slips through after cancelling, to check the game ignores it.
        public void AnswerEvenIfCancelled(PathQuery query) =>
            _answers[query.requestId] = (PathRequestStatus.Completed, new[] { query.StartPosition, query.EndPosition });
    }
}
