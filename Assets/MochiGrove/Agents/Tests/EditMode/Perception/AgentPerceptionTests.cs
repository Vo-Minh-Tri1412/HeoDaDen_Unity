using System.Collections.Generic;
using System.Linq;
using MochiGrove.Agents.Runtime;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using NUnit.Framework;
using UnityEngine;
using static MochiGrove.Agents.Tests.EditMode.Perception.StealthPerceptionFixture;

namespace MochiGrove.Agents.Tests.EditMode.Perception
{
    public sealed class AgentPerceptionTests
    {
        [Test]
        public void SightUsesLeasedTimeOnlyAndIgnoresDuplicateAndOldScans()
        {
            var fixture = new StealthPerceptionFixture();
            var perception = fixture.Perception;
            perception.Scan(Guard, Target, 10, 20);
            perception.Scan(Guard, Target, 10, 25);

            Assert.That(perception.TryReadSight(Guard, Target, 10, out var initial), Is.True);
            Assert.That(initial.Detection01, Is.Zero);
            Assert.That(fixture.World.SampleCount, Is.EqualTo(1));

            perception.Advance(26);
            perception.Scan(Guard, Target, 19, 28);

            Assert.That(perception.TryReadSight(Guard, Target, 26, out var expired), Is.True);
            Assert.That(expired.Status, Is.EqualTo(SightStatus.Unknown));
            Assert.That(expired.Detection01, Is.EqualTo((10 - 6 * 0.35f) / 60).Within(1e-6));
            Assert.That(fixture.World.SampleCount, Is.EqualTo(1));
        }

        [Test]
        public void InvisibleSameTickInvalidatesSightAndKeepsLastSeenAndNonvisualClues()
        {
            var fixture = new StealthPerceptionFixture();
            var perception = fixture.Perception;
            var facts = new List<AgentEvidence>();
            perception.Observed += facts.Add;
            perception.Scan(Guard, Target, 0, 12);
            var lastSeen = fixture.World.Point;

            fixture.World.Masked = true;
            fixture.World.Point = new AgentWorldPoint("region", Vector3.right * 8);
            perception.InvalidateSight(Target, 6);
            Assert.That(perception.TryReadActorSample(Guard, Target, 6, out _, out _), Is.False);

            perception.Scan(Guard, Target, 6, 18);
            perception.SenseTrace(Guard, fixture.Trace("foot", StimulusChannel.Hearing, 6), 6);
            perception.SenseTrace(Guard, fixture.Trace("scent", StimulusChannel.Scent, 6), 6);
            perception.PublishObservations();

            Assert.That(perception.TryReadSight(Guard, Target, 6, out var masked), Is.True);
            Assert.That(masked.Status, Is.EqualTo(SightStatus.NotVisible));
            Assert.That(masked.LastSeen, Is.EqualTo(lastSeen));
            Assert.That(masked.Detection01, Is.EqualTo(0.1f).Within(1e-6));
            Assert.That(facts.Select(fact => fact.Channel), Is.EquivalentTo(
                new[] { StimulusChannel.Hearing, StimulusChannel.Scent }));
        }

        [Test]
        public void MaskCommitCancelsUnpublishedSightAtTheSameTickAndRequiresFreshSightAfterRemoval()
        {
            var fixture = new StealthPerceptionFixture(0);
            var facts = new List<AgentEvidence>();
            var perception = fixture.Perception;
            perception.Observed += facts.Add;
            perception.Scan(Guard, Target, 0, 10);

            fixture.World.Masked = true;
            perception.OnSightMaskChanged(Target, 0);
            perception.Scan(Guard, Target, 0, 10);
            perception.PublishObservations();
            Assert.That(facts, Is.Empty);

            fixture.World.Masked = false;
            perception.OnSightMaskChanged(Target, 3);
            Assert.That(perception.TryReadActorSample(Guard, Target, 3, out _, out _), Is.False);
            perception.Scan(Guard, Target, 3, 12);
            perception.PublishObservations();
            Assert.That(facts.Single().ObservedTick, Is.EqualTo(3));
            Assert.That(facts.Single().Kind, Is.EqualTo(AgentEvidenceKind.ConfirmedSighting));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void WitnessesAccumulateTheirOwnDwellRegardlessOfScanOrder(bool civilianFirst)
        {
            var fixture = new StealthPerceptionFixture();
            var perception = fixture.Perception;
            var facts = new List<AgentEvidence>();
            perception.Observed += facts.Add;
            var first = civilianFirst ? Civilian : Guard;
            var second = civilianFirst ? Guard : Civilian;

            fixture.World.BlindObserver = second.InstanceId;
            perception.Scan(first, Target, 0, 12);
            perception.Scan(second, Target, 0, 12);
            perception.Advance(12);
            perception.Scan(first, Target, 12, 24);
            perception.Scan(second, Target, 12, 24);
            Assert.That(facts, Is.Empty);

            fixture.World.BlindObserver = null;
            perception.Scan(second, Target, 18, 30);
            perception.Advance(30);
            perception.PublishObservations();
            var recognized = facts.Where(fact => fact.Kind == AgentEvidenceKind.ConfirmedSighting).ToArray();

            Assert.That(recognized.Select(fact => fact.Observer.Value), Is.EqualTo(
                new[] { first.InstanceId, second.InstanceId }));
            Assert.That(recognized.Select(fact => fact.ObservedTick), Is.EqualTo(new long[] { 12, 30 }),
                "A witness requires its own complete dwell.");
        }

        [Test]
        public void PeripheralFacingAndExpiringSightResetDwell()
        {
            var fixture = new StealthPerceptionFixture();
            var perception = fixture.Perception;
            var facts = new List<AgentEvidence>();
            perception.Observed += facts.Add;
            perception.Scan(Guard, Target, 0, 9);
            fixture.World.Points[0] = Point(0, 65, 0);
            perception.Scan(Guard, Target, 8, 16);
            fixture.World.Points[0] = Point(0, 0, 0);

            perception.Scan(Guard, Target, 17, 29);
            perception.Advance(27);
            perception.PublishObservations();
            Assert.That(facts.Any(fact => fact.Kind == AgentEvidenceKind.ConfirmedSighting), Is.False);

            perception.Scan(Guard, Target, 28, 40);
            perception.Advance(30);
            perception.PublishObservations();
            Assert.That(facts.Count(fact => fact.Kind == AgentEvidenceKind.ConfirmedSighting), Is.EqualTo(1));
        }

        [Test]
        public void HysteresisPersistsThroughDecayThenTrackRetires()
        {
            var fixture = new StealthPerceptionFixture();
            var perception = fixture.Perception;
            perception.Scan(Guard, Target, 0, 12);
            perception.Scan(Guard, Target, 12, 24);
            perception.Scan(Guard, Target, 24, 36);
            perception.TryReadSight(Guard, Target, 24, out var tracked);

            perception.InvalidateSight(Target, 24);
            Assert.That(perception.IsAttentive(Guard, Target, 65), Is.True);
            Assert.That(perception.IsAttentive(Guard, Target, 76), Is.False);
            perception.Advance(110);
            Assert.That(perception.TryReadSight(Guard, Target, 110, out _), Is.False);

            perception.Scan(Guard, Target, 111, 123);
            perception.TryReadSight(Guard, Target, 111, out var next);
            Assert.That(next.TrackId, Is.Not.EqualTo(tracked.TrackId));
        }

        [Test]
        public void FilteredQualifiersAreCopiedBeforeSamplerBuffersAreReused()
        {
            var fixture = new StealthPerceptionFixture { Recognizable = false };
            string[] qualifiers = { "hand" };
            fixture.World.Signals.Add(new PerceivedSignal(new AgentSignalValue("cast", 1, qualifiers), StimulusChannel.Sight));
            fixture.World.Tags.Add("coat");
            var perception = fixture.Perception;
            for (long tick = 0; tick <= 36; tick += 12)
                perception.Scan(Guard, Target, tick, tick + 12);

            Assert.That(perception.TryReadActorSample(Guard, Target, 41, out var sample, out var tags), Is.True);
            qualifiers[0] = "changed";
            fixture.World.Tags.Clear();
            Assert.That(sample.Signals.Single().Value.QualifierIds.Single(), Is.EqualTo("hand"));
            Assert.That(tags.Single(), Is.EqualTo("coat"));
            Assert.That(sample.RecognizedTarget.IsValid, Is.False);
        }

        [Test]
        public void RestoreKeepsDedupAndLastSeenButRequiresResamplingByIncarnation()
        {
            var fixture = new StealthPerceptionFixture(0);
            var perception = fixture.Perception;
            perception.Scan(Guard, Target, 0, 12);
            perception.Advance(4);
            perception.PublishObservations();
            var saved = perception.CaptureSnapshot();
            var restored = fixture.NewWriter();
            var facts = new List<AgentEvidence>();
            restored.Observed += facts.Add;

            Assert.That(restored.TryRestore(saved), Is.True);
            Assert.That(restored.TryReadSight(Guard, Target, 4, out var reading), Is.True);
            Assert.That(reading.Status, Is.EqualTo(SightStatus.Unknown));
            Assert.That(reading.LastSeen, Is.EqualTo(fixture.World.Point));
            Assert.That(restored.TryReadActorSample(Guard, Target, 4, out _, out _), Is.False);
            restored.Scan(Guard, Target, 4, 16);
            restored.PublishObservations();
            Assert.That(facts, Is.Empty);

            var laterIncarnation = new SubjectRef(Target.Kind, Target.InstanceId, Target.Generation + 1);
            Assert.That(restored.TryReadSight(Guard, laterIncarnation, 4, out _), Is.False);
        }
    }
}
