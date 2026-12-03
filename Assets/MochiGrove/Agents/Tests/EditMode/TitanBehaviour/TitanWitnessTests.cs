using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using MochiGrove.Agents.Runtime.TitanBehaviour;
using MochiGrove.Agents.Tests.EditMode.Perception;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.Agents.Tests.EditMode.TitanBehaviour
{
    public sealed class TitanWitnessTests
    {
        [TestCase(true)]
        [TestCase(false)]
        public void DirectSightPublicAudienceAndDeliveryAreSeparateAndRespectWitnessOrder(bool wallFirst)
        {
            var titan = new SubjectRef(SubjectKind.Agent, "titan.fixture", 1);
            var wall = new AgentId("audience.fixture");
            var guard = new AgentId("guard.fixture");
            var recipient = new AgentId("office.fixture");
            var projection = new TitanWitnessProjection(titan);
            var log = new List<TitanWitnessFact>();
            projection.Committed += log.Add;

            var place = new AgentWorldPoint("wall", Vector3.zero);
            Assert.That(projection.Observe(titan, new AgentEvidence("tracks", AgentEvidenceKind.IndirectClue, "tracks",
                guard, default, place, 5, StimulusChannel.Sight, 1, 1, 20), 1, true), Is.False);
            Assert.That(projection.Observe(titan, new AgentEvidence("odd-egg", AgentEvidenceKind.UnidentifiedSight,
                "odd-egg", guard, default, place, 0, StimulusChannel.Sight, 1, 2, 20), 2, false), Is.False);

            var wallSight = Sight(wall, titan, "wall-sight", place, wallFirst ? 3 : 4);
            var guardSight = Sight(guard, titan, "guard-sight", place, wallFirst ? 4 : 3);
            var first = wallFirst ? wallSight : guardSight;
            var second = wallFirst ? guardSight : wallSight;
            Assert.That(projection.Observe(titan, first, 3, wallFirst), Is.True);
            Assert.That(projection.Observe(titan, second, 4, !wallFirst), Is.True);
            Assert.That(log[0].Evidence.Observer, Is.EqualTo(first.Observer));
            Assert.That(log.FindAll(fact => fact.Kind == TitanWitnessKind.WallAudience).Count, Is.EqualTo(1));

            var report = new AgentReport("brief", guard, guardSight, null, null, 5, 20);
            var delivery = new ReportDelivery("runner", report, "speech.fixture", guard, recipient, 6, new[] { guard });
            Assert.That(projection.Receive(new ReportReceipt(delivery, 5)), Is.False);
            Assert.That(projection.Receive(new ReportReceipt(delivery, 7)), Is.True);

            var loaded = new TitanWitnessProjection(titan, projection.Capture());
            Assert.That(loaded.Receive(new ReportReceipt(delivery, 7)), Is.False);
            Assert.That(loaded.Capture()[^1].Kind, Is.EqualTo(TitanWitnessKind.ReportReceived));
        }

        [Test]
        public void MaskedLowLightAndCoveredBodyCannotProduceAQualifiedWallFactBeforeDwell()
        {
            var fixture = new StealthPerceptionFixture();
            var titan = StealthPerceptionFixture.Target;
            var wall = StealthPerceptionFixture.Civilian;
            var projection = new TitanWitnessProjection(titan);
            long scanTick = 0;
            fixture.Perception.Observed += evidence => projection.Observe(titan, evidence, scanTick, true);
            fixture.World.Points[0] = StealthPerceptionFixture.Point(2, 0, 0, transmission: 0);
            ScanThrough(0, 60);
            fixture.World.Points[0] = StealthPerceptionFixture.Point(2, 0, 0, light: 0);
            ScanThrough(61, 121);
            fixture.World.Points[0] = StealthPerceptionFixture.Point(2, 0, 0);
            fixture.World.Masked = true;
            ScanThrough(122, 182);
            Assert.That(projection.Capture(), Is.Empty);

            fixture.World.Masked = false;
            ScanThrough(183, 183);
            Assert.That(projection.Capture(), Is.Empty);
            ScanThrough(184, 270);
            Assert.That(System.Array.Exists(projection.Capture(), f => f.Kind == TitanWitnessKind.WallAudience),
                Is.True);

            void ScanThrough(long from, long through)
            {
                for (scanTick = from; scanTick <= through; scanTick++)
                {
                    fixture.Perception.Scan(wall, titan, scanTick, scanTick + 8);
                    fixture.Perception.PublishObservations();
                }
            }
        }

        private static AgentEvidence Sight(AgentId id, in SubjectRef titan, string observation, in AgentWorldPoint point,
            long tick) => new(observation, AgentEvidenceKind.ConfirmedSighting, "identity.fixture", id,
                new AgentId(titan.InstanceId), point, 0, StimulusChannel.Sight, 1, tick, 20);
    }
}
