using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.Agents.Tests.EditMode.Information
{
    public sealed class AgentCommandTests
    {
        private static readonly AgentId Witness = new("witness");
        private static readonly AgentId Commander = new("commander");
        private static readonly AgentId Subject = new("subject");
        private static readonly AgentWorldPoint DeathSite = new("region", Vector3.zero);
        private static readonly AgentWorldPoint AssignedArea = new("region", Vector3.right * 20);
        private static readonly CommandNode Node = new("node", Commander, "site", new[] { "unit" });
        private SearchPolicy policy;
        private AgentCommand command;
        private List<SearchOrder> decisions;
        private List<SearchOrder> deployed;
        private bool relaySecure;

        [SetUp]
        public void SetUp()
        {
            policy = ScriptableObject.CreateInstance<SearchPolicy>();
            JsonUtility.FromJsonOverwrite(
                "{\"incidentWindowTicks\":10,\"casualtyReportWindowTicks\":10,\"deploymentDelayTicks\":3," +
                "\"minimumEvidenceConfidence\":0.5,\"searchSightingTypeIds\":[\"sighting\"]," +
                "\"casualtyEvidenceTypeIds\":[\"body-trace\",\"witnessed-death\"]}", policy);
            relaySecure = false;
            command = new AgentCommand(policy, new[] { Node }, EligibleWitness, VerifySecureRelay, ResolveArea);
            decisions = new List<SearchOrder>();
            deployed = new List<SearchOrder>();
            command.SearchDecided += decisions.Add;
            command.SearchDeployed += deployed.Add;
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(policy);

        [Test]
        public void UnreportedMassLossRecordsThresholdAndUsesMissedCheckInArea()
        {
            IAgentCommand service = command;
            for (var i = 1; i <= 9; i++)
                Assert.That(service.RecordCasualty(Death(i, i)), Is.True);
            Assert.That(service.RecordCasualty(Death(9, 9)), Is.False);
            Assert.That(command.TryGetMassThreshold("death-1", out _), Is.False);
            service.Step(9);
            Assert.That(service.RecordCasualty(Death(10, 10)), Is.True);
            Assert.That(command.TryGetMassThreshold("death-1", out var threshold), Is.True);
            Assert.That(threshold, Is.EqualTo(10));
            service.Step(11);
            Assert.That(decisions, Is.Empty);

            Assert.That(service.RecordMissedCheckIn(CheckIn("wrong-area", DeathSite, 12)), Is.True);
            service.Step(12);
            Assert.That(decisions, Is.Empty);
            Assert.That(service.RecordMissedCheckIn(CheckIn("late", AssignedArea, 14)), Is.True);
            Assert.That(service.RecordMissedCheckIn(CheckIn("late", AssignedArea, 14)), Is.False);
            service.Step(14);
            Assert.That(decisions.Count, Is.EqualTo(1));
            Assert.That(deployed, Is.Empty);
            Assert.That(decisions[0].TriggerTick, Is.EqualTo(10));
            Assert.That(decisions[0].DecisionTick, Is.EqualTo(14));
            Assert.That(decisions[0].DeployTick, Is.EqualTo(17));
            Assert.That(decisions[0].BelievedArea.Position, Is.EqualTo(AssignedArea.Position));
            service.Step(17);
            service.Step(18);
            Assert.That(deployed.Count, Is.EqualTo(1));
        }

        [Test]
        public void SeparateAreaUnitAndWindowCannotPadAnIncident()
        {
            for (var i = 1; i <= 5; i++)
                Assert.That(command.RecordCasualty(Death(i, 1)), Is.True);
            for (var i = 6; i <= 10; i++)
                Assert.That(command.RecordCasualty(Death(i, 2, area: "other-area")), Is.True);
            for (var i = 11; i <= 15; i++)
                Assert.That(command.RecordCasualty(Death(i, 3, unit: "other-unit")), Is.True);
            for (var i = 16; i <= 20; i++)
                Assert.That(command.RecordCasualty(Death(i, 11)), Is.True);

            Assert.That(command.TryGetMassThreshold("death-1", out _), Is.False);
            Assert.That(command.TryGetMassThreshold("death-16", out _), Is.False);
            var checkIn = CheckIn("late", AssignedArea, 13);
            Assert.That(command.RecordMissedCheckIn(checkIn), Is.True);
            command.Step(30);

            Assert.That(command.TryGetMissedCheckIn("late", out _), Is.True);
            Assert.That(decisions, Is.Empty);
            Assert.That(deployed, Is.Empty);
        }

        [Test]
        public void BodyDiscoveryMustReachCommandAndSurvivesLaterDestruction()
        {
            var death = Death(1, 1);
            var store = new BodyEvidenceStore();
            var body = new BodyEvidence(death.BodyId, death.Deceased, death.Location, Quaternion.identity,
                20, "intact", "loot", BodyDisposition.AtRest, default, null, 0);
            Assert.That(store.TryCreateBody(death, body), Is.True);
            Assert.That(command.RecordCasualty(death), Is.True);
            var field = new AgentTraceField();
            field.Publish(new AgentTrace("body-trace-id", "body-trace", DeathSite, death.Deceased,
                1, 1, 4, StimulusChannel.Sight, 1, 10, 1));
            var query = new AgentTraceQuery(DeathSite, 10, StimulusChannel.Sight, 3, 1);
            Assert.That(field.TryObserve("body-trace-id", query, "discovered", Witness, DeathSite, 2, .9f, out _),
                Is.False);
            Assert.That(field.TrySetCover("body-trace-id", 0, 3), Is.True);
            Assert.That(field.TryObserve("body-trace-id", query, "discovered", Witness, DeathSite, 2, .9f, out var clue),
                Is.True);
            Assert.That(command.RecordFirsthandSighting(clue), Is.False);
            Assert.That(command.RecordCasualtyObservation(new CasualtyObservation(death.DeathId, clue)), Is.True);
            Assert.That(command.RecordCasualtyObservation(new CasualtyObservation(death.DeathId, clue)), Is.False);
            command.Step(4);
            Assert.That(decisions, Is.Empty);
            Assert.That(store.TryUpdateBody(new BodyEvidence(body.BodyId, body.Deceased, DeathSite,
                Quaternion.identity, 0, "burned", body.LootContainerId, BodyDisposition.Destroyed, default, null, 1),
                0), Is.True);
            Assert.That(command.AcceptReceipt("node", Receipt("wrong-endpoint", clue, 8, new AgentId("bystander"))),
                Is.False);

            var received = Receipt("to-command", clue, 11, Commander);
            Assert.That(command.AcceptReceipt("node", received), Is.True);
            Assert.That(command.AcceptReceipt("node", received), Is.False);
            command.Step(11);

            Assert.That(decisions.Count, Is.EqualTo(1));
            Assert.That(decisions[0].TriggerId, Is.EqualTo("to-command"));
            Assert.That(decisions[0].TriggerTick, Is.EqualTo(3));
            Assert.That(decisions[0].DecisionTick, Is.EqualTo(11));
            Assert.That(command.TryGetCasualty(death.DeathId, out _), Is.True);
        }

        [TestCase(11, true)]
        [TestCase(12, false)]
        public void FirsthandCasualtyReportWindowIsInclusive(long receiveTick, bool shouldDecide)
        {
            var death = Death(1, 1);
            var sight = Evidence("witnessed", AgentEvidenceKind.UnidentifiedSight, "witnessed-death", Witness, 1);
            Assert.That(command.RecordCasualty(death), Is.True);
            Assert.That(command.RecordCasualtyObservation(new CasualtyObservation(death.DeathId, sight)), Is.True);
            Assert.That(command.AcceptReceipt("node", Receipt("report", sight, receiveTick, Commander)), Is.True);
            command.Step(receiveTick);
            Assert.That(decisions.Count, Is.EqualTo(shouldDecide ? 1 : 0));
        }

        [Test]
        public void ForgedSightAndUnlinkedClueCannotStartSearch()
        {
            var visible = Evidence("visible", AgentEvidenceKind.ConfirmedSighting, "sighting", Witness, 2, Subject);
            var clue = Evidence("unlinked", AgentEvidenceKind.IndirectClue, "body-trace", Witness, 2);
            Assert.That(command.RecordCasualty(Death(1, 1)), Is.True);
            Assert.That(command.AcceptReceipt("node", Receipt("unregistered", visible, 4, Commander)), Is.True);
            Assert.That(command.AcceptReceipt("node", Receipt("unlinked", clue, 5, Commander)), Is.True);
            command.Step(5);
            Assert.That(decisions, Is.Empty);

            Assert.That(command.RecordFirsthandSighting(visible), Is.True);
            var changedClaim = Evidence("visible", AgentEvidenceKind.ConfirmedSighting, "sighting", Witness, 2,
                new AgentId("another-subject"));
            Assert.That(command.AcceptReceipt("node", Receipt("changed-claim", changedClaim, 6, Commander)), Is.True);
            command.Step(6);
            Assert.That(decisions, Is.Empty);
            Assert.That(command.AcceptReceipt("node", Receipt("original", visible, 7, Commander)), Is.True);
            command.Step(7);
            Assert.That(decisions.Count, Is.EqualTo(1));
            Assert.That(decisions[0].TriggerTick, Is.EqualTo(2));
            Assert.That(decisions[0].DecisionTick, Is.EqualTo(7));
        }

        [Test]
        public void SecureRelayRecordsEscapeBeforeAnIndependentCommandReceipt()
        {
            var sight = Evidence("observed", AgentEvidenceKind.ConfirmedSighting, "sighting", Witness, 2, Subject);
            var unauthorized = Evidence("other", AgentEvidenceKind.ConfirmedSighting, "sighting", Commander, 2, Subject);
            Assert.That(command.RecordFirsthandSighting(unauthorized), Is.False);
            Assert.That(command.RecordFirsthandSighting(sight), Is.True);
            var escape = new SecureEscapeFact("escape", sight, "relay", 4);
            Assert.That(command.RecordSecureEscape(escape), Is.False);
            relaySecure = true;
            Assert.That(command.RecordSecureEscape(escape), Is.True);
            Assert.That(command.RecordSecureEscape(new SecureEscapeFact("repeat", sight, "relay", 5)), Is.False);
            command.Step(5);
            Assert.That(command.TryGetSecureEscape("escape", out var recorded), Is.True);
            Assert.That(recorded.EscapeTick, Is.EqualTo(4));
            Assert.That(decisions, Is.Empty);

            Assert.That(command.AcceptReceipt("node", Receipt("sighting-report", sight, 6, Commander)), Is.True);
            command.Step(9);
            Assert.That(decisions.Count, Is.EqualTo(1));
            Assert.That(deployed.Count, Is.EqualTo(1));
            Assert.That(deployed[0].DeployTick, Is.EqualTo(9));
        }

        [Test]
        public void RestoreKeepsDecisionAndDeploysOnlyOnceAtTheOriginalTick()
        {
            var sight = Evidence("observed", AgentEvidenceKind.ConfirmedSighting, "sighting", Witness, 2, Subject);
            Assert.That(command.RecordFirsthandSighting(sight), Is.True);
            relaySecure = true;
            Assert.That(command.RecordSecureEscape(new SecureEscapeFact("gate", sight, "node", 4)), Is.True);
            command.Step(4);
            Assert.That(decisions.Count, Is.EqualTo(1));
            Assert.That(deployed, Is.Empty);

            relaySecure = false;
            var restored = AgentCommand.Restore(command.CaptureSnapshot(), policy, new[] { Node }, EligibleWitness,
                VerifySecureRelay, ResolveArea);
            restored.SearchDecided += decisions.Add;
            restored.SearchDeployed += deployed.Add;
            Assert.That(restored.TryGetSecureEscape("gate", out _), Is.True);
            Assert.That(restored.AcceptReceipt("node", Receipt("after-escape", sight, 5, Commander)), Is.True);
            restored.Step(6);
            Assert.That(deployed, Is.Empty);
            restored.Step(7);
            restored.Step(8);
            Assert.That(decisions.Count, Is.EqualTo(1));
            Assert.That(deployed.Count, Is.EqualTo(1));
            Assert.That(deployed[0].TriggerTick, Is.EqualTo(2));
            Assert.That(deployed[0].DecisionTick, Is.EqualTo(4));
            Assert.That(deployed[0].DeployTick, Is.EqualTo(7));
        }

        [Test]
        public void DelayedDeliveryFeedsCommandOnlyWhenTheActualReceiptCommits()
        {
            var channel = ScriptableObject.CreateInstance<ReportChannel>();
            try
            {
                JsonUtility.FromJsonOverwrite("{\"id\":\"test-channel\",\"rangeMeters\":12,\"delayTicks\":2," +
                    "\"lifetimeTicks\":10}", channel);
                var world = new ReportChannelTestWorld();
                world.Positions.Add(Witness, 0);
                world.Positions.Add(Commander, 4);
                var delivery = new AgentReportDelivery(world, new[] { channel });
                delivery.Received += receipt => Assert.That(command.AcceptReceipt("node", receipt), Is.True);

                var death = Death(1, 1);
                var proof = Evidence("firsthand", AgentEvidenceKind.UnidentifiedSight, "witnessed-death", Witness, 2);
                Assert.That(command.RecordCasualty(death), Is.True);
                Assert.That(command.RecordCasualtyObservation(new CasualtyObservation(death.DeathId, proof)), Is.True);
                Assert.That(delivery.TryQueue(Receipt("message", proof, 4, Commander).Delivery), Is.True);
                delivery.Step(2);
                delivery.Step(3);
                command.Step(3);
                Assert.That(decisions, Is.Empty);
                delivery.Step(4);
                command.Step(4);
                Assert.That(decisions.Count, Is.EqualTo(1));
                Assert.That(decisions[0].DecisionTick, Is.EqualTo(4));
                Assert.That(command.TryGetReceipt("message", out var received), Is.True);
                Assert.That(received.Delivery.Report.OriginalObserver, Is.EqualTo(Witness));
            }
            finally { Object.DestroyImmediate(channel); }
        }

        private static bool EligibleWitness(AgentId observer, long tick) => observer.Equals(Witness);

        private bool VerifySecureRelay(SecureEscapeFact escape) =>
            relaySecure && (escape.SecuredAtNodeId == "relay" || escape.SecuredAtNodeId == "node");

        private static string ResolveArea(RoutineCheckIn checkIn) =>
            checkIn.AssignedArea.Position.Equals(AssignedArea.Position) ? "area" : "other-area";

        private static CasualtyFact Death(int id, long tick, string area = "area", string unit = "unit") =>
            new($"death-{id}", new AgentId($"deceased-{id}"), unit, area, $"body-{id}", DeathSite, tick);

        private static RoutineCheckIn CheckIn(string id, in AgentWorldPoint area, long missed) =>
            new(id, Witness, "unit", "node", "routine", "block", area, missed - 1, missed);

        private static AgentEvidence Evidence(string id, AgentEvidenceKind kind, string type, AgentId observer,
            long tick, AgentId subject = default) =>
            new(id, kind, type, observer, subject, DeathSite, 2, StimulusChannel.Sight, .9f, tick, tick + 4);

        private static ReportReceipt Receipt(string id, in AgentEvidence evidence, long tick, AgentId recipient)
        {
            var report = new AgentReport(id, evidence.Observer, evidence, null, null, evidence.ObservedTick, 30);
            return new ReportReceipt(new ReportDelivery(id, report, "test-channel", evidence.Observer, recipient,
                evidence.ObservedTick, null), tick);
        }
    }
}
