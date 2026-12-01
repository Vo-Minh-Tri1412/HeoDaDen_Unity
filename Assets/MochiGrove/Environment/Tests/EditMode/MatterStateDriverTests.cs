using System.Collections.Generic;
using MochiGrove.Environment.Integration;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MochiGrove.Environment.Tests.EditMode
{
    public sealed class MatterStateDriverTests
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

        private ReactiveMaterialProfile MakeProfile(bool burn, double igniteC, float burnSecs, bool freeze, double freezeC, double thawC, bool melt, double meltC)
        {
            var profile = ScriptableObject.CreateInstance<ReactiveMaterialProfile>();
            created.Add(profile);
            profile.ConfigureRuntimeDefaults(null, burn, igniteC, burnSecs, consumed: !burn ? false : burnSecs < 6f,
                burnHeat: null, freeze, freezeC, thawC, melt, meltC, null);
            return profile;
        }

        [Test]
        public void CombustibleMaterialRespectsWetnessIgnitesAndCharsWhenBurnCompletes()
        {
            var wood = MakeProfile(burn: true, igniteC: 60, burnSecs: 5f, freeze: true, freezeC: -1, thawC: 2, melt: false, meltC: 0);
            float remaining = 0f;

            // Wet blocks ignition even above ignition temperature.
            var wetState = MatterStateDriver.EvaluateTransition(wood, MatterState.Normal, 90.0, 0.5f, ref remaining, 0.5,
                out bool ignitedWhileWet, out bool spentWhileWet);
            Assert.That(wetState, Is.EqualTo(MatterState.Wet));
            Assert.That(ignitedWhileWet, Is.False);
            Assert.That(spentWhileWet, Is.False);

            // Dry above ignition temperature ignites and initializes burn timer.
            var ignitedState = MatterStateDriver.EvaluateTransition(wood, MatterState.Normal, 75.0, 0.0f, ref remaining, 0.5,
                out bool ignitedNow, out bool spentNow);
            Assert.That(ignitedState, Is.EqualTo(MatterState.Burning));
            Assert.That(ignitedNow, Is.True);
            Assert.That(spentNow, Is.False);
            Assert.That(remaining, Is.EqualTo(5f).Within(1e-4f));

            // Countdown ticks while burning and transitions to Charred when burn duration expires.
            var midState = MatterStateDriver.EvaluateTransition(wood, MatterState.Burning, 75.0, 0.0f, ref remaining, 2.0,
                out _, out bool midSpent);
            Assert.That(midState, Is.EqualTo(MatterState.Burning));
            Assert.That(midSpent, Is.False);
            Assert.That(remaining, Is.EqualTo(3f).Within(1e-4f));

            var charredState = MatterStateDriver.EvaluateTransition(wood, MatterState.Burning, 75.0, 0.0f, ref remaining, 3.0,
                out _, out bool finalSpent);
            Assert.That(charredState, Is.EqualTo(MatterState.Charred));
            Assert.That(finalSpent, Is.True);
        }

        [Test]
        public void FreezableAndMeltableProfilesTransitionCleanlyAcrossThresholds()
        {
            var flora = MakeProfile(burn: true, igniteC: 55, burnSecs: 4f, freeze: true, freezeC: -2, thawC: 1, melt: false, meltC: 0);
            var snow = MakeProfile(burn: false, igniteC: 999, burnSecs: 1f, freeze: true, freezeC: -5, thawC: 1, melt: true, meltC: 0.5);
            float burn = 0f;

            Assert.That(MatterStateDriver.EvaluateTransition(flora, MatterState.Normal, -5.0, 0f, ref burn, 0.5, out _, out _),
                Is.EqualTo(MatterState.Frozen));
            // Hysteresis keeps frozen above -2C until reaching ThawAboveCelsius (1C).
            Assert.That(MatterStateDriver.EvaluateTransition(flora, MatterState.Frozen, 0.0, 0f, ref burn, 0.5, out _, out _),
                Is.EqualTo(MatterState.Frozen));
            Assert.That(MatterStateDriver.EvaluateTransition(flora, MatterState.Frozen, 2.0, 0f, ref burn, 0.5, out _, out _),
                Is.EqualTo(MatterState.Normal));

            Assert.That(MatterStateDriver.EvaluateTransition(snow, MatterState.Normal, 10.0, 0f, ref burn, 0.5, out _, out _),
                Is.EqualTo(MatterState.Melted));
        }
    }
}
