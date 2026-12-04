#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using MochiGrove.Environment.Integration;
using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.Gameplay.Runtime.Input;
using MochiGrove.PlayerFoundation.Contracts;
using MochiGrove.TitanMission.Integration;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace MochiGrove.TitanMission.Tests.PlayMode
{
    public sealed class FeatureLabHeatTests
    {
        private const string SandboxAssets = "Assets/MochiGrove/TitanMission/Content/Sandbox/";
        private FeatureLab lab;
        private TitanMissionHost host;
        private EnvironmentWorldHost environment;
        private float originalScale;

        [UnitySetUp]
        public IEnumerator OpenHeatLab()
        {
            originalScale = Time.timeScale;
            Time.timeScale = 0;
            yield return FeatureLab.Load(FeatureLabScenes.Path(2));
            host = Object.FindAnyObjectByType<TitanMissionHost>();
            lab = Object.FindAnyObjectByType<FeatureLab>();
            float deadline = Time.realtimeSinceStartup + 25;
            while (!host.ShellReady && host.ShellLoadingError == null && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(host.ShellReady, Is.True, host.ShellLoadingError);
            environment = Object.FindAnyObjectByType<EnvironmentWorldHost>();
        }

        [UnityTest]
        public IEnumerator WalkingIntoCampfireRangeWarmsWithinOneSecondAndTorchIsSmaller()
        {
            var fire = host.Session.Data.sandbox.firePosition;
            Vector3 start = fire - Vector3.forward * 2.8f;
            start.y = .12f;
            host.Place(start);
            host.AdvanceSimulation(.25);
            Assert.That(host.Sandbox.IsWarm, Is.False);
            float before = host.Vitals.Warmth;
            Assert.That(environment.HeatDeltaAt(fire - Vector3.forward * 1.3f),
                Is.GreaterThan(environment.HeatDeltaAt(lab.TorchTip.position - Vector3.forward * 1.3f)));
            Assert.That(environment.HeatDeltaAt(fire - Vector3.forward * 1.8f), Is.GreaterThan(0));
            Assert.That(environment.HeatDeltaAt(lab.TorchTip.position - Vector3.forward * 1.8f), Is.Zero);

            string output = System.Environment.GetEnvironmentVariable("MOCHIGROVE_H1_CAPTURE");
            int capture = 0;
            yield return WalkToward(fire, 1.12f, output, () => capture++);
            Assert.That(host.Sandbox.IsWarm, Is.True);
            Assert.That(host.Vitals.Warmth, Is.GreaterThan(before));
            Vector3 torch = lab.TorchTip.position;
            host.Place(new Vector3(torch.x, .12f, torch.z - 2.3f));
            yield return WalkToward(torch, .7f, output, () => capture++);
            Assert.That(host.Sandbox.IsWarm, Is.True);
            if (string.IsNullOrEmpty(output)) yield break;

            var pine = Object.FindObjectsByType<ReactiveMatter>().Single(m => m.name == "Pine");
            AimAndCast(pine.VolumeCollider.bounds.center, pine.transform.position + Vector3.back * 2.8f);
            for (int frame = 0; frame < 12; frame++)
            {
                host.AdvanceSimulation(.1);
                yield return Capture(output, capture++);
            }
            Assert.That(pine.IsBurning, Is.True);
            yield return WalkToward(pine.transform.position, 1.05f, output, () => capture++);
            Assert.That(host.Sandbox.IsWarm, Is.True);
        }

        [UnityTest]
        public IEnumerator FireSpellIgnitesWoodAndTheBurningWoodAndTreeKeepWarming()
        {
            var wood = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wood.name = "Loose firewood fixture";
            wood.transform.SetPositionAndRotation(new Vector3(3, .28f, -8), Quaternion.identity);
            wood.transform.localScale = new Vector3(.75f, .55f, .55f);
            var woodProfile = AssetDatabase.LoadAssetAtPath<ReactiveMaterialProfile>(SandboxAssets + "Materials/Wood.asset");
            var fuel = wood.AddComponent<ReactiveMatter>();
            fuel.Configure(woodProfile, wood.GetComponent<Collider>(), wood.transform, wood.transform);
            Physics.SyncTransforms();
            AimAndCast(wood.transform.position, wood.transform.position + Vector3.back * 2.8f);
            host.AdvanceSimulation(1.35);
            Assert.That(fuel.IsBurning, Is.True);
            host.Place(new Vector3(wood.transform.position.x, .12f, wood.transform.position.z - .85f));
            host.AdvanceSimulation(.8);
            Assert.That(host.Sandbox.IsWarm, Is.True, "The firewood itself must supply heat after projectile exposure ends.");

            var pine = Object.FindObjectsByType<ReactiveMatter>().Single(m => m.name == "Pine");
            AimAndCast(pine.VolumeCollider.bounds.center, pine.transform.position + Vector3.left * 2.7f);
            host.AdvanceSimulation(1.7);
            Assert.That(pine.IsBurning, Is.True);
            host.Place(new Vector3(pine.transform.position.x - 1.6f, .12f, pine.transform.position.z));
            host.AdvanceSimulation(.7);
            Assert.That(host.Sandbox.IsWarm, Is.True, "A burning tree must keep its own heat source.");
            yield return null;
        }

        [UnityTest]
        public IEnumerator SnowStaysIntactOutsideCampfireAndMeltsBesideIt()
        {
            var snow = Object.FindObjectsByType<ReactiveMatter>().Single(m => m.name == "Snow patch");
            environment.ActivateMatter(snow.VolumeCollider.bounds);
            host.AdvanceSimulation(.6);
            Assert.That(snow.CurrentState, Is.EqualTo(MatterState.Normal), "Ambient snow remains intact.");
            var fire = host.Session.Data.sandbox.firePosition;
            snow.transform.position = new Vector3(fire.x, snow.transform.position.y, fire.z + 1.45f);
            Physics.SyncTransforms();
            host.AdvanceSimulation(1.25);
            Assert.That(snow.CurrentState, Is.EqualTo(MatterState.Melted));
            Assert.That(snow.VolumeCollider.enabled, Is.False);
            Assert.That(snow.GetComponent<Renderer>().enabled, Is.False);
            yield return null;
        }

        [UnityTest]
        public IEnumerator IceBurstFreezesWaterIntoLoadBearingIce()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SandboxAssets + "PlayableIceTile.prefab");
            var tile = Object.Instantiate(prefab, new Vector3(7, .3f, -7), Quaternion.identity)
                .GetComponent<ThermalSupportTile>();
            environment.RegisterPhaseSurface(tile);
            host.Place(new Vector3(7, .12f, -8.3f));
            Physics.SyncTransforms();
            Assert.That(tile.SupportsLoad(.98f), Is.False);
            Assert.That(host.RequestBurst("ice"), Is.EqualTo(AbilityFailure.None));
            host.AdvanceSimulation(.8);
            Assert.That(tile.SupportsLoad(.98f), Is.True);
            yield return null;
        }

        private void AimAndCast(Vector3 target, Vector3 feet)
        {
            feet.y = .13f;
            host.Place(feet);
            host.Actor.RestoreResources(host.Actor.MaximumMana);
            Assert.That(host.ActivateHotbar(2), Is.EqualTo(PlayerCommandResult.Ok));
            Assert.That(host.CurrentElement.Id, Is.EqualTo("fire"));
            var camera = host.View.Camera.transform;
            Vector3 eye = feet + Vector3.up * 1.26f;
            camera.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye));
            int releases = 0;
            void Released(Vector3 _, bool drawn) { if (!drawn) releases++; }
            host.Actor.ProjectileCommitted += Released;
            try
            {
                host.Actor.ProcessInput(new GameplayInputFrame(Vector2.zero, Vector2.zero, true, true, false, false, false,
                    false, false), Time.realtimeSinceStartupAsDouble);
                Assert.That(releases, Is.EqualTo(1));
            }
            finally { host.Actor.ProjectileCommitted -= Released; }
        }

        private IEnumerator WalkToward(Vector3 target, float stopDistance, string output, Func<int> nextCapture)
        {
            for (int i = 0; i < 15; i++)
            {
                Vector3 toward = target - host.Actor.transform.position;
                toward.y = 0;
                Vector3 right = Vector3.ProjectOnPlane(host.View.Right, Vector3.up).normalized;
                Vector3 forward = Vector3.ProjectOnPlane(host.View.Forward, Vector3.up).normalized;
                var move = toward.magnitude <= stopDistance ? Vector2.zero :
                    new Vector2(Vector3.Dot(toward.normalized, right), Vector3.Dot(toward.normalized, forward));
                host.Actor.ProcessInput(new GameplayInputFrame(move, Vector2.zero, false, false, false, false, false,
                    false, false), Time.realtimeSinceStartupAsDouble);
                host.AdvanceSimulation(.08);
                if (!string.IsNullOrEmpty(output)) yield return Capture(output, nextCapture());
            }
        }

        private IEnumerator Capture(string output, int frame)
        {
            yield return new WaitForSecondsRealtime(.08f);
            FeatureLabSmokeTests.CaptureFrame(host.View.Camera, Path.Combine(output, $"heat-{frame:D3}.png"));
        }

        [UnityTearDown]
        public IEnumerator CloseLab()
        {
            try
            {
                if (host) yield return host.CloseForShell();
                var scene = SceneManager.GetActiveScene();
                SceneManager.SetActiveScene(SceneManager.CreateScene("After Heat Lab"));
                yield return SceneManager.UnloadSceneAsync(scene);
            }
            finally { Time.timeScale = originalScale; }
        }
    }
}
#endif
