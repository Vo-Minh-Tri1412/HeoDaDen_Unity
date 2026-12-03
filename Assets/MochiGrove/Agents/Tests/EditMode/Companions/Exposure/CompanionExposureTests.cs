using System;
using System.Collections.Generic;
using System.IO;
using MochiGrove.Agents.Runtime;
using MochiGrove.Agents.Runtime.Companions;
using MochiGrove.Agents.Runtime.Companions.Exposure;
using MochiGrove.Agents.Runtime.Contracts.Companions;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.Agents.Tests.EditMode.Companions.Exposure
{
    public sealed class CompanionExposureTests
    {
        private static readonly SubjectRef Tabby = new(SubjectKind.Agent, "companion", 2);
        private static readonly SubjectRef Partner = new(SubjectKind.Agent, "partner", 1);
        private static readonly SubjectRef Witness = new(SubjectKind.Agent, "witness", 1);
        private static readonly AgentId TabbyId = new(Tabby.InstanceId), PartnerId = new(Partner.InstanceId);
        private static readonly AgentWorldPoint Point = new("region", Vector3.zero);

        [Test]
        public void StopsOrWarnsAboutLivingWitnessOnlyAfterQualifiedNoticeArrives()
        {
            var world = new CompanionTestWorld();
            var relationship = CreateCompanion(world);
            var exposure = CreateExposure(world, relationship);
            var notice = Notice("sighting", "delivered", ExposureStage.WitnessPending, witness: Witness);

            Assert.That(exposure.TryReact(notice, 4, out _), Is.False);
            Assert.That(exposure.TryReact(notice, 5, out _), Is.False);
            world.QualifiedChoices.Add("delivered");
            Assert.That(exposure.TryReact(notice, 4, out _), Is.False);
            Assert.That(exposure.TryReact(notice, 20, out _), Is.False);
            Assert.That(exposure.TryReact(notice, 5, out var reaction), Is.True);
            Assert.That(reaction.Action, Is.EqualTo(ExposureAction.InterceptWitnessOrWarnPartner));
            Assert.That(reaction.Notice.Witness, Is.EqualTo(Witness));
            Assert.That(reaction.EndsWork, Is.False);
            Assert.That(exposure.TryReact(notice, 6, out _), Is.False);
        }

        [TestCase(0, false)]
        [TestCase(1, true)]
        [TestCase(2, true)]
        [TestCase(3, true)]
        public void WarnsAndTakesOverShowingAFaceWhenTabbyLearnsDescriptionIsSpreading(int knownLevel, bool expected)
        {
            var world = new CompanionTestWorld();
            world.QualifiedChoices.Add("report");
            var exposure = CreateExposure(world, CreateCompanion(world));
            var notice = Notice("rumour", "report", ExposureStage.DescriptionSpreading, knownLevel);

            Assert.That(exposure.TryReact(notice, 5, out var reaction), Is.EqualTo(expected));
            Assert.That(reaction.Action, Is.EqualTo(expected ? ExposureAction.WarnAndTakeOverVisibleWork : ExposureAction.None));
            Assert.That(reaction.EndsWork, Is.False);
        }

        [Test]
        public void PursuitEndsUnfinishedWorkEvenBeforeDescriptionCirculates()
        {
            var world = new CompanionTestWorld();
            var relationship = CreateCompanion(world);
            world.Readings["plan"] = new PlanReading(true, true, false, false, true, 0, 10, 1, 0, 0, true);
            var request = new CompanionRequest(PartnerId, TabbyId, "job-1", "job", "plan", "target", 0, 1, Point, Point, 20);
            Assert.That(relationship.TryPropose(request, 1, out var reply), Is.True);
            Assert.That(reply.Answer, Is.EqualTo(Answer.Accepted));
            relationship.Step(TabbyId, 2);
            Assert.That(world.Commits, Is.EqualTo(new[] { "travel" }));

            var exposure = CreateExposure(world, relationship);
            world.QualifiedChoices.Add("sight");
            var notice = Notice("chase", "sight", ExposureStage.Pursued, point: Point);
            Assert.That(exposure.TryReact(notice, 5, out var reaction), Is.True);
            Assert.That(reaction.Action, Is.EqualTo(ExposureAction.DropWorkAndHelpEscape));
            Assert.That(relationship.TryEndWorkForExposure(reaction, 5), Is.True);
            Assert.That(relationship.TryEndWorkForExposure(reaction, 5), Is.False);
            Assert.That(relationship.Progress.Value.Phase, Is.EqualTo(CompanionPhase.Ended));
            Assert.That(world.Canceled, Has.Count.EqualTo(1));
            Assert.That(world.Commits, Is.EqualTo(new[] { "travel" }));
        }

        // TODO(author) Threshold and BB4 policy are fixtures until Chapter 2 authoring is approved.
        [TestCase(50, true, ExposureCaptureResponse.AttemptRescueAndWithdrawWounded)]
        [TestCase(49, true, ExposureCaptureResponse.TargetPartnerAndGuards)]
        [TestCase(49, false, ExposureCaptureResponse.None)]
        public void CaptureDecisionRequiresKnownCaptureAndIsBoundToThatCapture(int affinity, bool lethalAllowed,
            ExposureCaptureResponse expected)
        {
            var world = new CompanionTestWorld();
            var relationship = CreateCompanion(world, affinity);
            var exposure = CreateExposure(world, relationship, lethalAllowed);
            var capture = Notice("arrest", "receipt", ExposureStage.Captured, captureId: 3);
            Assert.That(exposure.TryReact(capture, 5, out _), Is.False);
            Assert.That(exposure.ReadCaptureResponse(3), Is.EqualTo(ExposureCaptureResponse.None));

            world.QualifiedChoices.Add("receipt");
            Assert.That(exposure.TryReact(capture, 6, out var reaction), Is.True);
            Assert.That(reaction.CaptureResponse, Is.EqualTo(expected));
            Assert.That(exposure.ReadCaptureResponse(3), Is.EqualTo(expected));
            Assert.That(exposure.ReadCaptureResponse(4), Is.EqualTo(ExposureCaptureResponse.None));
            Assert.That(exposure.TryReact(Notice("alias", "receipt", ExposureStage.Captured, captureId: 3), 6, out _), Is.False);
            var restored = CreateExposure(world, relationship, lethalAllowed, exposure.Capture());
            Assert.That(restored.TryReact(capture, 7, out _), Is.False);
            Assert.That(restored.ReadCaptureResponse(3), Is.EqualTo(expected));
        }

        [Test]
        public void RepeatedCarelessnessLowersAffinityThroughC10AcrossCheckpointAndChangesRescueChoice()
        {
            var world = new CompanionTestWorld();
            world.QualifiedChoices.UnionWith(new[] { "first", "relay", "second" });
            var relationship = CreateCompanion(world);
            var exposure = CreateExposure(world, relationship);
            var first = Notice("encounter-1", "first", ExposureStage.WitnessPending, witness: Witness, careless: true);
            Assert.That(exposure.TryReact(first, 5, out var initial), Is.True);
            Assert.That(initial.Scold, Is.False);
            Assert.That(relationship.ReadAffinity(TabbyId, PartnerId), Is.EqualTo(50));

            var restoredRelationship = CreateCompanion(world);
            restoredRelationship.RestoreSection(relationship.CaptureSection(), 6);
            exposure = CreateExposure(world, restoredRelationship, saved: exposure.Capture());
            var relay = Notice("encounter-1", "relay", ExposureStage.DescriptionSpreading, knownLevel: 2, careless: true);
            Assert.That(exposure.TryReact(relay, 6, out var relayed), Is.True);
            Assert.That(relayed.Scold, Is.False);
            var capture = Notice("encounter-2", "second", ExposureStage.Captured, careless: true, captureId: 1);
            Assert.That(exposure.TryReact(capture, 7, out var reaction), Is.True);
            Assert.That(reaction.Scold, Is.True);
            Assert.That(restoredRelationship.ReadAffinity(TabbyId, PartnerId), Is.EqualTo(45));
            Assert.That(reaction.CaptureResponse, Is.EqualTo(ExposureCaptureResponse.TargetPartnerAndGuards));
            Assert.That(exposure.TryReact(capture, 8, out _), Is.False);
            Assert.That(restoredRelationship.ReadAffinity(TabbyId, PartnerId), Is.EqualTo(45));
        }

        [Test]
        public void EarlierStageCannotReplaceKnownCaptureAndWrongIncarnationCannotReact()
        {
            var world = new CompanionTestWorld();
            world.QualifiedChoices.Add("known");
            var exposure = CreateExposure(world, CreateCompanion(world));
            var wrongTabby = new SubjectRef(SubjectKind.Agent, Tabby.InstanceId, Tabby.Generation - 1);
            var wrong = new ExposureNotice("attempt", "encounter", "known", wrongTabby, Partner, ExposureStage.Pursued,
                0, 5, 20, lastKnownPoint: Point);
            Assert.That(exposure.TryReact(wrong, 5, out _), Is.False);
            Assert.That(exposure.TryReact(Notice("encounter", "known", ExposureStage.Captured, captureId: 4), 5, out _), Is.True);
            Assert.That(exposure.TryReact(Notice("encounter", "known", ExposureStage.Pursued, point: Point), 6, out _), Is.False);

            var saved = exposure.Capture();
            saved.companionGeneration--;
            Assert.That(() => CreateExposure(world, CreateCompanion(world), saved: saved), Throws.TypeOf<InvalidDataException>());
        }

        private static ExposureNotice Notice(string incident, string evidence, ExposureStage stage, int knownLevel = 0,
            SubjectRef? witness = null, AgentWorldPoint? point = null, bool careless = false, long captureId = 0) =>
            new("attempt", incident, evidence, Tabby, Partner, stage, knownLevel, 5, 20, witness, point, careless, captureId);

        private static CompanionExposure CreateExposure(CompanionTestWorld world, CompanionController companion,
            bool lethalAllowed = true, ExposureSaveSection saved = null) =>
            new("attempt", Tabby, Partner, new CompanionExposureProfile(50, 2, "careless", lethalAllowed),
                companion, notice => world.QualifiedChoices.Contains(notice.EvidenceId), saved);

        private static CompanionController CreateCompanion(CompanionTestWorld world, int affinity = 50)
        {
            // TODO(author) Fixture values and localization keys exercise the policy without setting campaign tuning.
            var reasons = new Dictionary<CompanionConstraint, string>();
            foreach (CompanionConstraint constraint in Enum.GetValues(typeof(CompanionConstraint)))
                reasons.Add(constraint, "test.companion." + constraint);
            var jobs = new[] { new CompanionJob("job", 60, new CompanionPlan("plan", new[] { "travel", "watch" })) };
            var choices = new[] { new CompanionChoicePolicy("careless", "exposure", "test.companion.careless", -5, 1) };
            var profile = new CompanionProfile("fixture", affinity, new CompanionRiskPolicy(.75f, .35f, .35f, 2),
                jobs, choices, reasons);
            return new CompanionController("attempt", profile, TabbyId, PartnerId, new AgentId("horse"), "saddle", world);
        }
    }
}
