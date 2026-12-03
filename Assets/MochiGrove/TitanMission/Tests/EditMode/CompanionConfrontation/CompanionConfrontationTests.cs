using System;
using MochiGrove.Agents.Runtime;
using MochiGrove.Agents.Runtime.Claims;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.TitanMission.Runtime;
using MochiGrove.TitanMission.Runtime.Betrayal;
using MochiGrove.TitanMission.Runtime.CompanionConfrontation;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.TitanMission.Tests.EditMode.CompanionConfrontation
{
    public sealed class CompanionConfrontationTests
    {
        private static readonly SubjectRef Player = new(SubjectKind.Agent, "player", 1);
        private static readonly SubjectRef Scout = new(SubjectKind.Agent, "companion", 1);
        private static readonly AgentId PlayerId = new(Player.InstanceId);
        private static readonly AgentId ScoutId = new(Scout.InstanceId);
        private static readonly AgentWorldPoint Site = new("forest", Vector3.one);
        private ConfrontationTestWorld world;
        private CompanionConfrontationReducer reducer;

        [SetUp]
        public void SetUp()
        {
            world = new ConfrontationTestWorld();
            reducer = Create();
        }

        // TODO(author) Fixture-only evidence ID, affinities and rest duration.
        private CompanionConfrontationReducer Create() => new("attempt", Player, Scout, "deal",
            new EvidenceCriterion("overheard-deal", AgentEvidenceKind.IndirectClue, 0.8f), 30, 90, world);

        [Test]
        public void DiscoveryRequiresAcceptedDealEvidenceDeliveredToTabbyAndAMeeting()
        {
            world.Meeting = true;
            Assert.That(reducer.TryOpenBetrayal("meeting", 8, out _), Is.False);
            Assert.That(reducer.TryDiscover(Overheard(PlayerId)), Is.False);
            Assert.That(reducer.TryDiscover(Overheard(ScoutId, "other-deal")), Is.False);
            Assert.That(reducer.TryDiscover(Overheard(ScoutId, confidence: 0.5f)), Is.False);

            world.AcceptedDeal = false;
            Assert.That(reducer.TryDiscover(Overheard(ScoutId)), Is.False);
            world.AcceptedDeal = true;
            world.Meeting = false;
            Assert.That(reducer.TryDiscover(Overheard(ScoutId)), Is.True);
            Assert.That(reducer.TryOpenBetrayal("meeting", 8, out _), Is.False);
            world.Meeting = true;
            Assert.That(reducer.TryOpenBetrayal("meeting", 4, out _), Is.False);
            Assert.That(reducer.TryOpenBetrayal("meeting", 8, out var duel), Is.True);
            Assert.That(reducer.TryOpenBetrayal("meeting", 8, out var retry), Is.True);
            Assert.That(retry, Is.EqualTo(duel));
        }

        [Test]
        public void ExposedLieInSameDealScopeCanOpenConfrontationWithoutDirectDiscovery()
        {
            var claims = new ClaimsLedger("attempt", (_, _) => new TrustPolicy(70, 50, TrustBehaviour.Verify));
            var denial = new ClaimDefinition("denial", new EvidenceCriterion("deal-record", AgentEvidenceKind.IndirectClue, 0.8f), 30);
            claims.Exposed += exposure => reducer.TryDiscover(exposure);
            Assert.That(claims.TryRecord("said", PlayerId, ScoutId, PlayerId, denial, "deal", 0, 3, 3), Is.True);
            Assert.That(reducer.TryDiscover(Overheard(ScoutId, type: "deal-record")), Is.False);
            Assert.That(claims.Receive(Overheard(ScoutId, type: "deal-record"), 5), Is.EqualTo(1));
            world.Meeting = true;
            Assert.That(reducer.TryOpenBetrayal("meeting", 10, out _), Is.True);
            Assert.That(claims.ReadTrust(ScoutId, PlayerId, out _), Is.EqualTo(40));
            Assert.That(world.Affinity, Is.EqualTo(50));
        }

        [TestCase(29, DuelDisposition.Lethal)]
        [TestCase(30, DuelDisposition.LeftToRecover)]
        public void LossUsesAffinityAtTheWinningEffectAndRetryKeepsTheDecision(int affinity, DuelDisposition expected)
        {
            var duel = Open();
            world.Affinity = affinity;
            var outcome = Disable(Scout, Player, 7, 20);
            int events = 0;
            reducer.Decided += _ => events++;
            Assert.That(reducer.TryResolve(duel, outcome, 20, out var decision), Is.True);
            Assert.That(decision.Disposition, Is.EqualTo(expected));

            reducer = LoadReducer(20);
            reducer.Decided += _ => events++;
            world.Affinity = 100;
            Assert.That(reducer.TryResolve(duel, outcome, 21, out var retry), Is.True);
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
            reducer = LoadReducer(12);
            Assert.That(reducer.TryOpenBetrayal("meeting", 20, out _), Is.False);
            Assert.That(reducer.TryOpenBetrayal("new-meeting", 20, out var resumed), Is.True);
            Assert.That(resumed, Is.EqualTo(duel));
            Assert.That(reducer.TryResolve(duel, Disable(Scout, Player, 1, 12), 20, out _), Is.False);
            world.ValidEffect = false;
            Assert.That(reducer.TryResolve(duel, Disable(Scout, Player, 2, 20), 20, out _), Is.False);
            world.ValidEffect = true;
            world.Terminal = true;
            Assert.That(reducer.TryResolve(duel, Disable(Scout, Player, 2, 20), 20, out _), Is.False);
        }

        [Test]
        public void LethalLossWaitsForDeathReceiptThenCommitsBadEndingExactlyOnceAcrossLoad()
        {
            world.Affinity = 29;
            var duel = Open();
            Assert.That(reducer.TryResolve(duel, Disable(Scout, Player, 1, 20), 20, out var decision), Is.True);
            var recovery = new CompanionRecovery(60, reducer, world);
            Assert.That(recovery.TryBegin(decision, Site), Is.True);
            recovery.Step(20);
            Assert.That(world.Finishes, Is.EqualTo(1));
            Assert.That(world.BadEndings, Is.Zero);
            recovery = LoadRecovery(recovery, 20);
            world.DeathCommitted = true;
            world.Terminal = true;
            recovery.Step(21);
            Assert.That(world.BadEndings, Is.Zero);
            world.Terminal = false;
            recovery.Step(22);
            recovery = LoadRecovery(recovery, 22);
            recovery.Step(23);
            Assert.That(world.Finishes, Is.EqualTo(1));
            Assert.That(world.BadEndings, Is.EqualTo(1));
            Assert.That(world.Wakes, Is.Zero);
        }

        [Test]
        public void SurvivingLossCutsContactAndWakesOnlyOnValidSupportAtCollapseSite()
        {
            var duel = Open();
            Assert.That(reducer.TryResolve(duel, Disable(Scout, Player, 1, 20), 20, out var decision), Is.True);
            var recovery = new CompanionRecovery(60, reducer, world);
            Assert.That(recovery.TryBegin(decision, Site), Is.True);
            recovery.Step(21);
            Assert.That(world.ContactCuts, Is.EqualTo(1));
            recovery = LoadRecovery(recovery, 21);
            recovery.Step(79);
            world.Support = StepSupport.Unknown;
            recovery.Step(80);
            Assert.That(world.Wakes, Is.Zero);
            world.Support = StepSupport.Ready;
            recovery.Step(81);
            recovery.Step(81);
            Assert.That(world.ContactCuts, Is.EqualTo(1));
            Assert.That(world.Wakes, Is.EqualTo(1));
            Assert.That(world.WakePoint.Position, Is.EqualTo(Site.Position));
        }

        [TestCase(DownedCompanionOutcome.Killed, 20)]
        [TestCase(DownedCompanionOutcome.Left, 20)]
        [TestCase(DownedCompanionOutcome.Persuaded, 90)]
        public void WinLeavesTabbyDownedUntilAQualifiedWorldActionResolvesHerFate(DownedCompanionOutcome resolution, int affinity)
        {
            var duel = Open();
            Assert.That(reducer.TryResolve(duel, Disable(Player, Scout, 1, 20), 20, out var decision), Is.True);
            Assert.That(new CompanionRecovery(60, reducer, world).TryBegin(decision, Site), Is.False);
            reducer = LoadReducer(20);
            Assert.That(reducer.IsCompanionDowned, Is.True);
            Assert.That(reducer.RichManOnly, Is.True);
            world.ValidResolution = false;
            Assert.That(reducer.TryResolveDowned(duel, resolution, "action", 30), Is.False);
            world.ValidResolution = true;
            world.Affinity = affinity;
            Assert.That(reducer.TryResolveDowned(duel, resolution, "action", 30), Is.True);
            reducer = LoadReducer(30);
            Assert.That(reducer.IsCompanionDowned, Is.False);
            Assert.That(reducer.RichManOnly, Is.True);
            Assert.That(reducer.DownedOutcome, Is.EqualTo(resolution));
            Assert.That(reducer.TryResolveDowned(duel, resolution, "action", 30), Is.True);
            Assert.That(reducer.TryResolveDowned(duel, DownedCompanionOutcome.Left, "later", 31), Is.False);
        }

        [Test]
        public void PersuasionRequiresVeryHighAffinityWhenThePlayerTriesIt()
        {
            var duel = Open();
            Assert.That(reducer.TryResolve(duel, Disable(Player, Scout, 1, 20), 20, out _), Is.True);
            world.Affinity = 89;
            Assert.That(reducer.CanPersuadeDowned(21), Is.False);
            Assert.That(reducer.TryResolveDowned(duel, DownedCompanionOutcome.Persuaded, "talk", 21), Is.False);
            Assert.That(reducer.IsCompanionDowned, Is.True);
            world.Affinity = 90;
            Assert.That(reducer.CanPersuadeDowned(22), Is.True);
            Assert.That(reducer.TryResolveDowned(duel, DownedCompanionOutcome.Persuaded, "new-talk", 22), Is.True);
        }

        [Test]
        public void LegacySaveKeepsCompletedHistoryAndDropsPendingA4AndRecovery()
        {
            var legacy = new ConfrontationSaveSection
            {
                version = 1, attempt = "attempt", player = Player.InstanceId, playerGeneration = 1,
                companion = Scout.InstanceId, companionGeneration = 1, titan = "titan", lethalBelow = 30,
                incidents = new[]
                {
                    new ConfrontationIncidentSave { incident = "pending", openedAt = 8 },
                    new ConfrontationIncidentSave
                    {
                        incident = "settled", openedAt = 10, decidedAt = 20, outcome = "old-effect",
                        disposition = DuelDisposition.Lethal, affinity = 29
                    }
                }
            };
            reducer.RestoreSection(RoundTrip(legacy), 20);
            Assert.That(reducer.CaptureSection().incidents.Length, Is.EqualTo(1));
            Assert.That(reducer.CaptureSection().incidents[0].incident, Is.EqualTo("settled"));
            Assert.That(reducer.TryGetDecision(out _), Is.False);
            reducer = LoadReducer(20);
            Assert.That(reducer.CaptureSection().hasBetrayal, Is.False);

            var legacyEntry = (ICompanionConfrontation)reducer;
            Assert.That(legacyEntry.RecordMercy("attempt", "pending", default, default), Is.False);
            Assert.That(legacyEntry.TryOpen("pending", "old", "meeting", 20, out _), Is.False);
            var recovery = new CompanionRecovery(60, reducer, world);
            recovery.RestoreSection(new CompanionRecoverySaveSection
                { version = 1, duel = "7:attemptsettled", disposition = DuelDisposition.Lethal }, 20);
            recovery.Step(21);
            Assert.That(world.Finishes, Is.Zero);
            Assert.That(recovery.CaptureSection(), Is.Null);
            world.Meeting = true;
            Assert.That(reducer.TryDiscover(Overheard(ScoutId, observedAt: 22)), Is.True);
            Assert.That(reducer.TryOpenBetrayal("new-meeting", 23, out var newDuel), Is.True);
            Assert.That(newDuel, Does.StartWith("rm:"));
        }

        [Test]
        public void ACheckpointWithAftermathBeforeTheWinDoesNotReplaceTheLiveDuel()
        {
            var duel = Open();
            Assert.That(reducer.TryResolve(duel, Disable(Player, Scout, 1, 20), 20, out _), Is.True);
            var corrupt = reducer.CaptureSection();
            corrupt.betrayal.downedOutcome = DownedCompanionOutcome.Left;
            corrupt.betrayal.downedResolution = "departure";
            corrupt.betrayal.downedResolvedAt = 19;
            Assert.That(() => reducer.RestoreSection(corrupt, 20), Throws.TypeOf<ArgumentException>());
            Assert.That(reducer.IsCompanionDowned, Is.True);
        }

        private CompanionConfrontationReducer LoadReducer(long tick)
        {
            var restored = Create();
            restored.RestoreSection(RoundTrip(reducer.CaptureSection()), tick);
            return restored;
        }

        private CompanionRecovery LoadRecovery(CompanionRecovery before, long tick)
        {
            var after = new CompanionRecovery(60, reducer, world);
            after.RestoreSection(RoundTrip(before.CaptureSection()), tick);
            return after;
        }

        private string Open()
        {
            world.Meeting = true;
            Assert.That(reducer.TryDiscover(Overheard(ScoutId)), Is.True);
            Assert.That(reducer.TryOpenBetrayal("meeting", 10, out var duel), Is.True);
            return duel;
        }

        private static ReceivedClaimEvidence Overheard(AgentId recipient, string scope = "deal",
            float confidence = 1f, string type = "overheard-deal", long observedAt = 5)
        {
            var observed = new AgentEvidence("overheard", AgentEvidenceKind.IndirectClue, type,
                recipient, default, Site, 1, StimulusChannel.Hearing, confidence, observedAt, 60);
            Assert.That(ReceivedClaimEvidence.TryObserve(observed, PlayerId, scope, 2, out var receipt), Is.True);
            return receipt;
        }

        private static T RoundTrip<T>(T value) => JsonUtility.FromJson<T>(JsonUtility.ToJson(value));

        private static Incapacitated Disable(SubjectRef from, SubjectRef target, long execution, long tick) =>
            new(new ActionEffectKey(new ActionExecutionId(from, execution), "subdual", 0, target), target, tick, tick + 60);
    }
}
