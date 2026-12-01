using System.Collections.Generic;
using MochiGrove.Environment.Integration;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MochiGrove.Environment.Tests.EditMode
{
    public sealed class SurfaceStateFieldTests
    {
        private readonly List<Object> created = new();

        [TearDown]
        public void TearDown()
        {
            for (int i = created.Count - 1; i >= 0; i--)
            {
                if (created[i]) Object.DestroyImmediate(created[i]);
            }
            created.Clear();
        }

        private ReactiveMaterialProfile MakeProfile(bool burn, double igniteC, bool freeze, double freezeC, bool melt, double meltC)
        {
            var profile = ScriptableObject.CreateInstance<ReactiveMaterialProfile>();
            created.Add(profile);
            profile.ConfigureRuntimeDefaults(null, burn, igniteC, 6f, false, null, freeze, freezeC, 2.0, melt, meltC, null);
            return profile;
        }

        [Test]
        public void TracksSnowMeltGrassFrostScorchAndSlidingWindowOrigin()
        {
            var focusGo = new GameObject("Focus");
            created.Add(focusGo);
            focusGo.transform.position = new Vector3(100f, 0f, 100f);

            var snow = MakeProfile(burn: false, igniteC: 999, freeze: true, freezeC: -5, melt: true, meltC: 0.5);
            var grass = MakeProfile(burn: true, igniteC: 52, freeze: true, freezeC: -1, melt: false, meltC: 0);

            using var field = new SurfaceStateField(null, null);
            field.SetFocus(focusGo.transform);
            field.SyncOrigin();

            Vector3 snowPos = new Vector3(102f, 0f, 104f);
            field.ApplyThermalSample(snowPos, snow, 25.0);
            var snowCell = field.SampleStateAt(snowPos);
            Assert.That(snowCell.r, Is.GreaterThan(0), "Hot temperature on snow paints melt channel R.");
            Assert.That(snowCell.a, Is.GreaterThanOrEqualTo(180), "Melting snow wets the surface.");

            Vector3 grassPos = new Vector3(110f, 0f, 108f);
            field.ApplyThermalSample(grassPos, grass, -12.0);
            Assert.That(field.SampleStateAt(grassPos).g, Is.GreaterThan(0), "Sub-zero cold on grass paints frost channel G.");

            field.ApplyThermalSample(grassPos, grass, 85.0);
            var scorchedCell = field.SampleStateAt(grassPos);
            Assert.That(scorchedCell.b, Is.GreaterThan(0), "Ignition on grass paints scorch channel B.");
            Assert.That(scorchedCell.g, Is.EqualTo(0), "Fire clears frost channel G.");

            Vector3 wetPos = new Vector3(106f, 0f, 112f);
            field.StampWet(wetPos, 1.5f);
            Assert.That(field.SampleStateAt(wetPos).a, Is.EqualTo(220));

            // Shift focus past snap boundary (16m) and verify prior texels remain aligned in world space.
            focusGo.transform.position = new Vector3(116f, 0f, 116f);
            field.SyncOrigin();
            Assert.That(field.SampleStateAt(snowPos).r, Is.EqualTo(snowCell.r));
            Assert.That(field.SampleStateAt(grassPos).b, Is.EqualTo(scorchedCell.b));
            Assert.That(field.SampleStateAt(wetPos).a, Is.EqualTo(220));
        }

        [Test]
        public void WildfireSpreadsAcrossDryGrassAndStopsAtWetBarrier()
        {
            var focusGo = new GameObject("FocusWildfire");
            created.Add(focusGo);
            focusGo.transform.position = new Vector3(100f, 0f, 100f);

            var grass = MakeProfile(burn: true, igniteC: 52, freeze: true, freezeC: -1, melt: false, meltC: 0);
            using var field = new SurfaceStateField(null, null);
            field.SetFocus(focusGo.transform);
            field.SyncOrigin();

            Vector3 ignitionPos = new Vector3(100.5f, 0f, 100.5f);
            Vector3 dryNeighborPos = new Vector3(101.5f, 0f, 100.5f);
            Vector3 wetBarrierPos = new Vector3(102.5f, 0f, 100.5f);
            Vector3 beyondBarrierPos = new Vector3(103.5f, 0f, 100.5f);

            // Wet barrier column at x = 102
            for (int dz = -2; dz <= 2; dz++)
                field.StampWet(new Vector3(102.5f, 0f, 100.5f + dz), 0.5f);

            field.ApplyThermalSample(ignitionPos, grass, 90.0);
            for (int step = 0; step < 10; step++)
                field.StepWildfireForTest(0.35f);

            Assert.That(field.SampleStateAt(dryNeighborPos).b, Is.GreaterThan(0), "Dry neighbor must ignite and char from spreading wildfire.");
            Assert.That(field.SampleStateAt(wetBarrierPos).a, Is.GreaterThanOrEqualTo(200), "Wet barrier stays wet.");
            Assert.That(field.SampleStateAt(beyondBarrierPos).b, Is.EqualTo(0), "Wildfire must stop at the wet barrier.");
        }

        [Test]
        public void IgniteGrassImpactLightsGrassAndSpreadStopsAtWet()
        {
            var focusGo = new GameObject("FocusImpactFire");
            created.Add(focusGo);
            focusGo.transform.position = new Vector3(100f, 0f, 100f);

            using var field = new SurfaceStateField(null, null);
            field.SetFocus(focusGo.transform);
            field.SyncOrigin();

            Vector3 hitPos = new Vector3(100.5f, 0f, 100.5f);
            Vector3 wetPos = new Vector3(101.5f, 0f, 100.5f);
            field.StampWet(wetPos, 0.25f);

            Assert.That(field.IgniteGrassImpact(hitPos, 1.6f), Is.True);
            Assert.That(field.SampleStateAt(hitPos).b, Is.GreaterThanOrEqualTo(38));
            Assert.That(field.SampleStateAt(wetPos).b, Is.EqualTo(0), "Wet texel must not ignite on fire impact.");

            Vector3 frostPos = new Vector3(106.5f, 0f, 106.5f);
            Assert.That(field.IgniteGrassImpact(frostPos, 1.2f), Is.True);
            field.StampFrost(frostPos, 1.2f);
            Assert.That(field.SampleStateAt(frostPos).g, Is.GreaterThanOrEqualTo(200));
        }
    }
}
