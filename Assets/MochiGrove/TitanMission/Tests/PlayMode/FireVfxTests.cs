#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using MochiGrove.Environment.Integration;
using MochiGrove.Environment.Runtime;
using MochiGrove.Gameplay.Runtime.WorldObjects;
using MochiGrove.PlayerFoundation.Contracts;
using MochiGrove.TitanMission.Integration;
using MochiGrove.Vfx.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace MochiGrove.TitanMission.Tests.PlayMode
{
    public sealed class FireVfxTests
    {
        private TitanMissionHost host;
        private EnvironmentWorldHost environment;
        private float originalScale;

        [UnitySetUp]
        public IEnumerator Load()
        {
            originalScale = Time.timeScale;
            Time.timeScale = 0;
            yield return FeatureLab.Load(FeatureLabScenes.Path(2));
            host = Object.FindAnyObjectByType<TitanMissionHost>();
            float deadline = Time.realtimeSinceStartup + 25;
            while (!host.ShellReady && host.ShellLoadingError == null && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(host.ShellReady, Is.True, host.ShellLoadingError);
            environment = Object.FindAnyObjectByType<EnvironmentWorldHost>();
        }

        [Test]
        public void RegisteredFireHasOneViewSizedByIntensity()
        {
            var point = new Vector3(0, .3f, -3);
            using var source = Register(point, 1.6f, 1);
            Present();
            var flame = FiresAt(point).Single();
            Assert.That(flame.Intensity, Is.EqualTo(1.6f));
            EnvironmentWorldHost.SetFireFuel(source, .1f);
            Present();
            Assert.That(FiresAt(point).Single(), Is.SameAs(flame));
            Assert.That(flame.Intensity, Is.LessThan(1.6f));
            var ring = flame.GetComponentsInChildren<Renderer>(true)
                .Single(renderer => renderer.name == "Warmth onset and boundary");
            Assert.That(ring.enabled, Is.False);
        }

        [Test]
        public void ClosedFireDissolvesAndReusesTheInstance()
        {
            var point = new Vector3(0, .3f, -3);
            using (Register(point, .9f, 1))
            {
                Present();
                Assert.That(FiresAt(point).Length, Is.EqualTo(1));
            }
            var original = FiresAt(point).Single();
            Present();
            Assert.That(original.PointLightActive, Is.False, "The extinguished fire may leave a tail but releases its light.");
            for (int tick = 0; tick < 50; tick++) Present();
            Assert.That(FiresAt(point), Is.Empty);
            using var next = Register(point, .9f, 2);
            Present();
            Assert.That(FiresAt(point).Single(), Is.SameAs(original));
        }

        [Test]
        public void ManyRegisteredFiresRespectTheVisibleDetailAndLightCaps()
        {
            var leases = new List<IThermalInfluence>();
            var camera = host.View.Camera.transform;
            camera.position = new Vector3(0, 3, -3);
            try
            {
                for (int i = 0; i < 80; i++)
                    leases.Add(Register(new Vector3((i % 10 - 5) * .27f, .3f, -3 - i / 10 * .27f), .85f, i + 1));
                Present();
                var active = Object.FindObjectsByType<VxaPhenomenon>().Where(effect => effect.name == "Fire(Clone)").ToArray();
                Assert.That(active.Length, Is.EqualTo(FireVfxPresenter.VisibleLimit));
                Assert.That(active.Count(effect => !effect.IsFar), Is.EqualTo(FireVfxPresenter.DetailLimit));
                Assert.That(active.Count(effect => effect.PointLightActive), Is.EqualTo(FireVfxPresenter.LightLimit));
            }
            finally
            {
                foreach (var lease in leases) lease.Dispose();
            }
        }

        [Test]
        public void WaterMakesOneSteamBurstWhenItExtinguishesABurningProp()
        {
            var pine = Object.FindObjectsByType<ReactiveMatter>().Single(matter => matter.name == "Pine");
            environment.ActivateMatter(pine.VolumeCollider.bounds);
            typeof(ReactiveMatter).GetProperty(nameof(pine.CurrentState)).SetValue(pine, MatterState.Burning);
            typeof(ReactiveMatter).GetProperty(nameof(pine.RemainingBurnSeconds)).SetValue(pine, pine.Profile.BurnSeconds);
            host.AdvanceSimulation(.4);
            Assert.That(pine.IsBurning, Is.True);
            var point = pine.VolumeCollider.ClosestPoint(pine.transform.position + Vector3.back * 2 + Vector3.up);
            Assert.That(host.ActivateHotbar(7), Is.EqualTo(PlayerCommandResult.Ok));
            Assert.That(host.CurrentElement.Id, Is.EqualTo("water"));
            var context = new WorldInfluenceContext(environment, 0, new Bounds(point, Vector3.one * 2),
                host.Actor.ActorId, 1, 0, 1);
            using var water = host.CurrentElement.Influences[0].Open(context);
            Assert.That(water.Contact(pine.VolumeCollider, point, Vector3.back, point), Is.True);
            water.Contact(pine.VolumeCollider, point, Vector3.back, point);
            Assert.That(pine.IsBurning, Is.False);
            Present();
            Assert.That(Object.FindObjectsByType<VxaPhenomenon>().Count(effect => effect.name == "Steam(Clone)"), Is.EqualTo(1));
        }

        private IThermalInfluence Register(Vector3 point, float intensity, int sequence)
        {
            var profile = new ThermalSourceSnapshot(44000, 1).WithFire(intensity);
            var id = new SourceIdentity(Guid.Parse("4ba670b6-4ac1-413d-8926-91d6fe072f7c"), sequence);
            Assert.That(environment.Influences.TryOpen(id, profile, new Bounds(point, Vector3.one * 2), out var lease),
                Is.EqualTo(ThermalFailure.None));
            Assert.That(lease.Apply(new SweptInfluenceInterval(point, point, .15f)), Is.EqualTo(ThermalFailure.None));
            return lease;
        }

        private void Present() => host.Sandbox.PresentFire(host.View.Camera, .1f);

        private static VxaPhenomenon[] FiresAt(Vector3 point) => Object.FindObjectsByType<VxaPhenomenon>()
            .Where(effect => effect.name == "Fire(Clone)" && (effect.transform.position - point).sqrMagnitude < .0001f).ToArray();

        [UnityTearDown]
        public IEnumerator Unload()
        {
            try
            {
                if (host) yield return host.CloseForShell();
                var lab = SceneManager.GetActiveScene();
                SceneManager.SetActiveScene(SceneManager.CreateScene("After fire VFX tests"));
                yield return SceneManager.UnloadSceneAsync(lab);
            }
            finally { Time.timeScale = originalScale; }
        }
    }
}
#endif
