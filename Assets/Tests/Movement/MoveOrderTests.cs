using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;

namespace Game.Tests.Movement
{
    // Spec: SPEC-unit-movement. Every frame also checks the invariants that hold at all times: a unit
    // that is not walking is stopped (INV-1) and only the allowed component combinations exist (INV-2).
    public class MoveOrderTests
    {
        private const float PhysicsStep = 0.02f;
        private const float FrameTime = 1f / 60f;
        private const float Speed = 3f;
        private const float ArrivalRadius = 0.1f;
        private static readonly Vector3 X = new(3f, 0f, 0f);
        private static readonly Vector3 Y = new(0f, 3f, 0f);

        private World _world;
        private FakePathFinder _pathFinder;
        private readonly List<GameObject> _objects = new();
        private readonly List<EntityID> _units = new();
        private EntityID _unit;
        private float _physicsClock;

        [SetUp]
        public void SetUp()
        {
            _world = new World();
            _world.Initialize();
            _pathFinder = new FakePathFinder();
            _physicsClock = 0f;

            MovementResolutionSystem resolution = new();
            PathFindingSystem pathFinding = new(_pathFinder);
            MovementCommandProcessingSystem commands = new(pathFinding, resolution);
            PathFollowingSystem pathFollowing = new();
            commands.Initialize(_world);
            resolution.Initialize(_world);
            pathFinding.Initialize(_world);
            pathFollowing.Initialize(_world);
            _world.Phases[World.EWorldPhase.Command].AddSystem(commands);
            // Same order as GameBootstrap.
            _world.Phases[World.EWorldPhase.EventProcessing].AddSystem(resolution);
            _world.Phases[World.EWorldPhase.EventProcessing].AddSystem(pathFinding);
            _world.Phases[World.EWorldPhase.EventProcessing].AddSystem(pathFollowing);

            _unit = AddUnit(Vector3.zero);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject gameObject in _objects)
            {
                Object.DestroyImmediate(gameObject);
            }
            _objects.Clear();
            _units.Clear();
        }

        // --- Taking an order ---

        [Test]
        public void R1_ChangingTheSelectionAfterTheClick_DoesNotChangeWhoGetsTheOrder()
        {
            List<EntityID> selection = new() { _unit };
            MoveCommand command = new(selection, X);

            selection.Clear();

            Assert.That(command.TargetEntityIDs, Is.EquivalentTo(new[] { _unit }));
        }

        [Test]
        public void R2_MixedSelection_UnitTakesTheOrderAndBuildingIgnoresIt()
        {
            EntityID building = AddBuilding();

            Order(X, _unit, building);
            Frame();

            AssertHasNoOrder(building);
            Assert.That(_pathFinder.Submitted.Count, Is.EqualTo(1));
            Assert.That(Has<PathFindingRequest>(_unit), Is.True);
        }

        [Test]
        public void R2_OnlyABuildingSelected_NothingHappensAndNoError()
        {
            EntityID building = AddBuilding();

            Order(X, building);
            Assert.DoesNotThrow(Frame);

            AssertHasNoOrder(building);
            Assert.That(_pathFinder.Submitted, Is.Empty);
        }

        [Test]
        public void R2_GroupOrder_EachUnitGetsItsOwnOrder()
        {
            EntityID other = AddUnit(new Vector3(0f, -1f, 0f));

            Order(X, _unit, other);
            Frame();

            Assert.That(_pathFinder.Live.Count(), Is.EqualTo(2));
            Assert.That(Has<PathFindingRequest>(_unit) && Has<PathFindingRequest>(other), Is.True);
        }

        [Test]
        public void R3_TwoOrdersInOneFrame_TheLastOneCounts()
        {
            Order(X, _unit);
            Order(Y, _unit);
            Frame();

            Assert.That(_pathFinder.Live.Select(query => query.EndPosition), Is.EqualTo(new[] { Y }));
            AnswerLatest();
            float furthestTowardX = RunTracking(3f, () => Position(_unit).x);

            AssertAtRest(_unit, Y);
            Assert.That(furthestTowardX, Is.LessThan(0.05f), "walked toward the replaced order");
        }

        // --- Replacing and waiting ---

        [Test]
        public void R4_R5_NewOrderWhileWalking_UnitStopsAtOnceAndWaitsStopped()
        {
            WalkTowardX();

            Order(Y, _unit);
            Frame();

            Assert.That(Has<MovementTargetComponent>(_unit), Is.False, "kept the old movement target");
            Assert.That(Has<PathComponent>(_unit), Is.False, "kept the old path");
            Assert.That(Has<PathFindingRequest>(_unit), Is.True);
            Assert.That(Velocity(_unit), Is.EqualTo(Vector3.zero));

            Vector3 waitingAt = Position(_unit);
            Run(0.5f);
            Assert.That(Vector2.Distance(Position(_unit), waitingAt), Is.LessThan(0.001f), "moved while waiting");
        }

        [TestCase(false, TestName = "R4_NewOrderReplacesAWaitingOrder_WhileItsSearchIsQueued")]
        [TestCase(true, TestName = "R4_NewOrderReplacesAWaitingOrder_WhenItsSearchFinishedButWasNotRead")]
        public void R4_NewOrderReplacesAWaitingOrder(bool earlierSearchFinished)
        {
            Order(X, _unit);
            Frame();
            PathQuery toX = _pathFinder.Latest;
            if (earlierSearchFinished)
            {
                _pathFinder.AnswerStraight(toX);
            }

            Order(Y, _unit);
            Assert.DoesNotThrow(Frame);

            Assert.That(_pathFinder.Cancelled, Does.Contain(toX.requestId));
            AnswerLatest();
            float furthestTowardX = RunTracking(3f, () => Position(_unit).x);
            AssertAtRest(_unit, Y);
            Assert.That(furthestTowardX, Is.LessThan(0.05f), "used the replaced order's path");
        }

        // A found path starts walking only on the next frame; an order in between must still replace it,
        // even when the new search fails at once and leaves no request behind.
        [TestCase(false, TestName = "R4_NewOrderAfterThePathWasFoundButBeforeTheWalkStarted_OldPathIsNeverUsed")]
        [TestCase(true, TestName = "R4_R7_UnreachableOrderAfterThePathWasFoundButBeforeTheWalkStarted_UnitStaysStopped")]
        public void R4_NewOrderAfterThePathWasFound(bool newOrderUnreachableAtOnce)
        {
            Order(X, _unit);
            Frame();
            AnswerLatest();
            Frame();

            Order(Y, _unit);
            if (newOrderUnreachableAtOnce)
            {
                _pathFinder.AnswerNextUnreachableOnSubmit();
            }
            Frame();
            if (!newOrderUnreachableAtOnce)
            {
                AnswerLatest();
            }
            float furthestTowardX = RunTracking(3f, () => Position(_unit).x);

            Assert.That(furthestTowardX, Is.LessThan(0.05f), "used the replaced order's path");
            AssertAtRest(_unit, newOrderUnreachableAtOnce ? Vector3.zero : Y);
        }

        // The old path can end while the new search is still pending; the new order must survive that.
        [Test]
        public void R4_NewOrderNearTheEndOfThePath_IsNotLost()
        {
            Order(X, _unit);
            Frame();
            AnswerLatest();
            Run(0.9f);

            Order(Y, _unit);
            Frame();
            Run(1f);
            AnswerLatest();
            Run(3f);

            AssertAtRest(_unit, Y);
        }

        [Test]
        public void R6_PathFound_UnitWalksToTheDestinationAndStops()
        {
            Order(X, _unit);
            Frame();
            AnswerLatest();
            Run(3f);

            AssertAtRest(_unit, X);
        }

        [Test]
        public void R7_UnreachableOrderWhileWalking_UnitStopsAndDoesNotGoOn()
        {
            WalkTowardX();

            Order(Y, _unit);
            Frame();
            _pathFinder.AnswerUnreachable(_pathFinder.Latest);
            Frame();
            Vector3 stoppedAt = Position(_unit);
            Run(2f);

            AssertHasNoOrder(_unit);
            Assert.That(Velocity(_unit), Is.EqualTo(Vector3.zero));
            Assert.That(Vector2.Distance(Position(_unit), stoppedAt), Is.LessThan(0.001f), "drifted");
        }

        [Test]
        public void R7_UnreachableOrderWhenStopped_UnitStaysStopped()
        {
            Order(X, _unit);
            Frame();
            _pathFinder.AnswerUnreachable(_pathFinder.Latest);
            Run(1f);

            AssertHasNoOrder(_unit);
            Assert.That(Position(_unit), Is.EqualTo(Vector3.zero));
        }

        [TestCase(true, TestName = "R8_EmptyPath_CountsAsUnreachable")]
        [TestCase(false, TestName = "R8_MissingPath_CountsAsUnreachable")]
        public void R8_InvalidPath_CountsAsUnreachable(bool empty)
        {
            Order(X, _unit);
            Frame();
            _pathFinder.Answer(_pathFinder.Latest, PathRequestStatus.Completed, empty ? new Vector3[0] : null);

            Assert.DoesNotThrow(() => Run(0.5f));
            AssertHasNoOrder(_unit);
            Assert.That(Position(_unit), Is.EqualTo(Vector3.zero));
        }

        [TestCase(NavMeshPathStatus.PathPartial)]
        [TestCase(NavMeshPathStatus.PathInvalid)]
        public void R8_PartialOrInvalidNavMeshPath_IsUnreachable(NavMeshPathStatus status)
        {
            Assert.That(DefaultPathFinder.ToPathResult(status, new[] { Vector3.zero, X }), Is.Null);
        }

        [Test]
        public void R8_CompleteNavMeshPathWithNoPoints_IsUnreachable()
        {
            Assert.That(DefaultPathFinder.ToPathResult(NavMeshPathStatus.PathComplete, new Vector3[0]), Is.Null);
        }

        [Test]
        public void R6_CompleteNavMeshPath_IsTheResult()
        {
            Vector3[] corners = { Vector3.zero, X };

            Assert.That(DefaultPathFinder.ToPathResult(NavMeshPathStatus.PathComplete, corners), Is.EqualTo(corners));
        }

        [Test]
        public void R4_CancellingAQueuedSearchOnTheRealPathFinder_DoesNotThrow()
        {
            GameObject host = Track(new GameObject("path finder"));
            DefaultPathFinder finder = host.AddComponent<DefaultPathFinder>();
            RequestId id = RequestIdGenerator.GenerateID();
            finder.submitPathQuery(new PathQuery(Vector3.zero, X, id));

            Assert.DoesNotThrow(() => finder.cancelPathQuery(id));
            Assert.That(finder.TryGetPathResult(id, out _), Is.EqualTo(PathRequestStatus.Pending));
            Assert.DoesNotThrow(() => finder.cancelPathQuery(id), "cancelling twice");
        }

        // --- Walking and arriving ---

        [Test]
        public void R11_AlreadyWithinTheArrivalRadius_StopsAtOnce()
        {
            Vector3 close = new(ArrivalRadius / 2f, 0f, 0f);

            Order(close, _unit);
            Frame();
            AnswerLatest();
            Frame();
            Frame();

            AssertHasNoOrder(_unit);
            Assert.That(Velocity(_unit), Is.EqualTo(Vector3.zero));
            Frame();
            Assert.That(Position(_unit), Is.EqualTo(Vector3.zero), "moved before stopping");
        }

        // --- Removal ---

        [Test]
        public void R13_UnitRemovedWhileWaiting_SearchIsCancelledAndALateResultIsIgnored()
        {
            Order(X, _unit);
            Frame();
            PathQuery query = _pathFinder.Latest;

            Remove(_unit);

            Assert.That(_pathFinder.Cancelled, Does.Contain(query.requestId));
            _pathFinder.AnswerEvenIfCancelled(query);
            Assert.DoesNotThrow(() => Run(0.2f));
        }

        [Test]
        public void R13_UnitRemovedAfterItsPathWasFound_NoError()
        {
            Order(X, _unit);
            Frame();
            AnswerLatest();
            Frame();

            Remove(_unit);

            Assert.DoesNotThrow(() => Run(0.2f));
        }

        [Test]
        public void R13_UnitRemovedWhileWalking_NoError()
        {
            WalkTowardX();

            Remove(_unit);

            Assert.DoesNotThrow(() => Run(0.2f));
        }

        [Test]
        public void R13_INV5_OrderForARemovedUnit_IsIgnoredWithoutError()
        {
            EntityID removed = _unit;
            Remove(removed);

            Order(X, removed);

            Assert.DoesNotThrow(Frame);
            Assert.That(_pathFinder.Submitted, Is.Empty);
        }

        // --- Helpers ---

        private EntityID AddUnit(Vector3 position)
        {
            GameObject gameObject = Track(new GameObject("unit"));
            gameObject.transform.position = position;
            EntityID entity = _world.RegisterEntity(gameObject);
            _world.AddComponentToEntity(entity, new MovementComponent(Speed, ArrivalRadius));
            _units.Add(entity);
            return entity;
        }

        private EntityID AddBuilding() => _world.RegisterEntity(Track(new GameObject("building")));

        private GameObject Track(GameObject gameObject)
        {
            _objects.Add(gameObject);
            return gameObject;
        }

        private void Remove(EntityID entity)
        {
            _world.UnregisterEntity(entity);
            _units.Remove(entity);
        }

        private void Order(Vector3 destination, params EntityID[] entities) =>
            _world.Commands.AddCommand(new MoveCommand(new List<EntityID>(entities), destination));

        private void AnswerLatest() => _pathFinder.AnswerStraight(_pathFinder.Latest);

        private void WalkTowardX()
        {
            Order(X, _unit);
            Frame();
            AnswerLatest();
            Run(0.3f);
            Assert.That(IsWalking(_unit), Is.True, "setup: unit should be walking");
        }

        // Stands in for physics: moves each unit by its velocity on fixed steps, then runs one frame.
        private void Frame()
        {
            _physicsClock += FrameTime;
            while (_physicsClock >= PhysicsStep)
            {
                _physicsClock -= PhysicsStep;
                foreach (EntityID unit in _units)
                {
                    _world.GetEntityObject(unit, out GameObject gameObject);
                    gameObject.transform.position += (Vector3)((Vector2)Velocity(unit) * PhysicsStep);
                }
            }
            _world.Update(FrameTime);
            AssertInvariants();
        }

        private void Run(float seconds)
        {
            for (float time = 0f; time < seconds; time += FrameTime)
            {
                Frame();
            }
        }

        private float RunTracking(float seconds, System.Func<float> measure)
        {
            float max = float.MinValue;
            for (float time = 0f; time < seconds; time += FrameTime)
            {
                Frame();
                max = Mathf.Max(max, measure());
            }
            return max;
        }

        private void AssertInvariants()
        {
            foreach (EntityID unit in _units)
            {
                bool target = Has<MovementTargetComponent>(unit);
                bool path = Has<PathComponent>(unit);
                bool request = Has<PathFindingRequest>(unit);
                bool allowed = (!target && !path) || (target && path && !request);
                Assert.That(allowed, Is.True,
                    $"INV-2: movement target {target}, path {path}, path request {request} is not an allowed combination");
                if (!(target && path))
                {
                    Assert.That(Velocity(unit), Is.EqualTo(Vector3.zero), "INV-1: a unit that is not walking must be stopped");
                }
            }
        }

        private void AssertHasNoOrder(EntityID entity)
        {
            Assert.That(Has<MovementTargetComponent>(entity), Is.False, "has a movement target");
            Assert.That(Has<PathComponent>(entity), Is.False, "has a path");
            Assert.That(Has<PathFindingRequest>(entity), Is.False, "has a path request");
        }

        private void AssertAtRest(EntityID unit, Vector3 destination)
        {
            AssertHasNoOrder(unit);
            Assert.That(Velocity(unit), Is.EqualTo(Vector3.zero));
            Assert.That(Vector2.Distance(Position(unit), destination), Is.LessThan(ArrivalRadius));
        }

        private bool IsWalking(EntityID unit) => Has<MovementTargetComponent>(unit) && Has<PathComponent>(unit);

        private bool Has<T>(EntityID entity) where T : IComponent => _world.TryGetComponentFromEntity(entity, out T _);

        private Vector3 Velocity(EntityID unit) => _world.GetComponentFromEntity<MovementComponent>(unit).CurrSpeed;

        private Vector3 Position(EntityID entity)
        {
            _world.GetEntityObject(entity, out GameObject gameObject);
            return gameObject.transform.position;
        }
    }
}
