using System;
using System.Collections;
using System.IO;
using System.Linq;
using MochiGrove.TitanMission.Integration;
using MochiGrove.TitanMission.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MochiGrove.TitanMission.Tests.PlayMode
{
    internal sealed class SandboxScenarioWorld
    {
        private const string ScenePath = "Assets/MochiGrove/TitanMission/Content/Sandbox/TheBlueSandbox.unity";
        private string slot;
        private Scene scene;
        internal TitanMissionHost Host { get; private set; }
        internal MissionSession Mission => Host.Session;
        internal SandboxState Egg => Mission.Data.sandbox;

        internal IEnumerator Load()
        {
            slot = Path.Combine(Path.GetTempPath(), "HeoDaDen-scenario-" + Guid.NewGuid().ToString("N"));
            SceneManager.sceneLoaded += ConfigureSlot;
            try
            {
#if UNITY_EDITOR
                yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath,
                    new LoadSceneParameters(LoadSceneMode.Single));
#else
                yield return SceneManager.LoadSceneAsync("TheBlueSandbox", LoadSceneMode.Single);
#endif
                Assert.That(Host, Is.Not.Null);
                double deadline = Time.realtimeSinceStartupAsDouble + 180;
                while (!Host.Ready && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
                Assert.That(Host.Ready, Is.True, "Sandbox did not become ready.");
            }
            finally { SceneManager.sceneLoaded -= ConfigureSlot; }
        }

        private void ConfigureSlot(Scene loaded, LoadSceneMode mode)
        {
            if (loaded.name != "TheBlueSandbox") return;
            scene = loaded;
            Host = UnityEngine.Object.FindAnyObjectByType<TitanMissionHost>();
            if (Host) Host.SaveDirectoryOverride = slot;
        }

        internal IEnumerator Unload()
        {
            SceneManager.sceneLoaded -= ConfigureSlot;
            if (scene.IsValid() && scene.isLoaded)
            {
                if (SceneManager.sceneCount == 1) SceneManager.CreateScene("After Sandbox Scenario");
                yield return SceneManager.UnloadSceneAsync(scene);
            }
            if (slot != null && Directory.Exists(slot)) Directory.Delete(slot, true);
        }

        internal void Advance(double seconds) => Host.AdvanceSimulation(seconds);

        internal Vector3 Ground(Vector3 point)
        {
            Assert.That(Host.Field.TrySurface(point, out var hit), Is.True, $"Missing ground at {point}");
            return hit.point;
        }

        internal void PlacePlayer(Vector3 position) => Host.Place(Ground(position) + Vector3.up * .11f);

        internal void PlaceTitan(Vector3 position)
        {
            Vector3 at = Ground(position);
            Mission.SetTitan(at, false);
            Host.TitanTransform.position = at;
        }

        internal void PlaceEgg(Vector3 position)
        {
            Assert.That(Egg.eggOwner, Is.Not.EqualTo(SandboxEggOwner.Player), "Fixture would duplicate a carried egg.");
            Egg.eggOwner = SandboxEggOwner.Ground;
            Egg.eggPosition = Ground(position);
        }

        internal MissionWitnessView Witness(string id) => Host.Witnesses.Single(view => view.Identity == id);
    }
}
