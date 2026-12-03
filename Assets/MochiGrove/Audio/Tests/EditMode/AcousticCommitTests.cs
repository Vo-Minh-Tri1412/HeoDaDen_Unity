using System;
using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using MochiGrove.Audio.Runtime;
using MochiGrove.Audio.Runtime.Contracts;
using NUnit.Framework;
using UnityEngine;
using static MochiGrove.Audio.Tests.EditMode.AcousticFixture;

namespace MochiGrove.Audio.Tests.EditMode
{
    public sealed class AcousticCommitTests
    {
        [Test]
        public void RetryPublishesTraceBeforeCueAndConflictingPayloadIsRejected()
        {
            var field = new AcousticTestField { Accept = false };
            var audio = CreateAudio(field);
            int presentations = 0;
            audio.Emitted += emission =>
            {
                Assert.That(Hear(field.Field, 4)[0].Trace.TraceId, Is.EqualTo(emission.Trace.TraceId));
                presentations++;
            };
            var cast = Source("effect", "cast.fire", 4);
            Assert.That(audio.CommitSource(cast), Is.EqualTo(AcousticCommit.Rejected));
            Assert.That(Hear(field.Field, 4), Is.Empty);
            Assert.That(presentations, Is.Zero);

            field.Accept = true;
            Assert.That(audio.CommitSource(cast), Is.EqualTo(AcousticCommit.Committed));
            Assert.That(audio.CommitSource(cast), Is.EqualTo(AcousticCommit.AlreadyCommitted));
            Assert.That(audio.CommitSource(Source("effect", "cast.fire", 4, .5f)), Is.EqualTo(AcousticCommit.Rejected));
            Assert.That(presentations, Is.EqualTo(1));
            audio.SealTick(4);
            Assert.That(audio.CommitSource(cast), Is.EqualTo(AcousticCommit.Rejected));
        }

        [Test]
        public void EffectIdentityIsStableAndSeparationSurvivesDelimitersAndAttemptChanges()
        {
            string occurrence = AcousticIdentity.Effect(Contact("stone").Key);
            var first = CreateAudio(new AgentTraceField());
            var replay = CreateAudio(new AgentTraceField());
            var nextAttempt = new AcousticRuntime(Catalog(), new AgentTraceField(), "world", "attempt:2");
            Assert.That(first.TraceIdFor(occurrence), Is.EqualTo(replay.TraceIdFor(occurrence)));
            Assert.That(first.TraceIdFor(occurrence), Is.Not.EqualTo(nextAttempt.TraceIdFor(occurrence)));
            Assert.That(AcousticIdentity.Effect(Contact("stone", 1).Key), Is.Not.EqualTo(occurrence));
            var a = new AcousticRuntime(Catalog(), new AgentTraceField(), "a:b", "c");
            var b = new AcousticRuntime(Catalog(), new AgentTraceField(), "a", "b:c");
            Assert.That(a.TraceIdFor(occurrence), Is.Not.EqualTo(b.TraceIdFor(occurrence)));
        }

        [TestCase("shoe", "grass", "creep", 1f, 0f, 1f, "move.footstep.grass", .18f)]
        [TestCase("shoe", "stone", "run", 1f, 50f, 1f, "move.footstep.stone", 1f)]
        [TestCase("shoe", "water", "walk", .5f, 0f, .5f, "move.footstep.water", .11f)]
        [TestCase("hoof", "stone", "run", .5f, 200f, 2f, "mount.hoof.stone", .6885f)]
        [TestCase("shoe", "unclassified", "walk", 1f, 0f, 1f, "move.footstep.grass", .55f)]
        public void FootfallUsesSurfaceGaitHorizontalSpeedAndTotalLoad(string contactKind, string surface,
            string gait, float speed, float kg, float gear, string cue, float strength)
        {
            var field = new AgentTraceField();
            var audio = CreateAudio(field);
            SoundEmission emission = default;
            audio.Emitted += value => emission = value;
            Assert.That(audio.CommitFootfall(Contact(surface), Move(gait, speed),
                new AcousticLoadRead(contactKind, kg, 100, gear), Actor), Is.EqualTo(AcousticCommit.Committed));
            Assert.That(emission.CueStackId, Is.EqualTo(cue));
            Assert.That(Hear(field, 1)[0].Trace.Intensity, Is.EqualTo(strength).Within(.00001f));
        }

        [Test]
        public void TwoFeetOnOneTickHaveSeparateKeysAndMissingMotorSnapshotCanRetry()
        {
            var field = new AgentTraceField();
            var audio = CreateAudio(field);
            var load = new AcousticLoadRead("shoe", 0, 100, 1);
            Assert.That(audio.CommitFootfall(Contact("grass"), default, load, Actor),
                Is.EqualTo(AcousticCommit.Unavailable));
            Assert.That(audio.CommitFootfall(Contact("grass"), Move("creep", 1, tick: 0), load, Actor),
                Is.EqualTo(AcousticCommit.Unavailable));
            Assert.That(audio.CommitFootfall(Contact("grass"), Move("creep", 1), load, Actor),
                Is.EqualTo(AcousticCommit.Committed));
            Assert.That(audio.CommitFootfall(Contact("grass", 1), Move("creep", 1), load, Actor),
                Is.EqualTo(AcousticCommit.Committed));
            Assert.That(Hear(field, 1).Count, Is.EqualTo(2));
        }

        [Test]
        public void UnsupportedFootAndStationaryRiderHaveNoNoise()
        {
            var field = new AgentTraceField();
            var audio = CreateAudio(field);
            var load = new AcousticLoadRead("shoe", 0, 100, 1);
            Assert.That(audio.CommitFootfall(Contact("grass"), Move("creep", 1, supported: false), load, Actor),
                Is.EqualTo(AcousticCommit.Quiet));
            Assert.That(audio.CommitFootfall(Contact("grass", 1), Move("walk", 0), load, Actor),
                Is.EqualTo(AcousticCommit.Quiet));
            Assert.That(Hear(field, 1), Is.Empty);
        }

        [TestCase("flesh", "combat.hit_flesh", .5f)]
        [TestCase("armor", "combat.hit_armor", 1f)]
        [TestCase("stone", "move.footstep.stone", .8f)]
        public void SymmetricImpactSelectsResolvedMaterialAndDeduplicatesSameContact(
            string targetMaterial, string expectedCue, float expectedStrength)
        {
            var field = new AgentTraceField();
            var audio = CreateAudio(field);
            var emissions = new List<SoundEmission>();
            audio.Emitted += emissions.Add;
            var impact = new AcousticImpact("contact", "melee", targetMaterial, "steel", Origin, Actor, 1, 1);
            Assert.That(audio.CommitImpact(impact), Is.EqualTo(AcousticCommit.Committed));
            Assert.That(audio.CommitImpact(impact), Is.EqualTo(AcousticCommit.AlreadyCommitted));
            Assert.That(emissions.Count, Is.EqualTo(1));
            Assert.That(emissions[0].CueStackId, Is.EqualTo(expectedCue));
            Assert.That(emissions[0].Trace.Intensity, Is.EqualTo(expectedStrength).Within(.00001f));
        }

        [Test]
        public void StoneEnteringWaterUsesDirectionalPairAndKineticEnergyAtContact()
        {
            var field = new AgentTraceField();
            var audio = CreateAudio(field);
            var landing = new AgentWorldPoint("island", new Vector3(3, 0, 0));
            float joules = ImpactDefinition.KineticEnergyJoules(2, 2);
            Assert.That(audio.CommitImpact(new AcousticImpact("bad", "drop", "water", "stone", landing,
                Actor, joules, 1)), Is.EqualTo(AcousticCommit.Rejected));
            Assert.That(audio.CommitImpact(new AcousticImpact("drop", "drop", "stone", "water", landing,
                Actor, joules, 1)), Is.EqualTo(AcousticCommit.Committed));
            var trace = Hear(field, 1)[0].Trace;
            Assert.That(trace.Location.Position, Is.EqualTo(landing.Position));
            Assert.That(trace.Intensity, Is.EqualTo(.5f));
        }

        [Test]
        public void CatalogRejectsAmbiguousFallbacksAndReversedSymmetricDuplicates()
        {
            var foot = new FootfallDefinition("shoe", null, null, null, 0, "pulse", .5f, 1, Linear, Load, 1);
            Assert.Throws<ArgumentException>(() => new AcousticCatalog(new[] { Pulse("pulse", "cue") },
                new[] { foot, foot }, Array.Empty<ImpactDefinition>(), Array.Empty<AmbienceDefinition>(), 16));

            var a = new ImpactDefinition("hit", "steel", "armor", true, "pulse", ImpactSeverityUnit.ImpactPoints, 1);
            var b = new ImpactDefinition("hit", "armor", "steel", false, "pulse", ImpactSeverityUnit.ImpactPoints, 1);
            Assert.Throws<ArgumentException>(() => new AcousticCatalog(new[] { Pulse("pulse", "cue") },
                Array.Empty<FootfallDefinition>(), new[] { a, b }, Array.Empty<AmbienceDefinition>(), 16));
        }

        [Test]
        public void ProfileRejectsInvalidRangeGainAndRefreshWithNoCadenceMargin()
        {
            Assert.Throws<ArgumentException>(() => new AcousticProfile("id", "noise", "cue", float.NaN,
                61, 1, 1, Linear));
            Assert.Throws<ArgumentException>(() => new AcousticProfile("id", "noise", "cue", 16,
                61, 1, 1, new AcousticCurve((0, 2))));
            Assert.Throws<ArgumentException>(() => new AcousticProfile("id", "noise", "cue", 16,
                60, 1, 1, Linear, refreshTicks: 30));
        }
    }
}
