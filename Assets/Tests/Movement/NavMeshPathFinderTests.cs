using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace Game.Tests.Movement
{
    // NavMesh agents only join a NavMesh in Play mode, so these tests enter it to search a real one.
    public class NavMeshPathFinderTests
    {
        private const string PathFinderPrefab = "Assets/Prefab/DefaultPathFinder.prefab";
        private const int Walkable = 0;
        private const int NotWalkable = 1;
        private const int MaxFramesToAnswer = 60;

        private static readonly Vector3 ObstacleCentre = new(5f, 0f, 0f);
        private static readonly Vector3 OpenGround = new(-3f, 0f, 0f);

        private NavMeshDataInstance _navMesh;
        private PathRequestStatus _status;
        private Vector3[] _path;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            _navMesh.Remove();
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator R7_DestinationInsideAnObstacle_IsUnreachable()
        {
            yield return new EnterPlayMode();
            _navMesh = GroundWithAnObstacle();
            DefaultPathFinder finder =
                Object.Instantiate(AssetDatabase.LoadAssetAtPath<DefaultPathFinder>(PathFinderPrefab));

            yield return Search(finder, OpenGround);
            Assert.That(_status, Is.EqualTo(PathRequestStatus.Completed), "open ground must be reachable");

            yield return Search(finder, ObstacleCentre);
            Assert.That(_status, Is.EqualTo(PathRequestStatus.Unreachable));
            Assert.That(_path, Is.Null);
        }

        private IEnumerator Search(DefaultPathFinder finder, Vector3 destination)
        {
            RequestId id = RequestIdGenerator.GenerateID();
            finder.submitPathQuery(new PathQuery(Vector3.zero, destination, id));
            _status = PathRequestStatus.Pending;
            for (int frame = 0; frame < MaxFramesToAnswer && _status == PathRequestStatus.Pending; frame++)
            {
                yield return null;
                _status = finder.TryGetPathResult(id, out _path);
            }
        }

        private static NavMeshDataInstance GroundWithAnObstacle()
        {
            List<NavMeshBuildSource> sources = new()
            {
                new NavMeshBuildSource
                {
                    shape = NavMeshBuildSourceShape.Box,
                    size = new Vector3(20f, 20f, 0.1f),
                    transform = Matrix4x4.identity,
                    area = Walkable,
                },
                new NavMeshBuildSource
                {
                    shape = NavMeshBuildSourceShape.ModifierBox,
                    size = new Vector3(6f, 6f, 6f),
                    transform = Matrix4x4.Translate(ObstacleCentre),
                    area = NotWalkable,
                },
            };
            // The NavMesh is built on the x/y plane, as the game's 2D NavMesh is.
            return NavMesh.AddNavMeshData(NavMeshBuilder.BuildNavMeshData(
                NavMesh.GetSettingsByID(0), sources, new Bounds(Vector3.zero, Vector3.one * 50f),
                Vector3.zero, Quaternion.Euler(-90f, 0f, 0f)));
        }
    }
}
