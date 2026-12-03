using System;
using System.Collections.Generic;
using System.Linq;
using MochiGrove.Agents.Runtime;
using MochiGrove.Agents.Runtime.Claims;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.TitanMission.Runtime.Betrayal;

namespace MochiGrove.TitanMission.Runtime.CompanionConfrontation
{
    public sealed class CompanionConfrontationReducer : IBetrayalConfrontation, ICompanionConfrontation
    {
        private readonly string attempt, deal;
        private readonly EvidenceCriterion discoveryEvidence;
        private readonly SubjectRef player, companion;
        private readonly AgentId playerId, companionId;
        private readonly int lethalBelow, persuadeAt;
        private readonly IConfrontationWorld world;
        private ConfrontationIncidentSave[] legacyHistory = Array.Empty<ConfrontationIncidentSave>();
        private BetrayalConfrontationSave incident;

        public string DuelId { get; }
        public bool RichManOnly => incident?.decidedAt >= 0 && incident.disposition == DuelDisposition.TuxedoWon;
        public DownedCompanionOutcome DownedOutcome => incident?.downedOutcome ?? DownedCompanionOutcome.None;
        public bool IsCompanionDowned => RichManOnly && DownedOutcome == DownedCompanionOutcome.None;

        public event Action<DuelDecision> Decided;

        // TODO(author) Supply both affinity thresholds and the direct-discovery criterion from chapter data.
        public CompanionConfrontationReducer(string attempt, in SubjectRef player, in SubjectRef companion,
            string deal, in EvidenceCriterion discoveryEvidence, int lethalBelow, int persuadeAt, IConfrontationWorld world)
        {
            if (!HasId(attempt) || !IsAgent(player) || !IsAgent(companion) || player.InstanceId == companion.InstanceId ||
                !HasId(deal) || !discoveryEvidence.IsValid || !ValidAffinity(lethalBelow) ||
                !ValidAffinity(persuadeAt) || persuadeAt < lethalBelow)
                throw new ArgumentException("Invalid betrayal confrontation binding.");
            this.attempt = attempt;
            this.player = player;
            this.companion = companion;
            this.deal = deal;
            this.discoveryEvidence = discoveryEvidence;
            this.lethalBelow = lethalBelow;
            this.persuadeAt = persuadeAt;
            this.world = world ?? throw new ArgumentNullException(nameof(world));
            playerId = new AgentId(player.InstanceId);
            companionId = new AgentId(companion.InstanceId);
            DuelId = FormattableString.Invariant($"rm:{attempt.Length}:{attempt}{deal.Length}:{deal}");
        }

        [Obsolete("A4 mercy cannot trigger a confrontation. Bind IBetrayalConfrontation for RM6.")]
        public bool RecordMercy(string attemptId, string incidentId, in AgentEvidence identification,
            in PhysicalActionOutcome release) => false;

        [Obsolete("A4 mercy cannot open a duel. Bind IBetrayalConfrontation for RM6.")]
        public bool TryOpen(string incidentId, string knownEvidenceId, string meetingFactId, long tick, out string duelId)
        {
            duelId = null;
            return false;
        }

        public bool TryDiscover(in ReceivedClaimEvidence evidence) =>
            evidence.Recipient.Equals(companionId) && evidence.ScopeId == deal &&
            evidence.Subject.Equals(playerId) && discoveryEvidence.Matches(evidence.Observation) &&
            RecordDiscovery(evidence.ReceiptId, evidence.ReceivedTick);

        public bool TryDiscover(in ClaimExposure exposure) =>
            exposure.Recipient.Equals(companionId) && exposure.Speaker.Equals(playerId) && exposure.Subject.Equals(playerId) &&
            exposure.ScopeId == deal && HasId(exposure.ClaimId) &&
            RecordDiscovery(exposure.EvidenceId, exposure.Tick);

        private bool RecordDiscovery(string factId, long tick)
        {
            if (incident != null)
                return incident.discovery == factId && incident.discoveredAt == tick;
            if (!HasId(factId) || tick < 0 || world.IsEggTerminal(tick) ||
                !world.HasAcceptedDeal(attempt, deal, playerId, tick))
                return false;
            incident = new BetrayalConfrontationSave { discovery = factId, discoveredAt = tick };
            return true;
        }

        public bool TryOpenBetrayal(string meetingFactId, long tick, out string duelId)
        {
            duelId = null;
            if (incident == null || !HasId(meetingFactId) || tick < incident.discoveredAt || world.IsEggTerminal(tick))
                return false;

            if (incident.openedAt >= 0 && incident.interruptedAt < 0)
            {
                if (incident.meeting != meetingFactId || tick < incident.openedAt || incident.decidedAt >= 0)
                    return false;
                duelId = DuelId;
                return true;
            }
            if (tick <= incident.interruptedAt || incident.meeting == meetingFactId ||
                !world.CanMeet(player, companion, meetingFactId, tick))
                return false;

            incident.openedAt = tick;
            incident.interruptedAt = -1;
            incident.meeting = meetingFactId;
            duelId = DuelId;
            return true;
        }

        public bool TryInterrupt(string duelId, long tick)
        {
            if (duelId != DuelId || incident == null || incident.openedAt < 0 || tick < incident.openedAt ||
                incident.decidedAt >= 0 || incident.interruptedAt >= 0)
                return false;
            incident.interruptedAt = tick;
            return true;
        }

        public bool TryResolve(string duelId, in Incapacitated outcome, long tick, out DuelDecision decision)
        {
            decision = default;
            if (duelId != DuelId || incident == null || incident.openedAt < 0 || incident.interruptedAt >= 0 ||
                outcome.Tick < incident.openedAt)
                return false;

            var source = outcome.Cause.Execution.Driver;
            var playerWon = outcome.Target.Equals(companion) && source.Equals(player);
            var companionWon = outcome.Target.Equals(player) && source.Equals(companion);
            if ((!playerWon && !companionWon) || outcome.Tick > tick || outcome.WakeTick <= outcome.Tick ||
                !HasId(outcome.Cause.EffectId) || outcome.Cause.Ordinal < 0 || outcome.Cause.Execution.Number < 0 ||
                (outcome.Cause.Recipient.HasValue && !outcome.Cause.Recipient.Value.Equals(outcome.Target)))
                return false;

            var outcomeId = EffectId(outcome.Cause);
            if (incident.decidedAt >= 0)
            {
                if (outcomeId != incident.outcome || outcome.Tick != incident.decidedAt)
                    return false;
                decision = MakeDecision();
                return true;
            }
            if (outcome.Tick != tick || world.IsEggTerminal(tick) || !world.IsDuelEffect(duelId, outcome))
                return false;

            incident.affinity = ReadAffinity();
            incident.outcome = outcomeId;
            incident.decidedAt = outcome.Tick;
            incident.disposition = playerWon ? DuelDisposition.TuxedoWon :
                incident.affinity < lethalBelow ? DuelDisposition.Lethal : DuelDisposition.LeftToRecover;
            decision = MakeDecision();
            Decided?.Invoke(decision);
            return true;
        }

        public bool TryGetDecision(out DuelDecision decision)
        {
            var decided = incident?.decidedAt >= 0;
            decision = decided ? MakeDecision() : default;
            return decided;
        }

        public bool TryResolveDowned(string duelId, DownedCompanionOutcome outcome, string factId, long tick)
        {
            if (duelId != DuelId || !RichManOnly || !HasId(factId) || outcome == DownedCompanionOutcome.None ||
                !Enum.IsDefined(typeof(DownedCompanionOutcome), outcome) || tick < incident.decidedAt)
                return false;
            if (incident.downedResolvedAt >= 0)
                return incident.downedResolvedAt == tick && incident.downedOutcome == outcome && incident.downedResolution == factId;
            if (world.IsEggTerminal(tick) || !world.IsDownedResolution(duelId, player, companion, outcome, factId, tick))
                return false;
            var affinity = outcome == DownedCompanionOutcome.Persuaded ? ReadAffinity() : -1;
            if (outcome == DownedCompanionOutcome.Persuaded && affinity < persuadeAt)
                return false;

            incident.persuasionAffinity = affinity;
            incident.downedOutcome = outcome;
            incident.downedResolvedAt = tick;
            incident.downedResolution = factId;
            return true;
        }

        public bool CanPersuadeDowned(long tick) =>
            IsCompanionDowned && tick >= incident.decidedAt && !world.IsEggTerminal(tick) && ReadAffinity() >= persuadeAt;

        public ConfrontationSaveSection CaptureSection() => new()
        {
            attempt = attempt, player = player.InstanceId, playerGeneration = player.Generation,
            companion = companion.InstanceId, companionGeneration = companion.Generation,
            deal = deal, discoveryEvidence = discoveryEvidence, lethalBelow = lethalBelow, persuadeAt = persuadeAt,
            incidents = legacyHistory.Select(value => value.Copy()).ToArray(),
            hasBetrayal = incident != null, betrayal = incident?.Copy()
        };

        public void RestoreSection(ConfrontationSaveSection section, long checkpointTick)
        {
            if (section == null)
            {
                legacyHistory = Array.Empty<ConfrontationIncidentSave>();
                incident = null;
                return;
            }
            if ((section.version != 1 && section.version != ConfrontationSaveSection.CurrentVersion) ||
                section.attempt != attempt || section.player != player.InstanceId || section.playerGeneration != player.Generation ||
                section.companion != companion.InstanceId || section.companionGeneration != companion.Generation ||
                section.incidents == null)
                throw new ArgumentException("Invalid confrontation checkpoint binding.", nameof(section));

            var legacy = section.version == 1;
            if (!legacy && (section.deal != deal || !section.discoveryEvidence.Equals(discoveryEvidence) ||
                section.lethalBelow != lethalBelow || section.persuadeAt != persuadeAt ||
                (section.hasBetrayal && (section.betrayal == null || !ValidBetrayal(section.betrayal, checkpointTick))) ||
                (!section.hasBetrayal && HasId(section.betrayal?.discovery))))
                throw new ArgumentException("Invalid betrayal checkpoint.", nameof(section));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var history = new List<ConfrontationIncidentSave>();
            foreach (var value in section.incidents)
            {
                if (value == null || !HasId(value.incident) || !ids.Add(value.incident) || value.decidedAt < -1 ||
                    (!legacy && value.decidedAt < 0) || value.decidedAt > checkpointTick ||
                    (value.decidedAt >= 0 && (value.openedAt < 0 || value.decidedAt < value.openedAt ||
                     value.interruptedAt != -1 || !HasId(value.outcome) || !ValidAffinity(value.affinity) ||
                     !Enum.IsDefined(typeof(DuelDisposition), value.disposition))))
                    throw new ArgumentException("Invalid legacy A4 history.", nameof(section));
                if (value.decidedAt >= 0)
                    history.Add(value.Copy());
            }

            legacyHistory = history.ToArray();
            incident = !legacy && section.hasBetrayal ? section.betrayal.Copy() : null;
        }

        private bool ValidBetrayal(BetrayalConfrontationSave value, long tick)
        {
            if (!HasId(value.discovery) || value.discoveredAt < 0 || value.discoveredAt > tick ||
                !ValidTick(value.openedAt, value.discoveredAt, tick) || !ValidTick(value.interruptedAt, value.openedAt, tick) ||
                !ValidTick(value.decidedAt, value.openedAt, tick) || !ValidTick(value.downedResolvedAt, value.decidedAt, tick) ||
                (value.openedAt >= 0) != HasId(value.meeting) || (value.decidedAt >= 0) != HasId(value.outcome))
                return false;

            if (value.decidedAt >= 0 && (value.interruptedAt >= 0 || !ValidAffinity(value.affinity) ||
                !Enum.IsDefined(typeof(DuelDisposition), value.disposition) ||
                (value.disposition == DuelDisposition.Lethal && value.affinity >= lethalBelow) ||
                (value.disposition == DuelDisposition.LeftToRecover && value.affinity < lethalBelow)))
                return false;
            if (value.downedResolvedAt == -1)
                return value.downedOutcome == DownedCompanionOutcome.None && !HasId(value.downedResolution) && value.persuasionAffinity == -1;
            return value.disposition == DuelDisposition.TuxedoWon &&
                value.downedOutcome != DownedCompanionOutcome.None && Enum.IsDefined(typeof(DownedCompanionOutcome), value.downedOutcome) &&
                HasId(value.downedResolution) && (value.downedOutcome == DownedCompanionOutcome.Persuaded
                    ? value.persuasionAffinity >= persuadeAt && ValidAffinity(value.persuasionAffinity)
                    : value.persuasionAffinity == -1);
        }

        private DuelDecision MakeDecision() => new(DuelId, incident.outcome, incident.disposition, incident.affinity, incident.decidedAt);

        private int ReadAffinity()
        {
            var affinity = world.ReadAffinity(companionId, playerId);
            if (!ValidAffinity(affinity))
                throw new InvalidOperationException("Invalid affinity at confrontation resolution.");
            return affinity;
        }

        private static string EffectId(in ActionEffectKey effect)
        {
            var actor = effect.Execution.Driver;
            var target = effect.Recipient.GetValueOrDefault();
            return FormattableString.Invariant(
                $"{(int)actor.Kind}:{actor.InstanceId.Length}:{actor.InstanceId}:{actor.Generation}:{effect.Execution.Number}:{effect.EffectId.Length}:{effect.EffectId}:{effect.Ordinal}:{(int)target.Kind}:{target.InstanceId?.Length ?? 0}:{target.InstanceId}:{target.Generation}");
        }

        private static bool ValidTick(long tick, long start, long end) => tick == -1 || (start >= 0 && tick >= start && tick <= end);
        private static bool ValidAffinity(int affinity) => affinity >= 0 && affinity <= 100;
        private static bool HasId(string id) => !string.IsNullOrWhiteSpace(id);
        private static bool IsAgent(in SubjectRef value) => value.Kind == SubjectKind.Agent &&
            HasId(value.InstanceId) && value.InstanceId == value.InstanceId.Trim() && value.Generation >= 0;
    }
}
