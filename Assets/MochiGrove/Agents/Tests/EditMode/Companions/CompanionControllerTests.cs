using System;
using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using MochiGrove.Agents.Runtime.Companions;
using MochiGrove.Agents.Runtime.Contracts.Companions;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.Agents.Tests.EditMode.Companions
{
    public sealed class CompanionControllerTests
    {
        private static readonly AgentId Player = new("player"), Scout = new("scout"), Horse = new("horse");
        private static readonly AgentWorldPoint Point = new("bridge", Vector3.zero);
        private CompanionTestWorld world;
        private CompanionController companion;

        [SetUp]
        public void SetUp()
        {
            world = new CompanionTestWorld();
            companion = Create();
        }

        private CompanionController Create(int affinity = 50)
        {
            // TODO(author) Fixture tuning and GameStrings keys for the approved test policies.
            var jobs = new[]
            {
                new CompanionJob("scout.approach", 1200, new CompanionPlan("main", new[] { "travel", "observe", "send" }),
                    new CompanionPlan("edge", new[] { "travel", "observe", "send" })),
                new CompanionJob("guard.rendezvous", 2700, new CompanionPlan("hold", new[] { "travel", "watch", "return" })),
                new CompanionJob("resupply.half-load", 1200, new CompanionPlan("collect", new[] { "travel", "take", "handoff" }),
                    new CompanionPlan("small", new[] { "travel", "take", "handoff" }, quantity: 1)),
                new CompanionJob("spell.support", 1200, new CompanionPlan("cast", new[] { "travel", "release", "return" },
                    castStep: "release")),
                new CompanionJob("follow", 1200, new CompanionPlan("follow", new[] { "track", "rendezvous" })),
                new CompanionJob("retreat", 1200, new CompanionPlan("retreat", new[] { "withdraw", "send" }))
            };
            var policies = new[]
            {
                new CompanionChoicePolicy("risk", "decision", "companion.risk", -12, 2),
                new CompanionChoicePolicy("respect", "decision", "companion.respect", 2, 1),
                new CompanionChoicePolicy("rescue", "recovery", "companion.rescue", 5, 1)
            };
            var reasons = new Dictionary<CompanionConstraint, string>();
            foreach (CompanionConstraint constraint in Enum.GetValues(typeof(CompanionConstraint)))
                reasons.Add(constraint, "companion.reason." + constraint.ToString().ToLowerInvariant());
            var profile = new CompanionProfile("fixture", affinity,
                new CompanionRiskPolicy(.75f, .35f, .35f, 2), jobs, policies, reasons);
            return new CompanionController("attempt", profile, Scout, Player, Horse, "saddle", world);
        }

        private static PlanReading Read(float threat = 0, int guards = 0, bool complete = true, bool route = true,
            bool local = true, bool conflict = false, bool survives = true, bool capable = true,
            float mana = 36, float cost = 8) =>
            new(local, route, conflict, !survives, capable, threat, mana, cost, 25, guards, complete);

        private static CompanionRequest Request(string id, string job, string plan, long deadline = 100, int quantity = 1) =>
            new(Player, Scout, id, job, plan, "target", 0, quantity, Point, Point, deadline);

        [Test]
        public void RemoteAndExpiredRequestsDoNotReplaceAcceptedWorkAndExactRetryDoesNotRepublish()
        {
            var events = 0;
            companion.Decided += _ => events++;
            world.Readings["hold"] = Read();
            var accepted = Request("old", "guard.rendezvous", "hold");
            Assert.That(companion.TryPropose(accepted, 1, out var original), Is.True);
            world.Readings["main"] = Read(local: false);
            Assert.That(companion.TryPropose(Request("next", "scout.approach", "main"), 2, out _), Is.False);
            Assert.That(companion.TryPropose(accepted, 4, out var retry), Is.True);
            Assert.That(retry.Tick, Is.EqualTo(original.Tick));
            Assert.That(companion.TryPropose(Request("old", "guard.rendezvous", "hold", quantity: 2), 4, out _), Is.False);
            world.Readings["main"] = Read();
            Assert.That(companion.TryPropose(Request("next", "scout.approach", "main", 5), 5, out _), Is.False);
            Assert.That(companion.Progress.Value.Request.RequestId, Is.EqualTo("old"));
            Assert.That(events, Is.EqualTo(1));
        }

        [Test]
        public void CounterofferIsRecheckedAndCanReplaceWorkOnlyOnExactConfirmation()
        {
            world.Readings["hold"] = Read();
            Assert.That(companion.TryPropose(Request("old", "guard.rendezvous", "hold"), 1, out _), Is.True);
            world.Readings["main"] = Read(guards: 3, complete: false);
            world.Readings["edge"] = Read(.42f, 1);
            Assert.That(companion.TryPropose(Request("bridge", "scout.approach", "main"), 2, out var offer), Is.True);
            Assert.That(offer.Answer, Is.EqualTo(Answer.Counteroffer));
            Assert.That(offer.Alternative.Value.Revision, Is.EqualTo(1));
            Assert.That(companion.Progress.Value.Request.RequestId, Is.EqualTo("old"));
            var restored = Create();
            restored.RestoreSection(JsonUtility.FromJson<CompanionSaveSection>(JsonUtility.ToJson(companion.CaptureSection())), 2);
            world.Readings["edge"] = Read(guards: 3);
            Assert.That(restored.TryPropose(offer.Alternative.Value, 3, out var revised), Is.True);
            Assert.That(revised.Answer, Is.EqualTo(Answer.Refused));
            Assert.That(restored.Progress.Value.Request.RequestId, Is.EqualTo("old"));

            world.Readings["edge"] = Read();
            companion.TryPropose(Request("bridge2", "scout.approach", "main"), 4, out var safeOffer);
            Assert.That(companion.TryPropose(safeOffer.Alternative.Value, 5, out var agreed), Is.True);
            Assert.That(agreed.Answer, Is.EqualTo(Answer.Accepted));
            Assert.That(companion.Progress.Value.Request.PlanId, Is.EqualTo("edge"));
            Assert.That(world.Canceled, Has.Count.EqualTo(1));
        }

        [TestCase(.749f, 2, true, true, CompanionConstraint.None)]
        [TestCase(.75f, 2, true, true, CompanionConstraint.None)]
        [TestCase(.751f, 2, false, false, CompanionConstraint.Threat)]
        [TestCase(.1f, 1, true, true, CompanionConstraint.None)]
        [TestCase(.1f, 3, false, false, CompanionConstraint.Patrol)]
        [TestCase(.1f, 2, false, true, CompanionConstraint.Unverified)]
        [TestCase(.1f, 2, true, false, CompanionConstraint.Unverified)]
        public void HardRiskAndCoverageHaveIndependentBoundaries(float threat, int guards, bool complete,
            bool route, CompanionConstraint expected)
        {
            var policy = new CompanionRiskPolicy(.75f, .35f, .35f, 2);
            Assert.That(policy.Evaluate(Read(threat, guards, complete, route), 50, false, false), Is.EqualTo(expected));
        }

        [TestCase(10.999f, CompanionConstraint.None)]
        [TestCase(11f, CompanionConstraint.None)]
        [TestCase(11.001f, CompanionConstraint.Reserve)]
        public void CastMustLeaveTheConfiguredManaReserve(float cost, CompanionConstraint expected)
        {
            var policy = new CompanionRiskPolicy(.75f, .35f, .35f, 2);
            Assert.That(policy.Evaluate(Read(cost: cost), 50, true, true), Is.EqualTo(expected));
        }

        [Test]
        public void ConflictOutranksOtherFailuresAndRelationshipOnlyChangesSoftBudget()
        {
            var policy = new CompanionRiskPolicy(.75f, .35f, .35f, 2);
            Assert.That(policy.Evaluate(Read(.9f, 4, false, false, conflict: true, survives: false), 100, true, true),
                Is.EqualTo(CompanionConstraint.Goal));
            Assert.That(policy.Evaluate(Read(.525f), 50, true, false), Is.EqualTo(CompanionConstraint.None));
            Assert.That(policy.Evaluate(Read(.5f), 50, true, false), Is.EqualTo(CompanionConstraint.None));
            Assert.That(policy.Evaluate(Read(.5f), 38, true, false), Is.EqualTo(CompanionConstraint.Trust));
        }

        [Test]
        public void ContactsAreDeduplicatedPerSegmentAndOnlyCountOnceTabbyKnows()
        {
            var risk = new CompanionRouteRisk(100, .5f, 1800);
            var contacts = new[]
            {
                new CompanionGuardContact(0, "episode", Scout, 0, 0, .5f),
                new CompanionGuardContact(0, "episode", Scout, 0, 0, .9f),
                new CompanionGuardContact(1, "episode", Scout, 0, 0, .9f),
                new CompanionGuardContact(0, "private", Player, 0, 0, 1f),
                new CompanionGuardContact(0, "late", Scout, 0, 1500, .9f),
                new CompanionGuardContact(0, "unclear", Scout, 0, 0, .49f)
            };
            Assert.That(risk.GuardLowerBound(Scout, contacts, 1499), Is.EqualTo(1));
            Assert.That(risk.GuardLowerBound(Scout, contacts, 1800), Is.EqualTo(2));
            Assert.That(risk.GuardLowerBound(Scout, contacts, 1801), Is.Zero);
        }

        [TestCase("scout.approach", "main", "travel observe send")]
        [TestCase("guard.rendezvous", "hold", "travel watch return")]
        [TestCase("resupply.half-load", "collect", "travel take handoff")]
        [TestCase("spell.support", "cast", "travel release return")]
        [TestCase("follow", "follow", "track rendezvous")]
        [TestCase("retreat", "retreat", "withdraw send")]
        public void JobsCompleteOnlyAfterTheirWorldStepsCommit(string job, string plan, string expected)
        {
            world.Readings[plan] = Read();
            Assert.That(companion.TryPropose(Request("work", job, plan), 1, out var reply), Is.True);
            Assert.That(reply.Answer, Is.EqualTo(Answer.Accepted));
            world.Advance = StepResult.Waiting;
            companion.Step(Scout, 2);
            companion.Step(Scout, 3);
            Assert.That(world.Commits, Is.Empty);
            Assert.That(world.LastExecution, Is.EqualTo(companion.Progress.Value.Execution));
            world.Advance = StepResult.Committed;
            for (var tick = 4; tick < 8; tick++)
                companion.Step(Scout, tick);
            Assert.That(world.Commits, Is.EqualTo(expected.Split(' ')));
            Assert.That(companion.Progress.Value.Phase, Is.EqualTo(CompanionPhase.Completed));
        }

        [Test]
        public void OwnersKeepCompletedWorkAfterReloadAndNewHazardsCancelOnlyTheCurrentStep()
        {
            world.Readings["collect"] = Read();
            companion.TryPropose(Request("supply", "resupply.half-load", "collect"), 1, out _);
            companion.Step(Scout, 2);
            var restored = Create();
            restored.RestoreSection(companion.CaptureSection(), 2);
            world.Reads = false;
            restored.Step(Scout, 3);
            Assert.That(world.Commits, Is.EqualTo(new[] { "travel" }));
            world.Reads = true;
            restored.Step(Scout, 4);
            world.Readings["collect"] = Read(threat: .9f);
            restored.Step(Scout, 5);
            Assert.That(world.Commits, Is.EqualTo(new[] { "travel", "take" }));
            Assert.That(world.Canceled, Has.Count.EqualTo(1));
            Assert.That(restored.Progress.Value.Phase, Is.EqualTo(CompanionPhase.Withdrawing));
            world.Withdraw = StepResult.Committed;
            restored.Step(Scout, 6);
            Assert.That(restored.Progress.Value.Phase, Is.EqualTo(CompanionPhase.Ended));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void LossOfSupplyOrCastReserveStopsBeforeIrreversibleWork(bool cast)
        {
            var plan = cast ? "cast" : "collect";
            var job = cast ? "spell.support" : "resupply.half-load";
            world.Readings[plan] = Read();
            companion.TryPropose(Request("work", job, plan), 1, out _);
            companion.Step(Scout, 2);
            world.Readings[plan] = cast ? Read(cost: 15) : Read(capable: false);
            companion.Step(Scout, 3);
            Assert.That(world.Commits, Is.EqualTo(new[] { "travel" }));
            Assert.That(companion.Progress.Value.Phase, Is.EqualTo(CompanionPhase.Withdrawing));
        }

        [Test]
        public void RetryObservesAlreadyCommittedSupplyWithoutTakingTheEntryAgain()
        {
            world.Readings["collect"] = Read();
            companion.TryPropose(Request("supply", "resupply.half-load", "collect"), 1, out _);
            companion.Step(Scout, 2);
            var checkpoint = companion.CaptureSection();
            world.OwnerCommitted.Add(checkpoint.execution);
            var restored = Create();
            restored.RestoreSection(checkpoint, 2);
            world.Readings["collect"] = Read(capable: false);
            restored.Step(Scout, 3);
            Assert.That(restored.Progress.Value.StepIndex, Is.EqualTo(2));
            Assert.That(world.Commits, Is.EqualTo(new[] { "travel" }));
        }

        [Test]
        public void CatchUpExpiresJobWithoutInventingWorldWorkAndResumesCurrentRoutine()
        {
            world.Readings["hold"] = Read();
            companion.TryPropose(Request("hold", "guard.rendezvous", "hold", 10), 1, out _);
            companion.Step(Scout, 100);
            Assert.That(world.Commits, Is.Empty);
            Assert.That(companion.Progress.Value.ReasonId, Is.EqualTo("companion.reason.expiry"));
            world.Withdraw = StepResult.Committed;
            companion.Step(Scout, 101);
            companion.Step(Scout, 102);
            Assert.That(world.RoutineTick, Is.EqualTo(102));
        }

        [Test]
        public void AttributedChoiceUsesPriorityAndRemainsDeduplicatedAcrossReload()
        {
            world.QualifiedChoices.UnionWith(new[] { "warning", "safe", "same", "rescued" });
            var lower = new KnownChoice("bridge", "safe", "respect", Player, Scout, 1);
            var higher = new KnownChoice("bridge", "warning", "risk", Player, Scout, 1);
            Assert.That(companion.RecordKnownChoice(new KnownChoice("unseen", "unseen", "risk", Player, Scout, 1)), Is.False);
            Assert.That(companion.RecordKnownChoices(new[] { lower, higher }), Is.True);
            Assert.That(companion.ReadAffinity(Scout, Player), Is.EqualTo(38));
            var restored = Create();
            restored.RestoreSection(companion.CaptureSection(), 1);
            Assert.That(restored.RecordKnownChoice(new KnownChoice("bridge", "same", "risk", Player, Scout, 1)), Is.False);
            Assert.That(restored.RecordKnownChoice(new KnownChoice("bridge", "rescued", "rescue", Player, Scout, 2)), Is.True);
            Assert.That(restored.ReadAffinity(Scout, Player), Is.EqualTo(43));
        }

        [TestCase(1, "risk", 0)]
        [TestCase(99, "rescue", 100)]
        public void AffinityClampsAfterCommittedChoice(int initial, string policy, int expected)
        {
            world.QualifiedChoices.Add("observed");
            var instance = Create(initial);
            Assert.That(instance.RecordKnownChoice(new KnownChoice("event", "observed", policy, Player, Scout, 1)), Is.True);
            Assert.That(instance.ReadAffinity(Scout, Player), Is.EqualTo(expected));
        }

        [TestCase(false, false, 0f, 3, CompanionSignalReaction.Observe)]
        [TestCase(true, false, 0f, 10, CompanionSignalReaction.Observe)]
        [TestCase(true, false, 0f, 3, CompanionSignalReaction.Return)]
        [TestCase(true, true, 0f, 3, CompanionSignalReaction.HoldPost)]
        [TestCase(true, true, .9f, 3, CompanionSignalReaction.Shelter)]
        public void FlareReactsOnceFromQualifiedSightAndAgreedWindow(bool agree, bool keepPost, float threat,
            int tick, CompanionSignalReaction expected)
        {
            world.Readings["hold"] = Read();
            companion.TryPropose(Request("post", "guard.rendezvous", "hold"), 1, out _);
            if (agree)
                Assert.That(companion.TryAgreeSignal("post", 0, new CompanionSignalAgreement
                {
                    evidenceTypeId = "flare", region = Point.RegionId, center = Point.Position, radiusMeters = 20,
                    start = 2, end = 10, keepPost = keepPost
                }, 1), Is.True);
            var sight = new AgentEvidence("seen", AgentEvidenceKind.UnidentifiedSight, "flare", Scout,
                default, Point, 10, StimulusChannel.Sight, 1, tick, tick + 30);
            Assert.That(companion.TryReactToSignal("sky", "flare", sight, Read(threat, local: false), tick, out var result), Is.True);
            Assert.That(result, Is.EqualTo(expected));
            Assert.That(companion.TryReactToSignal("sky", "flare", sight, Read(), tick, out _), Is.False);
        }

        [Test]
        public void FlareWithoutSightOrWithUnqualifiedIdentityDoesNotConsumeTheTrace()
        {
            var sound = new AgentEvidence("heard", AgentEvidenceKind.IndirectClue, "flare", Scout,
                default, Point, 10, StimulusChannel.Hearing, 1, 3, 30);
            Assert.That(companion.TryReactToSignal("sky", "flare", sound, Read(), 3, out _), Is.False);
            var badIdentity = new AgentEvidence("guessed", AgentEvidenceKind.ConfirmedSighting, "flare", Scout,
                Player, Point, 10, StimulusChannel.Sight, 1, 3, 30);
            Assert.That(companion.TryReactToSignal("sky", "flare", badIdentity, Read(), 3, out _), Is.False);
            var visual = new AgentEvidence("seen", AgentEvidenceKind.UnidentifiedSight, "flare", Scout,
                default, Point, 10, StimulusChannel.Sight, 1, 3, 30);
            Assert.That(companion.TryReactToSignal("sky", "flare", visual, Read(), 3, out _), Is.True);
        }
    }
}
