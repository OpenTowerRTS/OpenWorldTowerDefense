using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.Movement
{
    // Physics moves a unit only on physics ticks, while movement logic runs every frame. These tests drive
    // both clocks by hand and stand in for physics by moving the transform by velocity * physics step.
    public class PathFollowingFrameRateTests
    {
        private const float PhysicsStep = 0.02f;
        private const float Speed = 3f;
        private static readonly Vector3 Target = new(4f, 0f, 0f);

        private World _world;
        private GameObject _unit;
        private EntityID _entity;

        [SetUp]
        public void SetUp()
        {
            _world = new World();
            _world.Initialize();
            _unit = new GameObject("unit");
            _entity = _world.RegisterEntity(_unit);

            PathFollowingSystem pathFollowing = new();
            pathFollowing.Initialize(_world);
            MovementResolutionSystem movementResolution = new();
            movementResolution.Initialize(_world);
            _world.Phases[World.EWorldPhase.EventProcessing].AddSystem(pathFollowing);
            _world.Phases[World.EWorldPhase.EventProcessing].AddSystem(movementResolution);

            _world.AddComponentToEntity(_entity, new MovementComponent(Speed, 0.1f));
            _world.AddComponentToEntity(_entity, new MovementTargetComponent(Target));
            _world.AddComponentToEntity(_entity, new PathComponent(new[] { Vector3.zero, new Vector3(2f, 0f, 0f), Target }, 0));
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_unit);

        private void Run(float framesPerSecond, float seconds, System.Action afterFrame = null)
        {
            float frameTime = 1f / framesPerSecond;
            float physicsClock = 0f;
            for (float time = 0f; time < seconds; time += frameTime)
            {
                physicsClock += frameTime;
                while (physicsClock >= PhysicsStep)
                {
                    physicsClock -= PhysicsStep;
                    Vector2 velocity = _world.GetComponentFromEntity<MovementComponent>(_entity).CurrSpeed;
                    _unit.transform.position += (Vector3)(velocity * PhysicsStep);
                }
                _world.Update(frameTime);
                afterFrame?.Invoke();
            }
        }

        private void AssertArrivedAndStopped()
        {
            Assert.That(_world.TryGetComponentFromEntity(_entity, out MovementTargetComponent _), Is.False, "still has a movement target");
            Assert.That(Vector3.Distance(_unit.transform.position, Target), Is.LessThan(0.1f));
            Assert.That(_world.GetComponentFromEntity<MovementComponent>(_entity).CurrSpeed, Is.EqualTo(Vector3.zero));
        }

        // A path's first point is the start snapped onto the navigation mesh, so it can sit a little off
        // the unit, even across the direction of travel.
        [TestCase(60f, 0.03f)]
        [TestCase(350f, 0.03f)]
        [TestCase(350f, 0.01f)]
        [TestCase(1000f, 0.03f)]
        public void UnitStartingSlightlyOffThePath_ReachesTargetAndStops(float framesPerSecond, float offset)
        {
            ref PathComponent path = ref _world.GetComponentFromEntity<PathComponent>(_entity);
            path.PathPoints = new[] { new Vector3(0f, offset, 0f), new Vector3(2f, 0f, 0f), Target };

            Run(framesPerSecond, seconds: 4f);

            AssertArrivedAndStopped();
        }

        [TestCase(60f)]
        [TestCase(350f)]
        public void HairpinPath_UnitVisitsTheCornerBeforeTurningBack(float framesPerSecond)
        {
            Vector3 corner = new(2f, 0f, 0f);
            Vector3 end = new(0.5f, 0.3f, 0f);
            ref MovementTargetComponent target = ref _world.GetComponentFromEntity<MovementTargetComponent>(_entity);
            target.TargetPosition = end;
            ref PathComponent path = ref _world.GetComponentFromEntity<PathComponent>(_entity);
            path.PathPoints = new[] { Vector3.zero, corner, end };

            float closestToCorner = float.MaxValue;
            Run(framesPerSecond, seconds: 4f, afterFrame: () =>
                closestToCorner = Mathf.Min(closestToCorner, Vector2.Distance(_unit.transform.position, corner)));

            Assert.That(closestToCorner, Is.LessThan(0.15f), "cut the corner");
            Assert.That(Vector2.Distance(_unit.transform.position, end), Is.LessThan(0.1f));
        }

        // The navigation mesh returns points at a small depth (z) while units sit at z = 0, and 2D physics
        // never moves a unit in z.
        [TestCase(60f)]
        [TestCase(350f)]
        [TestCase(1000f)]
        public void PathPointsAtADifferentDepth_UnitReachesTargetAndStops(float framesPerSecond)
        {
            const float depth = -0.0417f;
            ref PathComponent path = ref _world.GetComponentFromEntity<PathComponent>(_entity);
            path.PathPoints = new[] { new Vector3(0f, 0f, depth), new Vector3(2f, 0f, depth), new Vector3(Target.x, Target.y, depth) };

            Run(framesPerSecond, seconds: 4f);

            AssertArrivedAndStopped();
        }

        [TestCase(30f)]
        [TestCase(60f)]
        [TestCase(144f)]
        [TestCase(350f)]
        [TestCase(1000f)]
        public void UnitReachesTargetAndStops_AtAnyFrameRate(float framesPerSecond)
        {
            Run(framesPerSecond, seconds: 4f);

            AssertArrivedAndStopped();
        }
    }
}
