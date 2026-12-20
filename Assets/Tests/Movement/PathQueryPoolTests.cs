using System.Collections.Generic;
using Game.Navigation;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.Movement
{
    public class PathQueryPoolTests
    {
        // Searches until the test finishes it, so a test controls when a query moves from running to finished.
        private sealed class FakeSearchAgent : IPathSearchAgent
        {
            public List<Vector3> Destinations { get; } = new();
            public int StopCount { get; private set; }
            public bool IsSearching { get; private set; }
            public Vector3[] Result { get; private set; }

            public void StartSearch(Vector3 start, Vector3 end)
            {
                Destinations.Add(end);
                IsSearching = true;
                Result = null;
            }

            public void StopSearch()
            {
                StopCount++;
                IsSearching = false;
            }

            public void Finish(Vector3[] path)
            {
                IsSearching = false;
                Result = path;
            }
        }

        private static readonly Vector3 A = new(1, 0, 0);
        private static readonly Vector3 B = new(2, 0, 0);
        private static readonly Vector3[] PathToA = { Vector3.zero, A };

        private PathQueryPool _pool;
        private FakeSearchAgent _agent;
        private int _nextId;

        [SetUp]
        public void SetUp()
        {
            _pool = new PathQueryPool();
            _agent = new FakeSearchAgent();
            _pool.AddAgent(_agent);
        }

        private RequestId Submit(Vector3 destination)
        {
            RequestId id = new(_nextId++);
            _pool.submitPathQuery(new PathQuery(Vector3.zero, destination, id));
            return id;
        }

        private RequestId SubmitRunning(Vector3 destination)
        {
            RequestId id = Submit(destination);
            _pool.Update();
            return id;
        }

        private RequestId SubmitFinished(Vector3 destination, Vector3[] path)
        {
            RequestId id = SubmitRunning(destination);
            _agent.Finish(path);
            _pool.Update();
            return id;
        }

        private PathRequestStatus Read(RequestId id) => _pool.TryGetPathResult(id, out _);

        [Test]
        public void R6_QueuedQuery_IsPendingUntilAnAgentIsFree()
        {
            SubmitRunning(A);
            RequestId queued = Submit(B);
            _pool.Update();

            Assert.That(Read(queued), Is.EqualTo(PathRequestStatus.Pending));
            Assert.That(_agent.Destinations, Is.EqualTo(new[] { A }));

            _agent.Finish(PathToA);
            _pool.Update();

            Assert.That(_agent.Destinations, Is.EqualTo(new[] { A, B }));
        }

        [Test]
        public void R6_QueuedQueries_StartInSubmitOrder()
        {
            Vector3 c = new(3, 0, 0);
            SubmitRunning(A);
            Submit(B);
            Submit(c);

            _agent.Finish(PathToA);
            _pool.Update();

            Assert.That(_agent.Destinations, Is.EqualTo(new[] { A, B }));
        }

        [Test]
        public void R6_EachAgentRunsOneQueryAtATime()
        {
            FakeSearchAgent second = new();
            _pool.AddAgent(second);
            Vector3 c = new(3, 0, 0);
            RequestId first = Submit(A);
            RequestId middle = Submit(B);
            RequestId last = Submit(c);
            _pool.Update();

            Assert.That(_agent.Destinations, Is.EqualTo(new[] { A }));
            Assert.That(second.Destinations, Is.EqualTo(new[] { B }));
            Assert.That(_pool.IdleAgentCount, Is.EqualTo(0));

            second.Finish(PathToA);
            _pool.Update();

            Assert.That(second.Destinations, Is.EqualTo(new[] { B, c }));
            Assert.That(Read(middle), Is.EqualTo(PathRequestStatus.Completed));
            Assert.That(Read(first), Is.EqualTo(PathRequestStatus.Pending));

            _agent.Finish(PathToA);
            second.Finish(null);
            _pool.Update();

            Assert.That(Read(first), Is.EqualTo(PathRequestStatus.Completed));
            Assert.That(Read(last), Is.EqualTo(PathRequestStatus.Unreachable));
            Assert.That(_pool.IdleAgentCount, Is.EqualTo(2));
        }

        [Test]
        public void R6_RunningQuery_IsPendingAndHoldsItsAgent()
        {
            RequestId running = SubmitRunning(A);

            Assert.That(Read(running), Is.EqualTo(PathRequestStatus.Pending));
            Assert.That(_pool.IdleAgentCount, Is.EqualTo(0));
        }

        [Test]
        public void R6_FinishedQuery_ReturnsItsPathOnceAndFreesItsAgent()
        {
            RequestId finished = SubmitFinished(A, PathToA);

            Assert.That(_pool.IdleAgentCount, Is.EqualTo(1));
            Assert.That(_pool.TryGetPathResult(finished, out Vector3[] path), Is.EqualTo(PathRequestStatus.Completed));
            Assert.That(path, Is.EqualTo(PathToA));
            Assert.That(Read(finished), Is.EqualTo(PathRequestStatus.Pending));
        }

        [Test]
        public void R8_FinishedWithoutPath_IsUnreachable()
        {
            RequestId finished = SubmitFinished(A, null);

            Assert.That(_pool.TryGetPathResult(finished, out Vector3[] path), Is.EqualTo(PathRequestStatus.Unreachable));
            Assert.That(path, Is.Null);
        }

        [Test]
        public void R4_CancelQueued_IsNeverSearchedAndHasNoResult()
        {
            SubmitRunning(A);
            RequestId queued = Submit(B);

            _pool.cancelPathQuery(queued);
            _agent.Finish(PathToA);
            _pool.Update();
            _pool.Update();

            Assert.That(_agent.Destinations, Is.EqualTo(new[] { A }));
            Assert.That(_pool.IdleAgentCount, Is.EqualTo(1));
            Assert.That(Read(queued), Is.EqualTo(PathRequestStatus.Pending));
        }

        [Test]
        public void R4_CancelQueued_DoesNotDelayTheNextQuery()
        {
            SubmitRunning(A);
            RequestId cancelled = Submit(B);
            Submit(A);

            _pool.cancelPathQuery(cancelled);
            _agent.Finish(PathToA);
            _pool.Update();

            Assert.That(_agent.Destinations, Is.EqualTo(new[] { A, A }));
        }

        [Test]
        public void R4_CancelRunning_StopsTheSearchAndReturnsItsAgentOnce()
        {
            RequestId running = SubmitRunning(A);

            _pool.cancelPathQuery(running);

            Assert.That(_agent.StopCount, Is.EqualTo(1));
            Assert.That(_pool.IdleAgentCount, Is.EqualTo(1));
        }

        [Test]
        public void R13_CancelRunning_ResultThatArrivesLaterIsIgnored()
        {
            RequestId running = SubmitRunning(A);

            _pool.cancelPathQuery(running);
            _agent.Finish(PathToA);
            _pool.Update();

            Assert.That(Read(running), Is.EqualTo(PathRequestStatus.Pending));
            Assert.That(_pool.IdleAgentCount, Is.EqualTo(1));
        }

        [Test]
        public void R4_CancelRunning_FreedAgentAnswersOnlyTheNextQuery()
        {
            RequestId cancelled = SubmitRunning(A);
            _pool.cancelPathQuery(cancelled);

            RequestId next = SubmitFinished(B, PathToA);

            Assert.That(Read(cancelled), Is.EqualTo(PathRequestStatus.Pending));
            Assert.That(Read(next), Is.EqualTo(PathRequestStatus.Completed));
            Assert.That(_pool.IdleAgentCount, Is.EqualTo(1));
        }

        [Test]
        public void R4_CancelFinished_DropsTheUnreadResultWithoutReturningTheAgentAgain()
        {
            RequestId finished = SubmitFinished(A, PathToA);

            _pool.cancelPathQuery(finished);

            Assert.That(Read(finished), Is.EqualTo(PathRequestStatus.Pending));
            Assert.That(_agent.StopCount, Is.EqualTo(0));
            Assert.That(_pool.IdleAgentCount, Is.EqualTo(1));
        }

        [Test]
        public void R13_CancelTwice_AtEveryStage_ReturnsEachAgentOnce()
        {
            RequestId running = SubmitRunning(A);
            RequestId queued = Submit(B);
            _pool.cancelPathQuery(queued);
            _pool.cancelPathQuery(queued);
            _pool.cancelPathQuery(running);
            _pool.cancelPathQuery(running);
            RequestId finished = SubmitFinished(A, PathToA);
            _pool.cancelPathQuery(finished);
            _pool.cancelPathQuery(finished);

            Assert.That(_agent.StopCount, Is.EqualTo(1));
            Assert.That(_pool.IdleAgentCount, Is.EqualTo(1));
            Assert.That(_agent.Destinations, Is.EqualTo(new[] { A, A }));
        }

        [Test]
        public void R13_UnknownId_CancelAndReadDoNothing()
        {
            RequestId unknown = new(999);

            Assert.DoesNotThrow(() => _pool.cancelPathQuery(unknown));
            Assert.That(Read(unknown), Is.EqualTo(PathRequestStatus.Pending));
            Assert.That(_pool.IdleAgentCount, Is.EqualTo(1));
            Assert.That(_agent.StopCount, Is.EqualTo(0));
        }
    }
}
