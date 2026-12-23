using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.Architecture
{
    public class PathFinderRouteTests
    {
        private sealed class FakePathFinder : IPathFinder
        {
            public List<RequestId> Submitted { get; } = new();
            public List<RequestId> Cancelled { get; } = new();

            public void submitPathQuery(PathQuery request) => Submitted.Add(request.requestId);

            public PathRequestStatus TryGetPathResult(RequestId requestId, out Vector3[] pathResult)
            {
                pathResult = null;
                return PathRequestStatus.Pending;
            }

            public void cancelPathQuery(RequestId requestId) => Cancelled.Add(requestId);
        }

        private World _world;
        private GameObject _unit;

        [SetUp]
        public void SetUp()
        {
            _world = new World();
            _world.Initialize();
            _unit = new GameObject("unit");
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_unit);

        [Test]
        public void ADR005_MoveOrders_SubmitAndCancelThroughInjectedPathFinder()
        {
            FakePathFinder pathFinder = new();
            PathFindingSystem pathFinding = new(pathFinder);
            MovementResolutionSystem walker = new();
            MovementCommandProcessingSystem system = new(pathFinding, walker);
            pathFinding.Initialize(_world);
            walker.Initialize(_world);
            system.Initialize(_world);
            _world.Phases[World.EWorldPhase.Command].AddSystem(system);
            EntityID unit = _world.RegisterEntity(_unit);
            // Only entities that can move take move orders (SPEC-unit-movement R-2).
            _world.AddComponentToEntity(unit, new MovementComponent(3f, 0.1f));

            _world.Commands.AddCommand(new MoveCommand(new List<EntityID> { unit }, new Vector3(3, 0, 0)));
            _world.Update(0.016f);
            _world.Commands.AddCommand(new MoveCommand(new List<EntityID> { unit }, new Vector3(0, 3, 0)));
            _world.Update(0.016f);

            Assert.That(pathFinder.Submitted, Has.Count.EqualTo(2));
            Assert.That(pathFinder.Cancelled, Is.EqualTo(new[] { pathFinder.Submitted[0] }));
        }
    }
}
