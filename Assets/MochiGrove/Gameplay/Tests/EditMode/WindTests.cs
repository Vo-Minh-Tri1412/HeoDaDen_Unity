using MochiGrove.Gameplay.Runtime.WorldObjects;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.Gameplay.Tests.EditMode
{
    public sealed class WindTests
    {
        private readonly Vector2 body = new(70, .8f);
        private WindTuning tuning;

        [SetUp]
        public void SetUp() => tuning = ScriptableObject.CreateInstance<WindTuning>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(tuning);

        [Test]
        public void CalmHasNoLoadAndForceGrowsContinuouslyWithSpeed()
        {
            var calm = new WindLoad(Vector3.zero, body, .42f, tuning.Drag);
            Assert.That(calm.Force, Is.EqualTo(Vector3.zero));
            Assert.That(calm.SlipAcceleration, Is.EqualTo(Vector3.zero));
            float previous = 0;
            for (float speed = .5f; speed <= 28; speed += .5f)
            {
                var load = new WindLoad(Vector3.right * speed, body, .42f, tuning.Drag);
                Assert.That(load.Force.x, Is.GreaterThan(previous));
                Assert.That(load.Force.x - previous, Is.LessThan(21));
                previous = load.Force.x;
            }
        }

        [Test]
        public void IceSlidesMoreAndHeavyCrouchedOrShelteredBodiesHold()
        {
            var wind = Vector3.forward * tuning.MaximumSpeed;
            var ice = new WindLoad(wind, body, .12f, tuning.Drag);
            var snow = new WindLoad(wind, body, .42f, tuning.Drag);
            var rock = new WindLoad(wind, body, .60f, tuning.Drag);
            var titan = new WindLoad(wind, tuning.TitanBody, .60f, tuning.Drag);
            var crouched = new WindLoad(wind, new Vector2(body.x, body.y * tuning.CrouchExposure), .42f, tuning.Drag);
            var sheltered = new WindLoad(wind * .22f, body, .42f, tuning.Drag);
            Assert.That(ice.SlipAcceleration.z, Is.GreaterThan(snow.SlipAcceleration.z));
            Assert.That(snow.SlipAcceleration.z, Is.GreaterThan(rock.SlipAcceleration.z));
            Assert.That(rock.SlipAcceleration.z, Is.Positive);
            Assert.That(titan.SlipAcceleration, Is.EqualTo(Vector3.zero));
            Assert.That(crouched.SlipAcceleration, Is.EqualTo(Vector3.zero));
            Assert.That(sheltered.SlipAcceleration, Is.EqualTo(Vector3.zero));
            Assert.That(sheltered.Force.magnitude, Is.LessThan(snow.Force.magnitude));
        }

        [Test]
        public void DirectRestoreUsesTheSamePhaseAndGustEndsWithoutMovingThePhase()
        {
            const double savedClock = 27.25;
            var original = new WorldWind(tuning, 0);
            var restored = new WorldWind(tuning, 0);
            original.Step(16, .4f);
            original.Step(savedClock, .4f);
            restored.Step(savedClock, .4f);
            Assert.That(restored.Ambient, Is.EqualTo(original.Ambient));
            Vector3 point = new(0, 1, 0);
            original.AddGust(point, point + Vector3.right, Vector3.right, 1, 64, 1);
            Vector3 gust = original.Sample(point, 1);
            Assert.That(gust, Is.EqualTo(Vector3.right * tuning.GustSpeed));
            var spell = new WindLoad(gust, body, .42f, tuning.Drag);
            var ambient = new WorldWind(tuning, 0) { LabWind = gust };
            ambient.Step(savedClock, .4f);
            var weather = new WindLoad(ambient.Sample(point, 1), body, .42f, tuning.Drag);
            Assert.That(spell.Force, Is.EqualTo(weather.Force));
            original.Step(savedClock + 1, .4f);
            restored.Step(savedClock + 1, .4f);
            Assert.That(original.Sample(point, 1), Is.EqualTo(restored.Sample(point, 1)));
        }
    }
}
