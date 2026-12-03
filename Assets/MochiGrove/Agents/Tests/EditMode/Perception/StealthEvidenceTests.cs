using System.Collections.Generic;
using System.Linq;
using MochiGrove.Agents.Runtime;
using MochiGrove.Agents.Tests.EditMode.Information;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using NUnit.Framework;
using UnityEngine;
using static MochiGrove.Agents.Tests.EditMode.Perception.StealthPerceptionFixture;

namespace MochiGrove.Agents.Tests.EditMode.Perception
{
    public sealed class StealthEvidenceTests
    {
        private static readonly AgentId Observer = new(Guard.InstanceId);
        private static readonly AgentId Recipient = new("commander");
        private static readonly AgentId Relay = new("relay");
        private static readonly AgentId Deceased = new("deceased");

        [Test]
        public void BirdClueAndBlockedBodyCannotProveDeathWhileQualifiedDirectBodySightCan()
        {
            var fixture = new StealthPerceptionFixture();
            var facts = new List<AgentEvidence>();
            var body = new SubjectRef(SubjectKind.Body, "body", 1);
            var perception = new AgentPerception(fixture.World, subject => new AgentId(subject.InstanceId),
                _ => fixture.Profile, (_, _) => AgentDetail.Near,
                (_, _) => new SightEvidenceProfile("fixture.body", default, 0, 0.5f, 0.5f));
            perception.Observed += facts.Add;

            fixture.World.Points[0] = Point(2, 0, 0, transmission: 0);
            perception.Scan(Guard, body, 0, 10);
            perception.SenseTrace(Guard, fixture.Trace("birds", StimulusChannel.Sight), 0);
            for (long tick = 10; tick <= 40; tick += 10) perception.Scan(Guard, body, tick, tick + 10);
            perception.PublishObservations();
            Assert.That(facts.Single().Kind, Is.EqualTo(AgentEvidenceKind.IndirectClue));

            var policy = Policy();
            try
            {
                var command = Command(policy);
                Assert.That(command.RecordCasualty(Death(fixture.World.Point)), Is.True);
                Assert.That(command.RecordCasualtyObservation(new CasualtyObservation("death", facts[0])), Is.False);

                fixture.World.Points[0] = Point(2, 0, 0);
                perception.InvalidateSight(body, 41);
                for (long tick = 41; tick <= 81; tick += 10) perception.Scan(Guard, body, tick, tick + 10);
                perception.PublishObservations();

                var direct = facts.Single(fact => fact.Kind == AgentEvidenceKind.UnidentifiedSight);
                Assert.That(command.RecordCasualtyObservation(new CasualtyObservation("death", direct)), Is.True);
                Assert.That(direct.Confidence01, Is.GreaterThanOrEqualTo(0.5f));
            }
            finally
            {
                Object.DestroyImmediate(policy);
            }
        }

        [TestCase(4, true)]
        [TestCase(9, false)]
        public void LocalCallMustReachTheCorrectRecipientAndCasualtyOrdersRespectTheWindow(long receiptTick,
            bool deploys)
        {
            var fixture = new StealthPerceptionFixture();
            var site = fixture.World.Point;
            var policy = Policy();
            var channel = ScriptableObject.CreateInstance<ReportChannel>();
            try
            {
                JsonUtility.FromJsonOverwrite("{\"id\":\"call\",\"rangeMeters\":2,\"lifetimeTicks\":20}", channel);
                var world = new ReportChannelTestWorld();
                world.Positions[Observer] = 0;
                world.Positions[Relay] = 1;
                world.Positions[Recipient] = 3;
                var reports = new AgentReportDelivery(world, new[] { channel });
                var command = Command(policy);
                var deployed = new List<SearchOrder>();
                command.SearchDeployed += deployed.Add;
                Assert.That(command.RecordCasualty(Death(site)), Is.True);
                var store = new BodyEvidenceStore();
                Assert.That(store.TryCreateBody(Death(site), Body(site, 0, BodyDisposition.AtRest)), Is.True);
                Assert.That(store.TryCreateBody(Death(site), Body(site, 0, BodyDisposition.AtRest)), Is.False);

                var evidence = new AgentEvidence("saw-body", AgentEvidenceKind.UnidentifiedSight, "fixture.body",
                    Observer, default, site, 0, StimulusChannel.Sight, 0.8f, 1, 30);
                Assert.That(command.RecordCasualtyObservation(new CasualtyObservation("death", evidence)), Is.True);
                var message = new AgentReport("report", Observer, evidence, null, null, 1, 30);
                Assert.That(reports.TryQueue(new ReportDelivery("first-hop", message, "call", Observer, Relay, 1, null)),
                    Is.True);
                world.Interrupted = true;
                reports.Step(1);
                Assert.That(reports.TryGetReceipt("report", Relay, out _), Is.False);
                world.Interrupted = false;
                reports.Step(2);
                Assert.That(reports.TryGetReceipt("report", Relay, out _), Is.True);
                Assert.That(reports.TryQueue(new ReportDelivery("last-hop", message, "call", Relay, Recipient, 3,
                    new[] { Observer })), Is.True);
                world.Positions[Recipient] = 10;
                reports.Step(3);
                Assert.That(reports.TryGetReceipt("report", Recipient, out _), Is.False);
                world.Positions[Recipient] = 3;
                reports.Step(receiptTick);
                Assert.That(reports.TryGetReceipt("report", Recipient, out var receipt), Is.True);
                Assert.That(command.AcceptReceipt("node", receipt), Is.True);
                Assert.That(command.AcceptReceipt("node", receipt), Is.False);
                command.Step(receiptTick + 1);
                Assert.That(deployed.Count, Is.EqualTo(deploys ? 1 : 0));

                var hidden = new AgentWorldPoint("region", Vector3.right * 10);
                Assert.That(store.TryUpdateBody(Body(hidden, 1, BodyDisposition.AtRest), 0), Is.True);
                Assert.That(store.TryUpdateBody(Body(hidden, 2, BodyDisposition.Destroyed), 1), Is.True);
                var restored = AgentReportDelivery.Restore(reports.CaptureSnapshot(), world, new[] { channel });
                Assert.That(restored.TryGetReceipt("report", Recipient, out var retained), Is.True);
                Assert.That(retained.Delivery.Report.OriginalObserver, Is.EqualTo(Observer));
                Assert.That(retained.Delivery.Report.Evidence.Value.Location, Is.EqualTo(site));
                Assert.That(retained.Delivery.Report.Evidence.Value.ObservedTick, Is.EqualTo(1));
            }
            finally
            {
                Object.DestroyImmediate(channel);
                Object.DestroyImmediate(policy);
            }
        }

        [Test]
        public void TitanSightingAndCasualtyReceiptsDeployIndependentOrdersAcrossReplay()
        {
            var site = new AgentWorldPoint("region", Vector3.zero);
            var policy = Policy();
            try
            {
                var command = Command(policy);
                var deployed = new List<SearchOrder>();
                command.SearchDeployed += deployed.Add;
                var titan = new AgentEvidence("titan", AgentEvidenceKind.ConfirmedSighting, "fixture.titan",
                    Observer, new AgentId("titan"), site, 0, StimulusChannel.Sight, 1, 1, 30);
                var body = new AgentEvidence("body", AgentEvidenceKind.UnidentifiedSight, "fixture.body",
                    Relay, default, site, 0, StimulusChannel.Sight, 1, 2, 30);
                Assert.That(command.RecordFirsthandSighting(titan), Is.True);
                Assert.That(command.RecordCasualty(Death(site)), Is.True);
                Assert.That(command.RecordCasualtyObservation(new CasualtyObservation("death", body)), Is.True);

                var titanReceipt = Receipt("titan-report", titan, 3);
                var casualtyReceipt = Receipt("casualty-report", body, 4);
                Assert.That(command.AcceptReceipt("node", titanReceipt), Is.True);
                Assert.That(command.AcceptReceipt("node", casualtyReceipt), Is.True);
                Assert.That(command.AcceptReceipt("node", titanReceipt), Is.False);
                command.Step(5);
                command.Step(5);

                Assert.That(deployed.Count, Is.EqualTo(2));
                Assert.That(deployed.Select(order => order.IncidentId).Distinct().Count(), Is.EqualTo(2));
                Assert.That(deployed.Select(order => order.DeployTick), Is.EqualTo(new long[] { 4, 5 }));
            }
            finally
            {
                Object.DestroyImmediate(policy);
            }
        }

        private static ReportReceipt Receipt(string id, in AgentEvidence evidence, long tick)
        {
            var report = new AgentReport(id, evidence.Observer, evidence, null, null, evidence.ObservedTick, 30);
            return new ReportReceipt(new ReportDelivery(id, report, "fixture.call", evidence.Observer,
                Recipient, tick, null), tick);
        }

        private static SearchPolicy Policy()
        {
            var policy = ScriptableObject.CreateInstance<SearchPolicy>();
            JsonUtility.FromJsonOverwrite(
                "{\"incidentWindowTicks\":10,\"casualtyReportWindowTicks\":5,\"deploymentDelayTicks\":1," +
                "\"minimumEvidenceConfidence\":0.5,\"searchSightingTypeIds\":[\"fixture.titan\"]," +
                "\"casualtyEvidenceTypeIds\":[\"fixture.body\"]}", policy);
            return policy;
        }

        private static AgentCommand Command(SearchPolicy policy) =>
            new(policy, new[] { new CommandNode("node", Recipient, "post", new[] { "unit" }) }, (_, _) => true,
                _ => true, _ => "area");

        private static CasualtyFact Death(in AgentWorldPoint site) => new("death", Deceased, "unit", "area", "body", site, 0);

        private static BodyEvidence Body(in AgentWorldPoint site, long revision, BodyDisposition disposition) =>
            new("body", Deceased, site, Quaternion.identity, 50, "body.material", "loot", disposition, default, null, revision);
    }
}
