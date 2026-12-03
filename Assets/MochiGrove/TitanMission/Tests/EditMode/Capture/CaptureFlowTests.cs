using System;
using MochiGrove.Agents.Runtime;
using MochiGrove.Agents.Runtime.Wanted;
using MochiGrove.TitanMission.Runtime.Capture;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.TitanMission.Tests.EditMode.Capture
{
    public sealed class CaptureFlowTests
    {
        private static readonly AgentId Subject = new("traveller");
        private static readonly AgentId Guard = new("escort");
        private static readonly CaptureEncounter Restrained =
            new(PostAlertLevel.C3, SubjectKnowledgeLevel.K2, true, true, false, false, true);

        [TestCase(PostAlertLevel.C0, SubjectKnowledgeLevel.K2, true, true, true, false, CaptureReason.None)]
        [TestCase(PostAlertLevel.C1, SubjectKnowledgeLevel.K2, true, true, true, false, CaptureReason.None)]
        [TestCase(PostAlertLevel.C2, SubjectKnowledgeLevel.K2, true, true, true, false, CaptureReason.None)]
        [TestCase(PostAlertLevel.C3, SubjectKnowledgeLevel.K2, true, true, false, false, CaptureReason.CheckpointDescription)]
        [TestCase(PostAlertLevel.C3, SubjectKnowledgeLevel.K0, true, false, true, false, CaptureReason.CheckpointCargo)]
        [TestCase(PostAlertLevel.C3, SubjectKnowledgeLevel.K2, false, true, false, false, CaptureReason.CommandDescription)]
        [TestCase(PostAlertLevel.C3, SubjectKnowledgeLevel.K2, false, false, true, false, CaptureReason.None)]
        [TestCase(PostAlertLevel.C3, SubjectKnowledgeLevel.K1, true, false, false, false, CaptureReason.None)]
        [TestCase(PostAlertLevel.C0, SubjectKnowledgeLevel.K3, false, false, false, true, CaptureReason.ConfirmedSubject)]
        [TestCase(PostAlertLevel.C0, SubjectKnowledgeLevel.K3, false, false, false, false, CaptureReason.None)]
        public void SoldierRulesDecideGroundsForRestraint(PostAlertLevel alert, SubjectKnowledgeLevel k,
            bool atCheckpoint, bool matches, bool cargo, bool identified, CaptureReason expected)
        {
            var encounter = new CaptureEncounter(alert, k, atCheckpoint, matches, cargo, identified, false);
            Assert.That(CaptureRules.Decide(encounter), Is.EqualTo(expected));
        }

        [Test]
        public void GreyOutFollowsPhysicalRestraintAndFreezesNearestReachableRoute()
        {
            var flow = new CaptureFlow(Subject, new CapturePolicy());
            var unrestrained = new CaptureEncounter(PostAlertLevel.C3, SubjectKnowledgeLevel.K2,
                true, true, false, false, false);
            var routes = new[] { Route("far", 300), Route("east", 150), Route("central", 150), default };

            Assert.That(flow.TryCapture(1, unrestrained, routes), Is.False);
            Assert.That(flow.TryCapture(1, Restrained, Array.Empty<CaptureRoute>()), Is.False);
            Assert.That(flow.State.Phase, Is.EqualTo(CapturePhase.Free));
            Assert.That(flow.TryCapture(1, Restrained, routes), Is.True);
            Assert.That(flow.State.Phase, Is.EqualTo(CapturePhase.GreyOut));
            Assert.That(flow.State.Route.PostId, Is.EqualTo("central"));
            Assert.That(flow.State.Route.CageId, Is.EqualTo("cage-central"));
            Assert.That(flow.State.Route.CartId, Is.EqualTo("cart-central"));
            Assert.That(flow.State.Route.GuardAt(0), Is.EqualTo(Guard));
            Assert.That(flow.TryAdvance(1, 23), Is.False);

            Assert.That(flow.TryStartTransport(1), Is.True);
            Assert.That(flow.TryAdvance(1, 23), Is.True);
            Assert.That(flow.TryAdvance(1, 22), Is.False);
            Assert.That(flow.TryAdvance(1, 151), Is.False);
            Assert.That(flow.State.ProgressMeters, Is.EqualTo(23));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void CompanionRescueLeavesHerWoundedEvenWhenEscapeFails(bool succeeded)
        {
            var fake = new CaptureCompanionFake { Decision = CaptureIntervention.Rescue };
            var flow = BeginTransport(new CapturePolicy(), fake);

            Assert.That(flow.TryPlanIntervention(1), Is.True);
            Assert.That(fake.Seen.Subject, Is.EqualTo(Subject));
            Assert.That(flow.State.InterventionPending, Is.True);
            Assert.That(flow.TryResolveIntervention(2, succeeded), Is.False);
            Assert.That(flow.TryResolveIntervention(1, succeeded), Is.True);
            Assert.That(flow.State.CompanionWoundedAndDeparted, Is.True);
            Assert.That(flow.State.Phase, Is.EqualTo(succeeded ? CapturePhase.Escaped : CapturePhase.Transport));
            Assert.That(flow.State.IsNearWanted, Is.EqualTo(succeeded));
            Assert.That(flow.TryPlanIntervention(1), Is.False);
            Assert.That(flow.TryResolveIntervention(1, succeeded), Is.False);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void CompanionAttackPresentsTheEscortAndHostReportsLethality(bool succeeded)
        {
            var fake = new CaptureCompanionFake();
            var flow = BeginTransport(new CapturePolicy(), fake);
            Assert.That(flow.TryPlanIntervention(1), Is.False);
            fake.Decision = CaptureIntervention.Attack;

            Assert.That(flow.TryPlanIntervention(1), Is.True);
            Assert.That(flow.State.Intervention, Is.EqualTo(CaptureIntervention.Attack));
            Assert.That(fake.Seen.Route.GuardAt(0), Is.EqualTo(Guard));
            Assert.That(flow.TryResolveIntervention(1, succeeded), Is.True);
            Assert.That(flow.State.Phase, Is.EqualTo(succeeded ? CapturePhase.Killed : CapturePhase.Transport));
            Assert.That(flow.State.CompanionWoundedAndDeparted, Is.False);
            Assert.That(flow.State.IsNearWanted, Is.False);
        }

        [Test]
        public void UnrescuedPrisonerIsDetainedAtTheCommittedPostByDefault()
        {
            var flow = BeginTransport(new CapturePolicy(), new CaptureCompanionFake());
            Assert.That(flow.TrySelfEscape(1), Is.False);
            Assert.That(flow.TryPlanIntervention(1), Is.False);
            Assert.That(flow.TryArrive(1, "elsewhere"), Is.False);
            Assert.That(flow.TryArrive(1, "central"), Is.True);
            Assert.That(flow.TryArrive(1, "central"), Is.False);
            Assert.That(flow.State.Phase, Is.EqualTo(CapturePhase.Detained));
            Assert.That(flow.State.ProgressMeters, Is.EqualTo(flow.State.Route.DistanceMeters));
            Assert.That(flow.State.IsNearWanted, Is.False);
        }

        [Test]
        public void AlternateArrivalHandsOffAndAuthorizedEscapeMakesSubjectNearWanted()
        {
            var policy = new CapturePolicy(CaptureArrival.HandOff, allowSelfEscape: true);
            var flow = BeginTransport(policy);
            Assert.That(flow.TryArrive(1, "central"), Is.True);
            Assert.That(flow.State.Phase, Is.EqualTo(CapturePhase.ArrivalHandoff));

            Assert.That(flow.TrySelfEscape(1), Is.True);
            Assert.That(flow.State.WantedPostId, Is.EqualTo("central"));
            Assert.That(flow.TryCapture(1, Restrained, new[] { Route("later", 10) }), Is.False);
            Assert.That(flow.TryCapture(2, Restrained, new[] { Route("later", 10) }), Is.True);
            Assert.That(flow.TryStartTransport(1), Is.False);
            Assert.That(flow.State.IsNearWanted, Is.True);
        }

        [Test]
        public void ArrivalClosesARescueOpportunityWhenTheActionDidNotFinish()
        {
            var fake = new CaptureCompanionFake { Decision = CaptureIntervention.Rescue };
            var flow = BeginTransport(new CapturePolicy(), fake);
            Assert.That(flow.TryPlanIntervention(1), Is.True);

            Assert.That(flow.TryArrive(1, "central"), Is.True);
            Assert.That(flow.State.InterventionPending, Is.False);
            Assert.That(flow.TryResolveIntervention(1, true), Is.False);
            Assert.That(flow.State.CompanionWoundedAndDeparted, Is.False);
        }

        [Test]
        public void ContinueDuringGreyOutAndOnTheCartRetainsRouteAndPendingRescue()
        {
            var policy = new CapturePolicy();
            var fake = new CaptureCompanionFake { Decision = CaptureIntervention.Rescue };
            var flow = new CaptureFlow(Subject, policy, fake);
            Assert.That(flow.TryCapture(1, Restrained, new[] { Route("central", 200) }), Is.True);

            flow = Continue(flow, policy, fake);
            Assert.That(flow.State.Phase, Is.EqualTo(CapturePhase.GreyOut));
            Assert.That(flow.State.Route.GuardAt(0), Is.EqualTo(Guard));
            Assert.That(flow.TryStartTransport(1), Is.True);
            Assert.That(flow.TryAdvance(1, 80), Is.True);
            Assert.That(flow.TryPlanIntervention(1), Is.True);

            flow = Continue(flow, policy, fake);
            Assert.That(flow.State.ProgressMeters, Is.EqualTo(80));
            Assert.That(flow.State.InterventionPending, Is.True);
            Assert.That(flow.TryPlanIntervention(1), Is.False);
            Assert.That(flow.TryResolveIntervention(1, true), Is.True);

            flow = Continue(flow, policy, fake);
            Assert.That(flow.State.Phase, Is.EqualTo(CapturePhase.Escaped));
            Assert.That(flow.State.WantedPostId, Is.EqualTo("central"));
            Assert.That(flow.State.CompanionWoundedAndDeparted, Is.True);
            Assert.That(flow.TryResolveIntervention(1, true), Is.False);
        }

        [Test]
        public void LegacyCheckpointIsFreeAndSectionForDifferentSubjectIsRejected()
        {
            var policy = new CapturePolicy();
            Assert.That(CaptureFlow.Restore(Subject, policy, null).State.Phase, Is.EqualTo(CapturePhase.Free));
            var saved = BeginTransport(policy).CaptureSave();
            Assert.Throws<ArgumentException>(() => CaptureFlow.Restore(new AgentId("other"), policy, saved));
            saved.version++;
            Assert.Throws<ArgumentException>(() => CaptureFlow.Restore(Subject, policy, saved));
        }

        [Test]
        public void SerializedSectionRetainsCartProgressAndPendingIntervention()
        {
            var policy = new CapturePolicy();
            var flow = BeginTransport(policy, new CaptureCompanionFake { Decision = CaptureIntervention.Rescue });
            Assert.That(flow.TryAdvance(1, 80), Is.True);
            Assert.That(flow.TryPlanIntervention(1), Is.True);

            var saved = JsonUtility.FromJson<CaptureSaveSection>(JsonUtility.ToJson(flow.CaptureSave()));
            var restored = CaptureFlow.Restore(Subject, policy, saved);
            Assert.That(restored.State.ProgressMeters, Is.EqualTo(80));
            Assert.That(restored.State.Route.GuardAt(0), Is.EqualTo(Guard));
            Assert.That(restored.State.InterventionPending, Is.True);
            Assert.That(restored.TryResolveIntervention(1, true), Is.True);
            Assert.That(restored.State.WantedPostId, Is.EqualTo("central"));
        }

        private static CaptureFlow BeginTransport(CapturePolicy policy, ICaptureCompanionDecision decision = null)
        {
            var flow = new CaptureFlow(Subject, policy, decision);
            Assert.That(flow.TryCapture(1, Restrained, new[] { Route("central", 200) }), Is.True);
            Assert.That(flow.TryStartTransport(1), Is.True);
            return flow;
        }

        private static CaptureFlow Continue(CaptureFlow flow, CapturePolicy policy, ICaptureCompanionDecision decision) =>
            CaptureFlow.Restore(Subject, policy, flow.CaptureSave(), decision);

        private static CaptureRoute Route(string post, float distance) =>
            new(post, "route-" + post, "cart-" + post, "cage-" + post, new[] { Guard }, distance);
    }
}
