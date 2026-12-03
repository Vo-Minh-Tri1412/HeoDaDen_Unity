using MochiGrove.Agents.Runtime;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.TitanMission.Runtime;
using MochiGrove.TitanMission.Runtime.CompanionConfrontation;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.TitanMission.Tests.EditMode.CompanionConfrontation
{
    public sealed class CompanionConfrontationTests
    {
        private static readonly SubjectRef Player = new(SubjectKind.Agent, "player", 1);
        private static readonly SubjectRef Scout = new(SubjectKind.Agent, "companion", 1);
        private static readonly SubjectRef Soldier = new(SubjectKind.Agent, "witness", 2);
        private static readonly AgentId Titan = new("titan");
        private static readonly AgentWorldPoint Site = new("forest", Vector3.one);
        private ConfrontationTestWorld world;
        private CompanionConfrontationReducer reducer;

        [SetUp]
        public void SetUp()
        {
            world = new ConfrontationTestWorld();
            reducer = Create();
        }

        // TODO(author) Threshold, wake time and effect IDs below are fixture values.
        private CompanionConfrontationReducer Create() => new("attempt", Player, Scout, Titan, 30, world);

        [TestCase(PhysicalReleaseCause.Interrupted)]
        [TestCase(PhysicalReleaseCause.Escaped)]
        [TestCase(PhysicalReleaseCause.Restore)]
        [TestCase(PhysicalReleaseCause.Death)]
        public void UnchosenReleasesNeverCreateMercy(PhysicalReleaseCause cause)
        {
            Assert.That(reducer.RecordMercy("attempt", "incident", Recognition(), Release(Soldier, cause)), Is.False);
        }

        [Test]
        public void MercyRequiresFirsthandRecognitionSameWitnessIncarnationAndCommittedLivingRelease()
        {
            var report = new AgentEvidence("hearsay", AgentEvidenceKind.IndirectClue, "titan-recognized",
                new AgentId(Soldier.InstanceId), default, Site, 5, StimulusChannel.Hearing, 1, 2, 60);
            Assert.That(reducer.RecordMercy("attempt", "incident", report, Release(Soldier)), Is.False);
            Assert.That(reducer.RecordMercy("old", "incident", Recognition(), Release(Soldier)), Is.False);
            Assert.That(reducer.RecordMercy("attempt", "incident", Recognition(),
                Release(new SubjectRef(SubjectKind.Agent, "different", 2))), Is.False);
            Assert.That(reducer.RecordMercy("attempt", "incident", Recognition(),
                Release(new SubjectRef(SubjectKind.Agent, Soldier.InstanceId, 1))), Is.False);
            Assert.That(reducer.RecordMercy("attempt", "incident", Recognition(), Release(Soldier, dead: true)), Is.False);
            Assert.That(reducer.RecordMercy("attempt", "incident", Recognition(), Release(Soldier, placed: false)), Is.False);
            world.Qualified = false;
            Assert.That(reducer.RecordMercy("attempt", "incident", Recognition(), Release(Soldier)), Is.False);
            world.Qualified = true;
            Assert.That(reducer.RecordMercy("attempt", "incident", Recognition(), Release(Soldier)), Is.True);
            Assert.That(reducer.RecordMercy("attempt", "other-incident", Recognition(), Release(Soldier)), Is.False);
        }

        [Test]
        public void MercyRecordedWhileAwayOpensOnlyWhenTabbyKnowsAndMeetingCommits()
        {
            Assert.That(reducer.RecordMercy("attempt", "incident", Recognition(), Release(Soldier)), Is.True);
            var otherSoldier = new SubjectRef(SubjectKind.Agent, "other-witness", 2);
            Assert.That(reducer.RecordMercy("attempt", "incident", Recognition(otherSoldier), Release(otherSoldier)), Is.False);
            world.Meeting = true;
            Assert.That(reducer.TryOpen("incident", "known", "meeting", 10, out _), Is.False);
            world.Meeting = false;
            world.Knowledge = true;
            Assert.That(reducer.TryOpen("incident", "known", "meeting", 11, out _), Is.False);
            world.Meeting = true;
            Assert.That(reducer.TryOpen("incident", "known", "meeting", 12, out var duel), Is.True);
            Assert.That(reducer.TryOpen("incident", "known", "meeting", 12, out var retry), Is.True);
            Assert.That(retry, Is.EqualTo(duel));
        }

        [TestCase(29, DuelDisposition.Lethal)]
        [TestCase(30, DuelDisposition.LeftToRecover)]
        public void LossUsesAffinityAtTheWinningEffectAndRetryKeepsTheDecision(int affinity, DuelDisposition expected)
        {
            var duel = Open();
            world.Affinity = affinity;
            var outcome = Disable(Scout, Player, 7, 20);
            var events = 0;
            reducer.Decided += _ => events++;
            Assert.That(reducer.TryResolve(duel, outcome, 20, out var decision), Is.True);
            Assert.That(decision.Disposition, Is.EqualTo(expected));
            Assert.That(decision.AffinityAtDecision, Is.EqualTo(affinity));
            Assert.That(events, Is.EqualTo(1));

            var restored = Create();
            restored.RestoreSection(JsonUtility.FromJson<ConfrontationSaveSection>(
                JsonUtility.ToJson(reducer.CaptureSection())), 20);
            restored.Decided += _ => events++;
            world.Affinity = 100;
            Assert.That(restored.TryResolve(duel, outcome, 21, out var retry), Is.True);
            Assert.That(retry.AffinityAtDecision, Is.EqualTo(affinity));
            Assert.That(retry.CombatOutcomeId, Is.EqualTo(decision.CombatOutcomeId));
            Assert.That(events, Is.EqualTo(1));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void MutualDisableAtOneTickConsumesOnlyFirstOwnerOrderedEffect(bool playerFirst)
        {
            var duel = Open();
            var win = Disable(Player, Scout, 1, 20);
            var loss = Disable(Scout, Player, 2, 20);
            Assert.That(reducer.TryResolve(duel, playerFirst ? win : loss, 20, out var decision), Is.True);
            Assert.That(decision.Disposition, Is.EqualTo(playerFirst ? DuelDisposition.TuxedoWon : DuelDisposition.LeftToRecover));
            Assert.That(reducer.TryResolve(duel, playerFirst ? loss : win, 20, out _), Is.False);
        }

        [Test]
        public void ReopenedDuelRejectsOldOutcomeAndThirdPartyImpact()
        {
            var duel = Open();
            var thirdParty = new SubjectRef(SubjectKind.Agent, "third", 1);
            Assert.That(reducer.TryResolve(duel, Disable(thirdParty, Player, 1, 12), 12, out _), Is.False);
            Assert.That(reducer.TryInterrupt(duel, 12), Is.True);
            Assert.That(reducer.TryOpen("incident", "known", "meeting", 20, out _), Is.False);
            Assert.That(reducer.TryOpen("incident", "known", "new-meeting", 20, out var resumed), Is.True);
            Assert.That(resumed, Is.EqualTo(duel));
            Assert.That(reducer.TryResolve(duel, Disable(Scout, Player, 1, 12), 20, out _), Is.False);
            world.ValidEffect = false;
            Assert.That(reducer.TryResolve(duel, Disable(Scout, Player, 2, 20), 20, out _), Is.False);
            world.ValidEffect = true;
            world.Terminal = true;
            Assert.That(reducer.TryResolve(duel, Disable(Scout, Player, 2, 20), 20, out _), Is.False);
        }

        [Test]
        public void RecoveryRequiresActualDeathReceiptAndDoesNotRepeatFinishOrContinuationOnLoad()
        {
            world.Affinity = 29;
            var duel = Open();
            reducer.TryResolve(duel, Disable(Scout, Player, 1, 20), 20, out var decision);
            var recovery = new CompanionRecovery(3600, world);
            Assert.That(recovery.TryBegin(decision, Site), Is.True);
            recovery.Step(20);
            Assert.That(world.Finishes, Is.EqualTo(1));
            Assert.That(world.Deaths, Is.Zero);
            recovery = LoadRecovery(recovery, 20);
            world.DeathCommitted = true;
            world.Terminal = true;
            recovery.Step(21);
            Assert.That(world.Deaths, Is.Zero);
            world.Terminal = false;
            recovery.Step(22);
            recovery = LoadRecovery(recovery, 22);
            recovery.Step(23);
            Assert.That(world.Finishes, Is.EqualTo(1));
            Assert.That(world.Deaths, Is.EqualTo(1));
            Assert.That(world.Wakes, Is.Zero);
        }

        [Test]
        public void LivingRecoveryWaitsForDeadlineAndActualSupportAtSavedCollapsePoint()
        {
            var duel = Open();
            reducer.TryResolve(duel, Disable(Scout, Player, 1, 20), 20, out var decision);
            var recovery = new CompanionRecovery(3600, world);
            Assert.That(recovery.TryBegin(decision, Site), Is.True);
            recovery.Step(3619);
            world.Support = StepSupport.Unknown;
            recovery.Step(3620);
            Assert.That(world.Wakes, Is.Zero);
            recovery = LoadRecovery(recovery, 3620);
            world.Support = StepSupport.Ready;
            recovery.Step(3621);
            recovery.Step(3621);
            Assert.That(world.Wakes, Is.EqualTo(1));
            Assert.That(world.WakePoint.RegionId, Is.EqualTo(Site.RegionId));
            Assert.That(world.WakePoint.Position, Is.EqualTo(Site.Position));
            Assert.That(world.Deaths, Is.Zero);
        }

        private CompanionRecovery LoadRecovery(CompanionRecovery before, long tick)
        {
            var after = new CompanionRecovery(3600, world);
            after.RestoreSection(JsonUtility.FromJson<CompanionRecoverySaveSection>(
                JsonUtility.ToJson(before.CaptureSection())), tick);
            return after;
        }

        private string Open()
        {
            world.Meeting = true;
            world.Knowledge = true;
            Assert.That(reducer.RecordMercy("attempt", "incident", Recognition(), Release(Soldier)), Is.True);
            Assert.That(reducer.TryOpen("incident", "known", "meeting", 10, out var duel), Is.True);
            return duel;
        }

        private static AgentEvidence Recognition(SubjectRef? observer = null) => new("recognition",
            AgentEvidenceKind.ConfirmedSighting, "titan-recognized", new AgentId((observer ?? Soldier).InstanceId),
            Titan, Site, 1, StimulusChannel.Sight, 1, 2, 60);

        private static PhysicalActionOutcome Release(SubjectRef soldier,
            PhysicalReleaseCause cause = PhysicalReleaseCause.Voluntary, bool dead = false, bool placed = true)
        {
            var action = new PhysicalActionRequest(new ActionExecutionId(Player, 1),
                new PhysicalActionTarget(soldier), "hold", 3);
            var effect = new PhysicalActionEffect(action, "release", PhysicalActions.ReleaseStageIndex, default, 5);
            return new PhysicalActionOutcome(effect, new PhysicalActorCondition(dead, null, false, false, false,
                placed ? default : new AgentId(Player.InstanceId), null), null, cause);
        }

        private static Incapacitated Disable(SubjectRef from, SubjectRef target, long execution, long tick) =>
            new(new ActionEffectKey(new ActionExecutionId(from, execution), "subdual", 0, target), target, tick, tick + 60);
    }
}
