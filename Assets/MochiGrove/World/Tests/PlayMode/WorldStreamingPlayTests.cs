using System.Collections;
using MochiGrove.World.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MochiGrove.World.Tests.PlayMode
{
    public sealed class WorldStreamingPlayTests
    {
        private const string BootstrapPath = "Assets/MochiGrove/World/Generated/v004/WorldIsland.unity";
        private WorldBootstrap bootstrap;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            var scene = SceneManager.GetSceneByPath(BootstrapPath);
            if (!scene.isLoaded)
            {
#if UNITY_EDITOR
                yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(BootstrapPath, new LoadSceneParameters(LoadSceneMode.Single));
#else
                yield return SceneManager.LoadSceneAsync(BootstrapPath, LoadSceneMode.Single);
#endif
                scene = SceneManager.GetSceneByPath(BootstrapPath);
            }
            foreach (var root in scene.GetRootGameObjects())
            {
                var candidate = root.GetComponent<WorldBootstrap>();
                if (candidate != null) bootstrap = candidate;
            }
            Assert.That(bootstrap, Is.Not.Null);
            float deadline = Time.realtimeSinceStartup + 120;
            while (!bootstrap.Ready || !bootstrap.Streamer.IsSettled)
            {
                Assert.That(bootstrap.Streamer.LastError, Is.Null);
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline));
                yield return null;
            }
            bootstrap.Explorer.ControlsEnabled = false;
            // Batch PlayMode advances simulation without necessarily opening/rendering Game View.
            WorldRenderProbe.RenderAndCheck(bootstrap.Explorer.GetComponentInChildren<Camera>());
            // Asset contract checks must also be backed by a real, initialized render context.
            foreach (var terrain in Terrain.activeTerrains)
            {
                Assert.That(terrain.materialTemplate, Is.Not.Null);
                Assert.That(terrain.materialTemplate.shader.isSupported, Is.True);
                Assert.That(terrain.materialTemplate.GetTag("TerrainCompatible", false, "False"), Is.EqualTo("true").IgnoreCase);
            }
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (bootstrap == null) yield break;
            var streamer = bootstrap.Streamer;
            streamer.enabled = false;
            float deadline = Time.realtimeSinceStartup + 60;
            while (streamer.OutstandingOperations > 0 && Time.realtimeSinceStartup < deadline) yield return null;
            var scene = bootstrap.gameObject.scene;
            var empty = SceneManager.CreateScene("WorldTestCleanup");
            SceneManager.SetActiveScene(empty);
            yield return SceneManager.UnloadSceneAsync(scene);
            bootstrap = null;
        }

        [UnityTest]
        public IEnumerator RegionTravelKeepsCollisionAndLoadHandleBalance()
        {
            foreach (var point in new[] { new Vector3(0, 0, 5200), new Vector3(-5000, 0, 1000), new Vector3(3500, 0, 2500), new Vector3(300, 0, 500) })
            {
                bool arrived = false;
                yield return bootstrap.Streamer.Teleport(bootstrap.Explorer.transform, point, ok => arrived = ok);
                yield return WaitSettled();
                Assert.That(arrived, Is.True);
                Assert.That(bootstrap.Streamer.TryGetGround(bootstrap.Explorer.transform.position, out var hit), Is.True);
                Assert.That(bootstrap.Explorer.transform.position.y, Is.GreaterThan(hit.point.y));
                Assert.That(bootstrap.Streamer.LoadsStarted - bootstrap.Streamer.LoadsReleased, Is.EqualTo(bootstrap.Streamer.ActiveCellCount));
                Assert.That(bootstrap.Streamer.ActiveCellCount, Is.LessThanOrEqualTo(25));
            }
        }

        [UnityTest]
        public IEnumerator DisableDuringAnInFlightLoadReleasesEveryOwnedCell()
        {
            var streamer = bootstrap.Streamer;
            bootstrap.StartCoroutine(streamer.Teleport(bootstrap.Explorer.transform, new Vector3(-5000, 0, 1000)));
            yield return null;
            yield return null;
            streamer.enabled = false;
            float deadline = Time.realtimeSinceStartup + 60;
            while (streamer.OutstandingOperations > 0 && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(streamer.OutstandingOperations, Is.Zero);
            Assert.That(streamer.ActiveCellCount, Is.Zero);
            Assert.That(streamer.LoadsStarted, Is.EqualTo(streamer.LoadsReleased));
            for (int i = 0; i < SceneManager.sceneCount; i++)
                Assert.That(SceneManager.GetSceneAt(i).path.Contains("/Generated/v004/Cells/"), Is.False);
        }

        [UnityTest]
        public IEnumerator CapsuleCrossesCellBorderWithoutFallingThrough()
        {
            bool arrived = false;
            yield return bootstrap.Streamer.Teleport(bootstrap.Explorer.transform, new Vector3(-30, 0, 50), ok => arrived = ok);
            yield return WaitSettled();
            Assert.That(arrived, Is.True);
            var controller = bootstrap.Explorer.GetComponent<CharacterController>();
            controller.enabled = true;
            for (int step = 0; step < 300; step++)
            {
                controller.Move(new Vector3(0.2f, -0.15f, 0));
                yield return new WaitForFixedUpdate();
                Assert.That(bootstrap.Streamer.TryGetGround(controller.transform.position, out var ground), Is.True);
                Assert.That(controller.transform.position.y, Is.GreaterThan(ground.point.y + 0.5f));
            }
            Assert.That(controller.transform.position.x, Is.GreaterThan(20));
        }

        private IEnumerator WaitSettled()
        {
            float deadline = Time.realtimeSinceStartup + 120;
            while (!bootstrap.Streamer.IsSettled)
            {
                Assert.That(bootstrap.Streamer.LastError, Is.Null);
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline));
                yield return null;
            }
        }
    }
}
