using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using MochiGrove.Gameplay.Runtime.Timing;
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
        private float originalScale;
        private bool manualClock;
        private readonly List<(double time, string source, string outcome)> events = new();
        internal TitanMissionHost Host { get; private set; }
        internal MissionSession Mission => Host.Session;
        internal SandboxState Egg => Mission.Data.sandbox;
        internal string CheckpointPath => Path.Combine(slot, "mission.json");
        internal Action<TitanMissionHost> ConfigureHost { get; set; }

        internal IEnumerator Load(bool manual = false)
        {
            manualClock = manual;
            if (manual)
            {
                originalScale = Time.timeScale;
                Time.timeScale = 0;
            }
            slot = Path.Combine(Path.GetTempPath(), "HeoDaDen-scenario-" + Guid.NewGuid().ToString("N"));
            yield return LoadScene(requireCheckpoint: false);
        }

        internal IEnumerator Reload()
        {
            Assert.That(Host.SaveFromShell(), Is.True);
            yield return ReloadCheckpoint();
        }

        internal IEnumerator ReloadCheckpoint()
        {
            yield return Host.CloseForShell();
            yield return LoadScene(requireCheckpoint: true);
        }

        private IEnumerator LoadScene(bool requireCheckpoint)
        {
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

            void ConfigureSlot(Scene loaded, LoadSceneMode mode)
            {
                if (loaded.name != "TheBlueSandbox") return;
                scene = loaded;
                Host = loaded.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<TitanMissionHost>()).Single();
                Host.ConfigureShell(slot, requireCheckpoint, null, null, null);
                ConfigureHost?.Invoke(Host);
            }
        }

        internal IEnumerator Unload()
        {
            try
            {
                if (scene.IsValid() && scene.isLoaded)
                {
                    if (Host && Host.Ready) yield return Host.CloseForShell();
                    if (SceneManager.sceneCount == 1) SceneManager.CreateScene("After Sandbox Scenario");
                    yield return SceneManager.UnloadSceneAsync(scene);
                }
                if (slot != null && Directory.Exists(slot)) Directory.Delete(slot, true);
            }
            finally
            {
                if (manualClock) Time.timeScale = originalScale;
            }
        }

        internal void Advance(double seconds) => Host.AdvanceSimulation(seconds);

        internal void Record(string source, string outcome) => Record(Mission.Data.clock, source, outcome);

        private void Record(double time, string source, string outcome)
        {
            if (time >= 0) events.Add((time, source, outcome));
        }

        internal void RecordWitnesses()
        {
            foreach (var fact in Mission.Data.witnesses)
            {
                Record(fact.seenAt, fact.id, "seen");
                Record(fact.escapedAt, fact.id, "escaped");
                Record(fact.arrivedAt, fact.id, "arrived");
                Record(fact.reportedAt, fact.id, "reported");
                Record(fact.diedAt, fact.id, "died");
                Record(fact.bodyFoundAt, fact.bodyFoundBy, "found " + fact.id);
            }
            Record(Mission.Data.publicAt, Mission.Data.publicSource, "public " + Mission.Data.publicCause);
            Record(Mission.Data.searchAt, Mission.Data.searchSource, "search " + Mission.Data.searchCause);
            Record(Mission.Data.recordedAt, "mission", "recorded");
        }

        internal void AssertTrace(string scenario, params string[] expected)
        {
            var lines = events.OrderBy(entry => entry.time).Select(entry =>
                FormattableString.Invariant($"{Math.Round(entry.time * SimulationClock.TicksPerSecond)} {entry.source} {entry.outcome}"))
                .ToArray();
            var capture = $"[v004 baseline] {scenario}\n" + string.Join("\n", lines);
            Debug.Log(capture);
            Assert.That(lines, Is.EqualTo(expected), capture);
        }

        internal void ToggleBackpack()
        {
            // Invoke the same command as the B binding without depending on the input update or device.
            typeof(TitanMissionHost).GetMethod("ToggleBackpack", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(Host, null);
        }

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

        internal MissionWitnessView ApproachWitness(string id)
        {
            var route = Mission.Tuning.witnesses.Single(candidate => candidate.id == id);
            Advance(route.departure + route.transit + .1);
            var witness = Witness(id);
            Assert.That(witness.Presence, Is.True, $"Witness {id} is outside the loaded field.");
            Vector3 forward = Vector3.ProjectOnPlane(witness.transform.forward, Vector3.up).normalized;
            PlacePlayer(witness.transform.position + forward * 1.9f);
            return witness;
        }
    }
}
