using System.Collections;
using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.Gameplay.Runtime.Physics;
using MochiGrove.Gameplay.Runtime.Trajectory;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace MochiGrove.Gameplay.Tests.PlayMode
{
    public sealed class ProjectilePhysicsTests
    {
        private GameObject root;
        private Transform owner;
        private ProjectileLauncher launcher;
        private static readonly Vector3 Site = new Vector3(40000, 5000, 40000);

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            root = new GameObject("ProjectilePhysicsFixture"); root.transform.position = Site;
            owner = Child("Owner"); owner.gameObject.AddComponent<BoxCollider>().size = Vector3.one * 2;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            launcher?.Dispose(); launcher = null;
            if (root != null) Object.Destroy(root);
            yield return null;
        }

        [Test]
        public void ALongStepSweepsEverySegmentAndStopsAtAThinWall()
        {
            var wall = Wall(new Vector3(0, 0, 8));
            UnityEngine.Physics.SyncTransforms();
            var sweep = new TrajectorySweep(new ActorPhysicsQuery(owner, ~0), Path(), 0.12f, 0.02f);
            Assert.That(sweep.Advance(30, out var impact), Is.True);
            Assert.That(impact.Collider, Is.SameAs(wall));
            Assert.That(sweep.Position.z, Is.LessThan(Site.z + 8));
            Assert.That(sweep.Advance(30, out _), Is.False);
        }

        [Test]
        public void MovingObstacleEnteringTheProjectileIsDetectedOnTheNextStep()
        {
            var wall = Wall(new Vector3(5, 0, 4));
            UnityEngine.Physics.SyncTransforms();
            var sweep = new TrajectorySweep(new ActorPhysicsQuery(owner, ~0), Path(), 0.12f, 0.02f);
            Assert.That(sweep.Advance(1, out _), Is.False);
            wall.transform.position = sweep.Position;
            UnityEngine.Physics.SyncTransforms();
            Assert.That(sweep.Advance(1, out var impact), Is.True);
            Assert.That(impact.Collider, Is.SameAs(wall));
        }

        [Test]
        public void DenseGeometryOverflowStillSelectsTheNearestNonOwnerCollider()
        {
            Collider first = null;
            for (int i = 0; i < 70; ++i)
            {
                var wall = Wall(new Vector3(0, 0, 2 + i * 0.25f));
                if (i == 0) first = wall;
            }
            UnityEngine.Physics.SyncTransforms();
            Assert.That(new ActorPhysicsQuery(owner, ~0).Raycast(new Ray(Site, Vector3.forward), 25, out var hit), Is.True);
            Assert.That(hit.collider, Is.SameAs(first));
        }

        [Test]
        public void TwentyReservationActivationAndCancellationCyclesLeaveNoOwnedFlights()
        {
            var live = Child("Live"); var staging = Child("Staging"); staging.gameObject.SetActive(false);
            var template = Child("VisualTemplate").gameObject; template.SetActive(false);
            launcher = new ProjectileLauncher(owner, live, staging, 1, ~0);
            var settings = new ProjectileSettings("ice", 25, 20, 45, 21, 300, 18, 0.12f, 0.02f, template);
            var path = Path();
            UnityEngine.Physics.SyncTransforms();
            for (int round = 1; round <= 20; ++round)
            {
                Assert.That(launcher.TryPrepare(new ProjectileRequest(1, round, settings, path), out var reserved), Is.EqualTo(AbilityFailure.None));
                launcher.CancelAll();
                Assert.That(reserved.Activate(), Is.False);
                reserved.Dispose();
                Assert.That(launcher.TryPrepare(new ProjectileRequest(1, round + 100, settings, path), out var active), Is.EqualTo(AbilityFailure.None));
                Assert.That(active.Activate(), Is.True);
                active.Dispose();
                Assert.That(launcher.ActiveCount, Is.EqualTo(1));
                launcher.CancelAll();
                Assert.That(launcher.ActiveCount + launcher.ReservedCount, Is.Zero);
            }
        }

        private Transform Child(string name)
        {
            var child = new GameObject(name); child.transform.SetParent(root.transform, false);
            return child.transform;
        }

        private Collider Wall(Vector3 local)
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.transform.SetParent(root.transform, false); cube.transform.localPosition = local;
            cube.transform.localScale = new Vector3(2, 2, 0.02f);
            return cube.GetComponent<Collider>();
        }

        private static TrajectorySnapshot Path()
        {
            var builder = new TrajectoryProcessor();
            Assert.That(builder.Build(new[] { new Vector2(0.4f, 0.5f), new Vector2(0.6f, 0.5f) },
                new CameraSnapshot(Site - Vector3.forward * 3, Quaternion.identity, 60, 1), Site, Site + Vector3.forward * 20,
                new TrajectorySettings(25, 40, 0.2f, 0.75f, 256, 256, 4, 24, 8)), Is.EqualTo(TrajectoryError.None));
            return builder.Freeze();
        }
    }
}
