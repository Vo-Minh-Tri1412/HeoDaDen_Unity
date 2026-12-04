#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using MochiGrove.Environment.Integration;
using MochiGrove.Environment.Runtime;
using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.Gameplay.Runtime.Input;
using MochiGrove.Gameplay.Runtime.WorldObjects;
using MochiGrove.TitanMission.Integration;
using MochiGrove.TitanMission.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace MochiGrove.TitanMission.Tests.PlayMode
{
    public sealed class WindLabTests
    {
        private TitanMissionHost host;
        private FeatureLab lab;
        private EnvironmentWorldHost environment;
        private float originalScale;
        private string captureFolder;
        private int frame;

        [UnityTest]
        public IEnumerator WalksFasterDownwindWithOrWithoutOverlay()
        {
            yield return Open(6);
            lab.SetOverlay(false);
            Vector3 feet = new(-8, .12f, -4);
            foreach (float speed in new[] { 0f, 16f, 24f })
            {
                float downwind = 0;
                for (int sign = 1; sign >= -1; sign -= 2)
                {
                    host.Place(feet);
                    host.SetLabWind(Vector3.forward * speed);
                    var heading = Vector3.forward * sign;
                    for (int i = 0; i < 6; i++)
                    {
                        Walk(heading);
                        host.AdvanceSimulation(.10);
                    }
                    float distance = Mathf.Abs(host.Actor.transform.position.z - feet.z);
                    if (sign > 0) downwind = distance;
                    else if (speed == 0) Assert.That(distance, Is.EqualTo(downwind).Within(.10f));
                    else Assert.That(distance, Is.LessThan(downwind - .08f));
                }
            }

            if (string.IsNullOrEmpty(captureFolder)) yield break;
            lab.SetOverlay(true);
            foreach (float speed in new[] { 0f, 16f, 24f })
            for (int sign = 1; sign >= -1; sign -= 2)
            {
                host.Place(feet);
                host.SetLabWind(Vector3.forward * speed);
                for (int i = 0; i < 8; i++)
                {
                    Walk(Vector3.forward * sign);
                    host.AdvanceSimulation(.085);
                    yield return Capture("walk");
                }
            }
        }

        [UnityTest]
        public IEnumerator ExposedPlayerFallsWhileCrouchedOrShelteredPlayerHolds()
        {
            yield return Open(6);
            Cube("High ledge", new Vector3(-7, 1.5f, -6), new Vector3(8, 3, 4));
            var wall = Cube("Windbreak", new Vector3(-7, 4.35f, -5.3f), new Vector3(4, 2.7f, .3f));
            var stance = typeof(TitanMissionHost).GetField("sneaking",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Vector3 feet = new(-7, 3.12f, -4.4f);
            for (int trial = 0; trial < 3; trial++)
            {
                wall.SetActive(trial == 2);
                host.SetLabWind(Vector3.zero);
                host.Place(feet);
                Physics.SyncTransforms();
                Walk(Vector3.zero);
                host.AdvanceSimulation(.20);
                host.SetLabWind(Vector3.forward * 28);
                for (int i = 0; i < 18; i++)
                {
                    stance.SetValue(host, trial == 1);
                    host.AdvanceSimulation(.09);
                    yield return Capture("edge");
                }
                if (trial == 0) Assert.That(host.Actor.transform.position.y, Is.LessThan(2.5f), "Open edge");
                else Assert.That(host.Actor.transform.position.y, Is.GreaterThan(2.9f), trial == 1 ? "Crouched" : "Sheltered");
            }
        }

        [UnityTest]
        public IEnumerator LooseCrateDriftsWithOverlayOff()
        {
            yield return Open(6);
            lab.SetOverlay(false);
            var crate = Object.FindObjectsByType<MovableWorldObject>().Single();
            Assert.That(crate.TryGetComponent(out Rigidbody body), Is.True);
            Assert.That(body.mass, Is.EqualTo(1.8f));
            var mode = Physics.simulationMode;
            Physics.simulationMode = SimulationMode.Script;
            try
            {
                for (int tick = 0; tick < 30; tick++)
                    Physics.Simulate(1f / 60);
                Vector3 before = body.position;
                host.SetLabWind(Vector3.forward * 16);
                for (int tick = 0; tick < 30; tick++)
                {
                    host.AdvanceSimulation(1d / 60);
                    Physics.Simulate(1f / 60);
                }
                Assert.That(body.position.z, Is.GreaterThan(before.z + .10f));
            }
            finally { Physics.simulationMode = mode; }
        }

        [UnityTest]
        public IEnumerator SameHeatSourceIgnitesDownwindBeforeUpwind()
        {
            yield return Open(2);
            var pine = Object.FindObjectsByType<ReactiveMatter>().Single(matter => matter.name == "Pine");
            var other = Object.FindObjectsByType<ReactiveMatter>().Single(matter => matter.name == "Broadleaf");
            other.Configure(pine.Profile, other.VolumeCollider, other.VisualRoot, other.EffectAnchor);
            var point = new Vector3(-7, .6f, -6);
            pine.transform.position = point - Vector3.up * point.y + Vector3.forward * 1.65f;
            other.transform.position = point - Vector3.up * point.y - Vector3.forward * 1.65f;
            host.Place(new Vector3(-10, .12f, -7));
            Physics.SyncTransforms();
            host.SetLabWind(Vector3.forward * 24);
            using var source = Fire(point, 110);
            for (int i = 0; i < 10; i++)
            {
                host.AdvanceSimulation(.10);
                yield return Capture("fire");
            }
            Assert.That(pine.IsBurning, Is.True, $"Downwind {pine.LastCelsius:F1} C");
            Assert.That(other.IsBurning, Is.False, $"Upwind {other.LastCelsius:F1} C");
        }

        [UnityTest]
        public IEnumerator WindBurstPushesGuardAndDisplacesSmokeThenLetsItReturn()
        {
            yield return Open(1);
            host.AdvanceSimulation(.3);
            var guard = host.Witnesses.First(witness => witness.Presence);
            Vector3 before = guard.transform.position;
            host.Place(before + Vector3.back * 1.15f - Vector3.up * .72f);
            Vector3 point = before + Vector3.back * .45f;
            using var source = Fire(point - Vector3.up * .55f, 20);
            host.AdvanceSimulation(.21);
            var smoke = SmokeNear(point);
            Assert.That(host.RequestBurst("wind"), Is.EqualTo(AbilityFailure.None));
            float maximumDrift = 0, maximumGuardMovement = 0;
            for (int i = 0; i < 10; i++)
            {
                host.AdvanceSimulation(.07);
                maximumDrift = Mathf.Max(maximumDrift, Vector3.Distance(smoke.position, ReadSmoke(smoke.traceId).position));
                maximumGuardMovement = Mathf.Max(maximumGuardMovement, Vector3.Distance(before, guard.transform.position));
                yield return Capture("spell");
            }
            Assert.That(maximumDrift, Is.GreaterThan(1), "Same active smoke trace should move out of the gust area.");
            Assert.That(maximumGuardMovement, Is.GreaterThan(.07f), "Guard must slide through its normal ground movement.");
            host.AdvanceSimulation(.44);
            Assert.That(Vector3.Distance(smoke.position, ReadSmoke(smoke.traceId).position), Is.LessThan(.1f));
        }

        private MissionSignal SmokeNear(Vector3 point) => host.Session.Capture().clues
            .Where(clue => clue.kind == MissionClue.Smoke)
            .OrderBy(clue => (clue.position - point).sqrMagnitude).First();

        private MissionSignal ReadSmoke(string id) => host.Session.Capture().clues.Single(clue => clue.traceId == id);

        private IThermalInfluence Fire(Vector3 point, double temperature)
        {
            var profile = new ThermalSourceSnapshot(44000, 3, peakDeltaCelsius: temperature).WithFire(1.3f);
            var id = new SourceIdentity(Guid.Parse("4801cb53-986d-4da1-8c4c-7a40b19adbce"), 1);
            Assert.That(environment.Influences.TryOpen(id, profile, new Bounds(point, Vector3.one * 6), out var lease),
                Is.EqualTo(ThermalFailure.None));
            Assert.That(lease.Apply(new SweptInfluenceInterval(point, point, .2f)), Is.EqualTo(ThermalFailure.None));
            return lease;
        }

        private static GameObject Cube(string name, Vector3 position, Vector3 size)
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.SetPositionAndRotation(position, Quaternion.identity);
            cube.transform.localScale = size;
            return cube;
        }

        private void Walk(Vector3 heading)
        {
            var forward = Vector3.ProjectOnPlane(host.View.Forward, Vector3.up).normalized;
            var right = Vector3.ProjectOnPlane(host.View.Right, Vector3.up).normalized;
            var move = new Vector2(Vector3.Dot(heading, right), Vector3.Dot(heading, forward));
            host.Actor.ProcessInput(new GameplayInputFrame(move, Vector2.zero, false, false, false, false, false,
                false, false), Time.realtimeSinceStartupAsDouble);
        }

        private IEnumerator Open(int index)
        {
            originalScale = Time.timeScale;
            Time.timeScale = 0;
            captureFolder = System.Environment.GetEnvironmentVariable("MOCHIGROVE_WIND_CAPTURE");
            frame = 0;
            yield return FeatureLab.Load(FeatureLabScenes.Path(index));
            host = Object.FindAnyObjectByType<TitanMissionHost>();
            lab = Object.FindAnyObjectByType<FeatureLab>();
            double deadline = Time.realtimeSinceStartupAsDouble + 25;
            while (!host.ShellReady && host.ShellLoadingError == null && Time.realtimeSinceStartupAsDouble < deadline)
                yield return null;
            Assert.That(host.ShellReady, Is.True, host.ShellLoadingError);
            environment = Object.FindAnyObjectByType<EnvironmentWorldHost>();
        }

        private IEnumerator Capture(string name)
        {
            if (string.IsNullOrEmpty(captureFolder)) yield break;
            yield return new WaitForSecondsRealtime(.16f);
            FeatureLabSmokeTests.CaptureFrame(host.View.Camera, Path.Combine(captureFolder, $"{name}-{frame++:D3}.png"));
        }

        [UnityTearDown]
        public IEnumerator Close()
        {
            try
            {
                if (host) yield return host.CloseForShell();
                var scene = SceneManager.GetActiveScene();
                SceneManager.SetActiveScene(SceneManager.CreateScene("After Wind Lab"));
                yield return SceneManager.UnloadSceneAsync(scene);
            }
            finally { Time.timeScale = originalScale; }
        }
    }
}
#endif
