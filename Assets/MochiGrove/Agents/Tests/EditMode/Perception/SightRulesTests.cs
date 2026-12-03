using MochiGrove.Agents.Runtime;
using NUnit.Framework;
using static MochiGrove.Agents.Tests.EditMode.Perception.StealthPerceptionFixture;

namespace MochiGrove.Agents.Tests.EditMode.Perception
{
    public sealed class SightRulesTests
    {
        [TestCase(4, 40, 35, 5f / 6f)]
        [TestCase(4, -40.01f, 35, 0.225f)]
        [TestCase(4, 75, 50, 0.225f)]
        [TestCase(4, 75.01f, 0, 0)]
        [TestCase(4, 0, 50.01f, 0)]
        [TestCase(24, 0, 0, 0)]
        [TestCase(24.01f, 0, 0, 0)]
        public void FullConeAnglesAndRangesApplyToEachEyeRelativePoint(float distance, float yaw, float pitch,
            float expected)
        {
            var measured = SightRules.Measure(CreateProfile(), new[] { Point(distance, yaw, pitch) },
                SightStatus.Visible, 1, false);
            Assert.That(measured.Quality, Is.EqualTo(expected).Within(1e-5));
            Assert.That(measured.Status, Is.EqualTo(expected > 0 ? SightStatus.Visible : SightStatus.NotVisible));
        }

        [Test]
        public void OccludedAndUnresolvedSamplesKeepTheirWeight()
        {
            var measured = SightRules.Measure(CreateProfile(),
                new[] { Point(4, 50, 0), Point(4, 50, 0, transmission: 0), Point(4, 50, 0, ready: false) },
                SightStatus.Unknown, 1, false);

            Assert.That(measured.Status, Is.EqualTo(SightStatus.Visible));
            Assert.That(measured.Quality, Is.EqualTo(0.075f).Within(1e-6));
            Assert.That(measured.PrimaryQuality, Is.Zero);
        }

        [Test]
        public void UnresolvedGeometryWithoutAnyPositivePointCannotCertifyAbsence()
        {
            var measured = SightRules.Measure(CreateProfile(),
                new[] { Point(2, 0, 0, ready: false), Point(2, 0, 0, transmission: 0) },
                SightStatus.Unknown, 1, false);

            Assert.That(measured.Status, Is.EqualTo(SightStatus.Unknown));
        }

        [Test]
        public void GrassTransmissionUsesTheLengthOfEachRayInTheCover()
        {
            Assert.That(SightRules.SoftCoverTransmission(1.5f, 0), Is.EqualTo(1));
            Assert.That(SightRules.SoftCoverTransmission(1.5f, 2), Is.EqualTo(0.04978707f).Within(1e-6));
        }

        [Test]
        public void LightCombinesQualifiedSourcesAndExpiresOnTheBoundary()
        {
            var sources = new[] { new LightContribution(0.8f, 2, 4), new LightContribution(-0.4f, 3, 6) };

            Assert.That(SightRules.GameplayLight(0.5f, sources, 2), Is.EqualTo(1));
            Assert.That(SightRules.GameplayLight(0.5f, sources, 3), Is.EqualTo(0.9f).Within(1e-6));
            Assert.That(SightRules.GameplayLight(0.5f, sources, 4), Is.EqualTo(0.1f).Within(1e-6));
            Assert.That(SightRules.GameplayLight(0.3f, sources, 5), Is.Zero);
            Assert.That(SightRules.GameplayLight(0.5f, sources, 6), Is.EqualTo(0.5f));
        }
    }
}
