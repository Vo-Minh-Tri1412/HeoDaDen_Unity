using System.Linq;
using MochiGrove.Agents.Runtime;
using MochiGrove.Agents.Runtime.Encounters;
using MochiGrove.Agents.Tests.EditMode.Perception;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.Agents.Tests.EditMode.Encounters
{
    public sealed class AbstractEncounterTests
    {
        [Test]
        public void AdmissionIsStableAndAnOverlappingRosterWaitsUntilTheFirstOwnerReleases()
        {
            var world = new EncounterTestWorld { ReadStatus = EncounterStatus.RequiresNear, AllowHandoff = false };
            var resolver = Resolver(world);
            var competing = new EncounterContactWindow("competing", 1, 20, new[] { world.Scout, world.Guard }, true);
            var unverified = new EncounterContactWindow("unverified", 0, 20, new[] { world.Scout, world.Guard }, false);
            var result = resolver.Admit(new[] { competing, unverified, world.Window() }, 1);
            Assert.That(result.Keys, Is.EquivalentTo(new[] { "episode" }));
            string id = result["episode"];
            resolver.TryReadNext(id, out var pending);
            Assert.That(resolver.Advance(pending, 1, out _), Is.EqualTo(EncounterStatus.Deferred));
            world.AllowHandoff = true;
            resolver.TryReadNext(id, out pending);
            Assert.That(resolver.Advance(pending, 2, out _), Is.EqualTo(EncounterStatus.RequiresNear));
            Assert.That(world.Transferred?.EncounterId, Is.EqualTo(id));
            Assert.That(world.Orders, Is.Empty);
            Assert.That(resolver.Admit(new[] { competing }, 2), Is.Empty);
            Assert.That(resolver.CompleteNear(id), Is.True);
            Assert.That(resolver.Admit(new[] { competing }, 3)["competing"], Is.EqualTo("2"));
        }

        [Test]
        public void FarScanUsesDirectionalC04TrackAndUnknownAddsNoExposure()
        {
            var fixture = new StealthPerceptionFixture(0) { Detail = AgentDetail.Far };
            fixture.World.Points.Clear();
            fixture.World.Readiness = SightStatus.Unknown;
            fixture.Perception.Scan(StealthPerceptionFixture.Guard, StealthPerceptionFixture.Target, 0, 10);
            Assert.That(fixture.Perception.TryReadSight(StealthPerceptionFixture.Guard,
                StealthPerceptionFixture.Target, 9, out var unknown), Is.True);
            Assert.That(unknown.Detection01, Is.Zero);

            fixture.World.Readiness = SightStatus.Visible;
            fixture.World.Points.Add(StealthPerceptionFixture.Point(0, 0, 0));
            fixture.World.BlindObserver = StealthPerceptionFixture.Target.InstanceId;
            fixture.Perception.Scan(StealthPerceptionFixture.Guard, StealthPerceptionFixture.Target, 10, 20);
            fixture.Perception.Scan(StealthPerceptionFixture.Target, StealthPerceptionFixture.Guard, 10, 20);
            Assert.That(fixture.Perception.TryReadSight(StealthPerceptionFixture.Guard,
                StealthPerceptionFixture.Target, 19, out var guard), Is.True);
            Assert.That(fixture.Perception.TryReadSight(StealthPerceptionFixture.Target,
                StealthPerceptionFixture.Guard, 19, out var other), Is.True);
            Assert.That(guard.Detection01, Is.GreaterThan(0));
            Assert.That(other.Detection01, Is.Zero);
        }

        [Test]
        public void SeedVectorAndQualifiedContactAreStableAcrossReadOrderAndStaleRetry()
        {
            var world = new EncounterTestWorld();
            var resolver = Resolver(world);
            string id = resolver.Admit(new[] { world.Window() }, 0)["episode"];
            Advance(resolver, id, 0);
            resolver.TryReadNext(id, out var exchange);
            var random = new EncounterRandom(42);
            Assert.That(Enumerable.Range(0, 4).Select(slot => random.DrawSigned(exchange, slot, 10)).ToArray(),
                Is.EqualTo(new[] { 0, 3, 5, 5 }));

            world.CommitStatus = EncounterStatus.Stale;
            Assert.That(resolver.Advance(exchange, 1, out _), Is.EqualTo(EncounterStatus.Stale));
            Assert.That(world.Hits, Is.Empty);
            world.CommitStatus = EncounterStatus.Committed;
            world.ReverseRead = true;
            var restored = resolver.ForkCheckpoint(world);
            restored.TryReadNext(id, out var retry);
            Assert.That(random.DrawSigned(retry, 1, 10), Is.EqualTo(random.DrawSigned(exchange, 1, 10)));
            Assert.That(restored.Advance(retry, 2, out var receipt), Is.EqualTo(EncounterStatus.Committed));
            Assert.That(receipt.Effects.Single().Execution.Driver, Is.EqualTo(world.Guard));
            Assert.That(world.Hits.Single().Health.remainingHp, Is.EqualTo(22));
            Assert.That(restored.Advance(exchange, 2, out var repeated), Is.EqualTo(EncounterStatus.AlreadyCommitted));
            Assert.That(repeated, Is.SameAs(receipt));
            Assert.That(world.Hits, Has.Count.EqualTo(1));
        }

        [Test]
        public void UnknownContactCannotProduceDamageAndNearTakesOverAfterTheLastCommittedPhase()
        {
            var world = new EncounterTestWorld { CertifyContact = false };
            var resolver = Resolver(world);
            string id = resolver.Admit(new[] { world.Window() }, 0)["episode"];
            Advance(resolver, id, 0);
            var exchange = Advance(resolver, id, 1);
            Assert.That(exchange.Effects, Is.Empty);
            Assert.That(world.Hits, Is.Empty);
            world.ReadStatus = EncounterStatus.RequiresNear;
            resolver.TryReadNext(id, out var settle);
            Assert.That(settle.Phase, Is.EqualTo(EncounterPhase.Settle));
            Assert.That(resolver.Advance(settle, 2, out _), Is.EqualTo(EncounterStatus.RequiresNear));
            Assert.That(world.Transferred?.Ordinal, Is.EqualTo(2));
            Assert.That(resolver.CompleteNear(id), Is.True);
            Assert.That(resolver.TryReadNext(id, out _), Is.False);
        }

        [Test]
        public void SharedOwnerProducesIdenticalHitKeysAndFactsForEquivalentNearAndFarContact()
        {
            var far = new EncounterTestWorld();
            var near = new EncounterTestWorld();
            var resolver = Resolver(far);
            string id = resolver.Admit(new[] { far.Window() }, 0)["episode"];
            Advance(resolver, id, 0);
            var farReceipt = Advance(resolver, id, 1);
            var nearOrder = far.Orders.Single(order => order.Kind == EncounterEffectKind.ResolveImpact);
            var nearKey = near.CommitCanonicalOrder(farReceipt.Step, nearOrder);

            Assert.That(farReceipt.Effects.Single(), Is.EqualTo(nearKey));
            Assert.That(far.Hits.Single().Key, Is.EqualTo(near.Hits.Single().Key));
            Assert.That(far.Hits.Single().Health, Is.EqualTo(near.Hits.Single().Health));
            Assert.That(far.Hits.Single().Tick, Is.EqualTo(near.Hits.Single().Tick));
        }

        [Test]
        public void FailedOwnerFinalizationPreventsCheckpointAndRetryUntilWholeBoundaryRestores()
        {
            var world = new EncounterTestWorld { FailAfterEffect = true };
            var resolver = Resolver(world);
            string id = resolver.Admit(new[] { world.Window() }, 0)["episode"];
            Advance(resolver, id, 0);
            var restoredWorld = new EncounterTestWorld();
            var checkpoint = resolver.ForkCheckpoint(restoredWorld);
            resolver.TryReadNext(id, out var exchange);

            Assert.Throws<System.InvalidOperationException>(() => resolver.Advance(exchange, 1, out _));
            Assert.That(world.Hits, Has.Count.EqualTo(1));
            Assert.That(resolver.Advance(exchange, 1, out _), Is.EqualTo(EncounterStatus.Rejected));
            Assert.Throws<System.InvalidOperationException>(() => resolver.ForkCheckpoint(world));
            Advance(checkpoint, id, 1);
            Assert.That(restoredWorld.Hits, Has.Count.EqualTo(1));
        }

        [Test]
        [Category("UnityEngine")]
        public void CourierNeedsOwnReceiptBeforeRelayAndLossLeavesOnlyCommittedReceipts()
        {
            var world = new EncounterTestWorld();
            var resolver = Resolver(world);
            string encounter = resolver.Admit(new[] { world.Window() }, 0)["episode"];
            Advance(resolver, encounter, 0);
            Advance(resolver, encounter, 1);

            var channel = ScriptableObject.CreateInstance<ReportChannel>();
            try
            {
                // TODO(author) Synthetic check-in timing for C06 parity.
                JsonUtility.FromJsonOverwrite("{\"id\":\"courier\",\"delayTicks\":2,\"lifetimeTicks\":20}", channel);
                var delivery = new AgentReportDelivery(world, new[] { channel });
                var observer = new AgentId("guard");
                var courier = new AgentId("courier");
                var command = new AgentId("command");
                var evidence = new AgentEvidence("observation", AgentEvidenceKind.ConfirmedSighting, "sight",
                    observer, new AgentId("scout"), new AgentWorldPoint("region", Vector3.zero), 2,
                    StimulusChannel.Sight, 1, 1, 25);
                var report = new AgentReport("report", observer, evidence, null, null, 1, 25);

                Assert.That(delivery.TryQueue(new ReportDelivery("early", report, channel.Id, courier, command, 1,
                    new[] { observer })), Is.False);
                Assert.That(delivery.TryQueue(new ReportDelivery("first", report, channel.Id, observer, courier, 1, null)), Is.True);
                delivery.Step(1);
                delivery.Step(3);
                Assert.That(delivery.TryGetReceipt(report.ReportId, courier, out var first), Is.True);
                Assert.That(first.ReceivedTick, Is.EqualTo(3));
                Assert.That(delivery.TryQueue(new ReportDelivery("relay", report, channel.Id, courier, command, 3,
                    new[] { observer })), Is.True);
                Assert.That(delivery.CancelCourier(courier), Is.EqualTo(1));
                delivery.Step(6);
                Assert.That(delivery.TryGetReceipt(report.ReportId, courier, out _), Is.True);
                Assert.That(delivery.TryGetReceipt(report.ReportId, command, out _), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(channel);
            }
        }

        [Test]
        public void ResolverReleasesExpiredAndTerminalEpisodesWithoutCommittingEffects()
        {
            var world = new EncounterTestWorld { ReadStatus = EncounterStatus.Deferred };
            var resolver = Resolver(world);
            string id = resolver.Admit(new[] { world.Window(to: 2) }, 0)["episode"];
            resolver.TryReadNext(id, out var pending);
            Assert.That(resolver.Advance(pending, 0, out _), Is.EqualTo(EncounterStatus.Deferred));
            resolver.TryReadNext(id, out pending);
            Assert.That(resolver.Advance(pending, 2, out _), Is.EqualTo(EncounterStatus.Closed));
            Assert.That(world.Orders, Is.Empty);
            Assert.That(world.Hits, Is.Empty);

            var second = Resolver(world);
            id = second.Admit(new[] { world.Window() }, 0)["episode"];
            second.TryReadNext(id, out pending);
            second.EndAttempt();
            Assert.That(second.Advance(pending, 0, out _), Is.EqualTo(EncounterStatus.Closed));
        }

        private static AbstractEncounterResolver Resolver(EncounterTestWorld world) =>
            new("attempt", 42, new EncounterProfile("fixture", "r1", 1, 1, 1, 0, variance: 0), world);

        private static EncounterStepReceipt Advance(AbstractEncounterResolver resolver, string id, long tick)
        {
            Assert.That(resolver.TryReadNext(id, out var step), Is.True);
            Assert.That(resolver.Advance(step, tick, out var receipt), Is.EqualTo(EncounterStatus.Committed));
            return receipt;
        }
    }
}
