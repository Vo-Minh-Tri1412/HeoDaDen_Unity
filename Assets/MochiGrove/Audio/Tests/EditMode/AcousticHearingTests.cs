using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using MochiGrove.Audio.Runtime;
using MochiGrove.Audio.Runtime.Contracts;
using NUnit.Framework;
using UnityEngine;
using static MochiGrove.Audio.Tests.EditMode.AcousticFixture;

namespace MochiGrove.Audio.Tests.EditMode
{
    public sealed class AcousticHearingTests
    {
        [Test]
        public void CoverAdjustsRangeOnceAndPathTransmissionCanDifferAcrossTwoEars()
        {
            var field = new AgentTraceField();
            var audio = CreateAudio(field);
            audio.CommitSource(new AcousticSourceRead("call", "roar", Origin, Actor, 1, .5f, 1));
            var trace = Hear(field, 1)[0].Trace;
            var ear = new AgentWorldPoint("island", new Vector3(4, 0, 0));
            var wall = new AcousticTestPath { Gain = .25f };

            Assert.That(AcousticHearing.TrySample(trace, ear, 1, wall, out float blocked, out _), Is.True);
            Assert.That(blocked, Is.EqualTo(.125f));
            Assert.That(AcousticHearing.TryQualify(blocked, 1, .15f, 0, 0, out _), Is.False);

            wall.Gain = 1;
            Assert.That(AcousticHearing.TrySample(trace, ear, 1, wall, out float open, out _), Is.True);
            Assert.That(open, Is.EqualTo(.5f));
            Assert.That(AcousticHearing.TryQualify(open, .5f, .15f, 0, 0, out float confidence), Is.True);
            Assert.That(confidence, Is.EqualTo(.25f));
        }

        [Test]
        public void UnknownCrossRegionExpiredAndRangeBoundaryCannotProvideHearing()
        {
            var field = new AgentTraceField();
            var audio = CreateAudio(field);
            audio.CommitSource(Source("call", "roar", 1));
            var trace = Hear(field, 1)[0].Trace;
            Assert.That(AcousticHearing.TrySample(trace, Origin, 1, new AcousticTestPath { Ready = false }, out _, out _),
                Is.False);
            Assert.That(AcousticHearing.TrySample(trace, new AgentWorldPoint("other", Vector3.zero), 1,
                new AcousticTestPath(), out _, out _), Is.False);
            Assert.That(AcousticHearing.TrySample(trace, Origin, 0, new AcousticTestPath(), out _, out _), Is.False);
            Assert.That(AcousticHearing.TrySample(trace, Origin, 61, new AcousticTestPath(), out _, out _), Is.False);
            Assert.That(AcousticHearing.TrySample(trace, new AgentWorldPoint("island", new Vector3(16, 0, 0)), 1,
                new AcousticTestPath(), out _, out _), Is.False);
        }

        [Test]
        public void MultipleCollidersOfOnePhysicalBlockerAttenuateOnce()
        {
            Assert.That(AcousticHearing.Transmission(new[] { ("wall", .25f), ("wall", .25f), ("door", .8f) }),
                Is.EqualTo(.2f).Within(.00001f));
            Assert.That(AcousticHearing.Transmission(new[] { ("wall", 0f), ("door", .8f) }), Is.Zero);
        }

        [Test]
        public void AmbientMaskRaisesThresholdAndEstimateContainsTrueSource()
        {
            var field = new AgentTraceField();
            var audio = CreateAudio(field);
            audio.CommitAmbience(Ambience(1, 12, "rain", .6f));
            audio.CommitSource(Source("call", "roar", 1));
            float mask = AcousticHearing.BackgroundMask(Catalog(), Hear(field, 1), Origin, 1, new AcousticTestPath());
            Assert.That(mask, Is.EqualTo(.6f).Within(.00001f));
            Assert.That(AcousticHearing.TryQualify(.188f, 1, .15f, 0, mask, out _), Is.True);
            Assert.That(AcousticHearing.TryQualify(.188f, 1, .15f, .1f, mask, out _), Is.False);
            var source = new AgentWorldPoint("island", new Vector3(3.9f, 3.9f, 3.9f));
            var weak = AcousticHearing.Estimate(source, 0, 8, 2, 1, out float weakRadius);
            var strong = AcousticHearing.Estimate(source, 1, 8, 2, 1, out float strongRadius);
            Assert.That((weak.Position - source.Position).magnitude, Is.LessThanOrEqualTo(weakRadius));
            Assert.That((strong.Position - source.Position).magnitude, Is.LessThanOrEqualTo(strongRadius));
            Assert.That(strongRadius, Is.LessThan(weakRadius));
        }

        [Test]
        public void DeterministicCueVariationAndAbsentClipDoNotAffectTrace()
        {
            var field = new AgentTraceField();
            var audio = CreateAudio(field);
            var projections = new List<SoundEmission>();
            audio.Emitted += projections.Add;
            audio.CommitSource(Source("call", "roar", 1));
            audio.CommitSource(Source("call", "roar", 1));
            Assert.That(projections.Count, Is.EqualTo(1));
            var trace = projections[0].Trace;
            int expected = AcousticPresentation.VariantIndex(123, trace.TraceId, 0, 3);
            Assert.That(expected, Is.InRange(0, 2));
            Assert.That(AcousticPresentation.VariantIndex(123, trace.TraceId, 0, 3), Is.EqualTo(expected));
            Assert.That(AcousticPresentation.VariantIndex(123, trace.TraceId, 0, 0), Is.EqualTo(-1));
            Assert.That(AcousticPresentation.Gain(.8f, 1.1f, .5f), Is.EqualTo(.44f).Within(.00001f));
            Assert.That(Hear(field, 1).Count, Is.EqualTo(1));
        }
    }
}
