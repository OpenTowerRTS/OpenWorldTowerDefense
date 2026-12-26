using System;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Game.Tests.Movement
{
    // Spec: SPEC-unit-movement R-9 R-11 R-14
    // Real 2D physics in its own scene, with both clocks driven by hand. Speed and arrival radius match the
    // unit prefab: one physics step at full speed is ten times the arrival radius.
    public class ArrivalTests
    {
        private const float PhysicsStep = 0.02f;
        private const float Speed = 5f;
        private const float ArrivalRadius = 0.01f;
        private const float StepLength = Speed * PhysicsStep;
        private const float Rounding = 0.001f;

        private Scene _scene;
        private World _world;
        private MovementResolutionSystem _resolution;
        private GameObject _unit;
        private Rigidbody2D _body;
        private EntityID _entity;
        private float _physicsClock;

        [SetUp]
        public void SetUp()
        {
            _scene = EditorSceneManager.NewPreviewScene();
            _world = new World();
            _world.Initialize();
            _resolution = new MovementResolutionSystem();
            PathFollowingSystem pathFollowing = new();
            PhysicSyncSystem physicSync = new(() => { });
            _resolution.Initialize(_world);
            pathFollowing.Initialize(_world);
            physicSync.Initialize(_world);
            // Same order as GameBootstrap.
            _world.Phases[World.EWorldPhase.EventProcessing].AddSystem(_resolution);
            _world.Phases[World.EWorldPhase.EventProcessing].AddSystem(pathFollowing);
            _world.Phases[World.EWorldPhase.Simulation].AddSystem(physicSync);
            Debug.unityLogger.logEnabled = false;
        }

        [TearDown]
        public void TearDown()
        {
            Debug.unityLogger.logEnabled = true;
            EditorSceneManager.ClosePreviewScene(_scene);
        }

        [Test]
        public void R4_OrderEndsBetweenTheFrameAndThePhysicsStep_UnitDoesNotMove()
        {
            Walk(Vector2.zero, new Vector2(1f, 0f));
            _world.Update(1f / 60f);
            Physics();
            _world.Update(1f / 60f);
            Vector2 stoppedAt = _body.position;

            _resolution.Stop(_entity);
            Physics();

            Assert.That(stoppedAt.x, Is.GreaterThan(0f), "setup: unit should be walking");
            Assert.That(_body.position, Is.EqualTo(stoppedAt));
        }

        [TestCase(60f)]
        [TestCase(350f)]
        public void R9_UnitKeepsMaximumSpeedUntilItsLastStepToAPoint(float framesPerSecond)
        {
            Vector2 corner = new(2.03f, 0f);
            Vector2 end = new(1f, 0.05f);
            Walk(Vector2.zero, corner, end);
            bool reachedCorner = false;

            RunToArrival(() => 1f / framesPerSecond, afterStep: before =>
            {
                bool isLastStep = Vector2.Distance(before, reachedCorner ? end : corner) <= StepLength;
                if (!isLastStep && before != Vector2.zero)
                {
                    Assert.That(_body.linearVelocity.magnitude, Is.EqualTo(Speed).Within(Rounding), $"slowed down at {before}");
                }
                reachedCorner |= Vector2.Distance(_body.position, corner) < Rounding;
            });

            Assert.That(reachedCorner, Is.True, "cut the corner");
        }

        [TestCase(10f, 90f)]
        [TestCase(30f, 45f)]
        [TestCase(30f, 90f)]
        [TestCase(60f, 90f)]
        [TestCase(60f, 150f)]
        [TestCase(144f, 90f)]
        [TestCase(350f, 90f)]
        public void R9_AtAnyFrameRate_UnitTurnsOnTheCorner(float framesPerSecond, float turnDegrees)
        {
            for (float corner = 1f; corner < 1.2f; corner += 0.0173f)
            {
                AssertTurnsOnTheCorner(new Vector2(corner, 0f), turnDegrees, () => 1f / framesPerSecond);
            }
        }

        [TestCase(0.057f)]
        [TestCase(0.2f)]
        public void R9_OneSlowFrameJustBeforeACorner_UnitTurnsOnTheCorner(float slowFrame)
        {
            Vector2 corner = new(1.55f, 0f);
            for (float slowAt = 0.02f; slowAt < 1.1f; slowAt += 0.037f)
            {
                bool wasSlow = false;
                AssertTurnsOnTheCorner(corner, 90f, () =>
                {
                    bool isSlow = !wasSlow && Vector2.Distance(_body.position, corner) < slowAt;
                    wasSlow |= isSlow;
                    return isSlow ? slowFrame : 1f / 60f;
                });
            }
        }

        [TestCase(30f)]
        [TestCase(60f)]
        [TestCase(144f)]
        [TestCase(350f)]
        [TestCase(1000f)]
        public void R14_AtAnyFrameRate_UnitStopsAtTheEndWithoutPassingIt(float framesPerSecond)
        {
            Arrival worst = new();
            for (float distance = 1f; distance < 1.2f; distance += 0.0073f)
            {
                Walk(Vector2.zero, new Vector2(distance, 0f));
                worst.Add(RunToArrival(() => 1f / framesPerSecond));
            }

            worst.AssertAtTheEnd();
        }

        [TestCase(0.057f)]
        [TestCase(0.2f)]
        public void R14_OneSlowFrameJustBeforeArriving_UnitStopsAtTheEndWithoutPassingIt(float slowFrame)
        {
            Arrival worst = new();
            for (float slowAt = 0.02f; slowAt < 1.1f; slowAt += 0.037f)
            {
                Walk(Vector2.zero, new Vector2(1.55f, 0f));
                bool wasSlow = false;
                worst.Add(RunToArrival(() =>
                {
                    bool isSlow = !wasSlow && DistanceToEnd() < slowAt;
                    wasSlow |= isSlow;
                    return isSlow ? slowFrame : 1f / 60f;
                }));
            }

            worst.AssertAtTheEnd();
        }

        [TestCase(10f, 60f)]
        [TestCase(15f, 60f)]
        [TestCase(15f, 120f)]
        [TestCase(30f, 0f)]
        [TestCase(60f, 0f)]
        [TestCase(350f, 0f)]
        [TestCase(30f, 60f)]
        [TestCase(60f, 60f)]
        [TestCase(350f, 60f)]
        [TestCase(30f, 120f)]
        [TestCase(60f, 120f)]
        [TestCase(350f, 120f)]
        public void R14_CornerJustBeforeTheEnd_UnitStopsAtTheEndWithoutPassingIt(float framesPerSecond, float turnDegrees)
        {
            Vector2 direction = Quaternion.Euler(0f, 0f, turnDegrees) * Vector2.right;
            Arrival worst = new();
            for (float lastSegment = 0.015f; lastSegment < 0.25f; lastSegment += 0.017f)
            {
                for (float corner = 1f; corner < 1.1f; corner += 0.013f)
                {
                    Vector2 cornerPoint = new(corner, 0f);
                    Walk(Vector2.zero, cornerPoint, cornerPoint + (direction * lastSegment));
                    worst.Add(RunToArrival(() => 1f / framesPerSecond));
                }
            }

            worst.AssertAtTheEnd();
        }

        [Test]
        public void R14_UnitPushedAsideWhileWalking_StillStopsAtTheEnd()
        {
            Walk(Vector2.zero, new Vector2(1f, 0f));
            bool pushed = false;

            Arrival arrival = RunToArrival(() => 1f / 60f, afterStep: _ =>
            {
                if (!pushed && _body.position.x > 0.5f)
                {
                    pushed = true;
                    _unit.transform.position += new Vector3(0f, 0.3f, 0f);
                }
            });

            Assert.That(pushed, Is.True);
            arrival.AssertAtTheEnd();
        }

        [Test]
        public void R14_UnitBlockedByAColliderNearTheEnd_WaitsThenStopsAtTheEndOnceFree()
        {
            Walk(Vector2.zero, new Vector2(1f, 0f));
            _unit.AddComponent<CircleCollider2D>().radius = 0.1f;
            GameObject wall = AddObject("wall");
            wall.AddComponent<BoxCollider2D>().size = Vector2.one;
            wall.transform.position = new Vector3(1.4f, 0f, 0f);

            Run(1f);

            Assert.That(IsWalking(), Is.True, $"gave up while blocked at {_body.position}");
            Assert.That(_body.position.x, Is.EqualTo(0.8f).Within(0.03f), "should rest against the wall");
            Object.DestroyImmediate(wall);

            RunToArrival(() => 1f / 60f).AssertAtTheEnd();
        }

        [Test]
        public void R14_PhysicsStepOfZeroLength_LeavesAFiniteVelocity()
        {
            Walk(Vector2.zero, new Vector2(1f, 0f));
            _world.Update(1f / 60f);
            foreach (float x in new[] { 0.5f, 0.99f, 1f })
            {
                _body.position = new Vector2(x, 0f);
                _world.FixedUpdate(0f);

                Assert.That(float.IsFinite(_body.linearVelocity.x) && float.IsFinite(_body.linearVelocity.y), Is.True, $"at {x}: {_body.linearVelocity}");
            }
        }

        // --- Helpers ---

        // On the corner exactly, and walking again on the first physics step after a frame update.
        private void AssertTurnsOnTheCorner(Vector2 corner, float turnDegrees, Func<float> frameTime)
        {
            Vector2 direction = Quaternion.Euler(0f, 0f, turnDegrees) * Vector2.right;
            Vector2 end = corner + direction;
            Walk(Vector2.zero, corner, end);
            bool reachedCorner = false;
            bool isFirstStep = true;

            RunToArrival(() =>
            {
                isFirstStep = true;
                return frameTime();
            }, afterStep: before =>
            {
                bool isOnFirstSegment = Mathf.Abs(_body.position.y) < Rounding;
                Assert.That(reachedCorner || isOnFirstSegment, Is.True, $"turned early, before {corner}");
                Assert.That(isOnFirstSegment && _body.position.x > corner.x + Rounding, Is.False, $"passed {corner}: {_body.position}");
                bool waits = reachedCorner && isFirstStep && Vector2.Distance(before, end) > ArrivalRadius && _body.linearVelocity == Vector2.zero;
                Assert.That(waits, Is.False, $"still waiting at {before} after the frame update");
                reachedCorner |= Vector2.Distance(_body.position, corner) < Rounding;
                isFirstStep = false;
            });

            Assert.That(reachedCorner, Is.True, $"never on {corner}");
        }

        private class Arrival
        {
            private float _furthestPast = float.MinValue;
            private float _furthestFromEnd;

            public void Add(float past, float fromEnd)
            {
                _furthestPast = Mathf.Max(_furthestPast, past);
                _furthestFromEnd = Mathf.Max(_furthestFromEnd, fromEnd);
            }

            public void Add(Arrival other) => Add(other._furthestPast, other._furthestFromEnd);

            public void AssertAtTheEnd()
            {
                string measured = $"past the end {_furthestPast:F4}, stopped {_furthestFromEnd:F4} from it";
                TestContext.WriteLine($"MEASURED {TestContext.CurrentContext.Test.Name}: {measured}");
                Assert.That(_furthestPast, Is.LessThan(Rounding), measured);
                Assert.That(_furthestFromEnd, Is.LessThan(ArrivalRadius + Rounding), measured);
            }
        }

        private GameObject AddObject(string name)
        {
            GameObject gameObject = new(name);
            SceneManager.MoveGameObjectToScene(gameObject, _scene);
            return gameObject;
        }

        private void Walk(params Vector2[] points)
        {
            if (_unit != null)
            {
                _world.UnregisterEntity(_entity);
                Object.DestroyImmediate(_unit);
            }

            _physicsClock = 0f;
            _unit = AddObject("unit");
            _body = _unit.AddComponent<Rigidbody2D>();
            _body.gravityScale = 0f;
            _body.freezeRotation = true;
            _entity = _world.RegisterEntity(_unit);
            _world.AddComponentToEntity(_entity, new MovementComponent(Speed, ArrivalRadius));
            SetPath(points);
        }

        private void SetPath(params Vector2[] points)
        {
            Vector3[] path = Array.ConvertAll(points, point => (Vector3)point);
            _world.AddComponentToEntity(_entity, new MovementTargetComponent(path[^1]));
            _world.AddComponentToEntity(_entity, new PathComponent(path, 0));
        }

        private bool IsWalking() => _world.TryGetComponentFromEntity(_entity, out PathComponent _);

        private float DistanceToEnd()
            => _world.TryGetComponentFromEntity(_entity, out PathComponent path) ? Vector2.Distance(_body.position, path.PathPoints[^1]) : 0f;

        private void Physics()
        {
            _world.FixedUpdate(PhysicsStep);
            _scene.GetPhysicsScene2D().Simulate(PhysicsStep);
        }

        private void Frame(float frameTime, Action<Vector2> afterStep = null)
        {
            _physicsClock += frameTime;
            while (_physicsClock >= PhysicsStep)
            {
                _physicsClock -= PhysicsStep;
                Vector2 before = _body.position;
                Physics();
                afterStep?.Invoke(before);
            }
            _world.Update(frameTime);
        }

        private void Run(float seconds)
        {
            for (float time = 0f; time < seconds; time += 1f / 60f)
            {
                Frame(1f / 60f);
            }
        }

        // Keeps going after the arrival, to catch a unit that still moves once its order has ended.
        private Arrival RunToArrival(Func<float> frameTime, Action<Vector2> afterStep = null)
        {
            _world.TryGetComponentFromEntity(_entity, out PathComponent path);
            Vector2 end = path.PathPoints[^1];
            Vector2 lastSegment = (end - (Vector2)path.PathPoints[^2]).normalized;
            float past = float.MinValue;

            float time = 0f;
            for (float restTime = 0f; time < 5f && restTime < 0.1f;)
            {
                float frame = frameTime();
                Frame(frame, afterStep);
                bool hasPath = _world.TryGetComponentFromEntity(_entity, out PathComponent current);
                if (!hasPath || current.CurrentPathIndex >= path.PathPoints.Length - 1)
                {
                    past = Mathf.Max(past, Vector2.Dot(_body.position - end, lastSegment));
                }
                time += frame;
                restTime = IsWalking() ? 0f : restTime + frame;
            }

            Assert.That(IsWalking(), Is.False, "never arrived");
            Arrival arrival = new();
            arrival.Add(past, Vector2.Distance(_body.position, end));
            return arrival;
        }
    }
}
