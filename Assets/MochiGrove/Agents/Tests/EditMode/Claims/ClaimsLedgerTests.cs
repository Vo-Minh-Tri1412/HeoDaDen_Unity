using MochiGrove.Agents.Runtime;
using MochiGrove.Agents.Runtime.Claims;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.Agents.Tests.EditMode.Claims
{
    public sealed class ClaimsLedgerTests
    {
        private static readonly AgentId Tuxedo = new("tuxedo");
        private static readonly AgentId Tabby = new("tabby");
        private static readonly AgentId Teacher = new("teacher");
        private static readonly AgentWorldPoint Site = new("forest", Vector3.one);
        private const TrustBehaviour Hooks = TrustBehaviour.Verify | TrustBehaviour.StayClose | TrustBehaviour.FewerFarTasks;

        [Test]
        public void SealedOrMisdeliveredKnowledgeDoesNotExposeTheLie()
        {
            var ledger = Create();
            var sighting = Sight(Teacher, Tuxedo);
            Assert.That(ReceivedClaimEvidence.TryObserve(sighting, Tuxedo, "deal", 4, out var indirectToTabby), Is.True);
            Assert.That(ledger.Receive(indirectToTabby, 8), Is.Zero);
            Assert.That(ledger.ReadTrust(Tabby, Tuxedo, out var behaviour), Is.EqualTo(70));
            Assert.That(behaviour, Is.EqualTo(TrustBehaviour.None));

            Assert.That(ReceivedClaimEvidence.TryReceive(Deliver(sighting, 12), Tuxedo, "deal", 4, out var toTabby), Is.True);
            Assert.That(ledger.Receive(toTabby, 11), Is.Zero);
            Assert.That(ledger.Receive(toTabby, 12), Is.EqualTo(1));
            Assert.That(ledger.ReadTrust(Tabby, Tuxedo, out behaviour), Is.EqualTo(40));
            Assert.That(behaviour, Is.EqualTo(Hooks));
            Assert.That(ledger.ReadTrust(Teacher, Tuxedo, out _), Is.EqualTo(70));
            Assert.That(ledger.TryReadExposure("denial", out var exposure), Is.True);
            Assert.That(exposure.EvidenceId, Is.EqualTo("delivery"));
        }

        [Test]
        public void OnlyStrongEnoughEvidenceAboutTheSamePastFactContradictsTheStatement()
        {
            var ledger = Create();
            Assert.That(ledger.Receive(Observe(Sight(Tabby, Tuxedo, 0.5f)), 8), Is.Zero);
            Assert.That(ledger.Receive(Observe(Sight(Tabby, Teacher)), 8), Is.Zero);
            Assert.That(ledger.Receive(Observe(Sight(Tabby, Tuxedo), scope: "other-deal"), 8), Is.Zero);
            Assert.That(ledger.Receive(Observe(Sight(Tabby, Tuxedo), occurredAt: 7), 8), Is.Zero);
            Assert.That(ledger.Receive(Observe(Sight(Tabby, Tuxedo), occurredAt: 0), 8), Is.Zero);
            Assert.That(ledger.Receive(Observe(Sight(Tabby, Tuxedo)), 8), Is.EqualTo(1));
        }

        [Test]
        public void RestorePreservesPendingClaimsAndExposesAReceivedContradictionOnce()
        {
            var ledger = Restore(Create(), 6);
            var observed = Observe(Sight(Tabby, Tuxedo));
            Assert.That(ledger.Receive(observed, 8), Is.EqualTo(1));
            ledger = Restore(ledger, 8);
            int events = 0;
            ledger.Exposed += _ => events++;
            Assert.That(ledger.Receive(observed, 9), Is.Zero);
            Assert.That(events, Is.Zero);
            Assert.That(ledger.ReadTrust(Tabby, Tuxedo, out _), Is.EqualTo(40));
        }

        [Test]
        public void ExpiredOrUnrelatedReportCannotCreateAReceipt()
        {
            var sighting = Sight(Teacher, Tuxedo);
            Assert.That(ReceivedClaimEvidence.TryReceive(Deliver(sighting, 25), Tuxedo, "deal", 4, out _), Is.False);
            Assert.That(ReceivedClaimEvidence.TryObserve(sighting, Teacher, "deal", 4, out _), Is.False);
        }

        private static ClaimsLedger Create()
        {
            var ledger = new ClaimsLedger("attempt", (_, _) => new TrustPolicy(70, 40, Hooks));
            // TODO(author) This denial, threshold and penalty are fixtures.
            var definition = new ClaimDefinition("deal-denial",
                new EvidenceCriterion("deal-evidence", AgentEvidenceKind.ConfirmedSighting, 0.8f), 30);
            Assert.That(ledger.TryRecord("denial", Tuxedo, Tabby, Tuxedo, definition, "deal", 1, 6, 6), Is.True);
            return ledger;
        }

        private static ClaimsLedger Restore(ClaimsLedger ledger, long tick)
        {
            var restored = new ClaimsLedger("attempt", (_, _) => new TrustPolicy(70, 40, Hooks));
            restored.RestoreSection(JsonUtility.FromJson<ClaimsSaveSection>(JsonUtility.ToJson(ledger.CaptureSection())), tick);
            return restored;
        }

        private static AgentEvidence Sight(AgentId observer, AgentId subject, float confidence = 1f) => new(
            "sighting", AgentEvidenceKind.ConfirmedSighting, "deal-evidence", observer, subject, Site,
            0, StimulusChannel.Sight, confidence, 8, 10);

        private static ReceivedClaimEvidence Observe(in AgentEvidence sighting, string scope = "deal", long occurredAt = 4)
        {
            Assert.That(ReceivedClaimEvidence.TryObserve(sighting, sighting.RecognizedSubject, scope, occurredAt, out var receipt), Is.True);
            return receipt;
        }

        private static ReportReceipt Deliver(in AgentEvidence sighting, long tick)
        {
            var report = new AgentReport("report", Teacher, sighting, null, null, 8, 25);
            var delivery = new ReportDelivery("delivery", report, "channel", Teacher, Tabby, 9, null);
            return new ReportReceipt(delivery, tick);
        }
    }
}
