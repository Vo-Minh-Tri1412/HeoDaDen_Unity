using System;
using System.Collections.Generic;
using System.Linq;
using MochiGrove.Agents.Runtime;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.TitanMission.Runtime.CompanionConfrontation
{
    public sealed class CompanionConfrontationReducer : ICompanionConfrontation
    {
        private readonly string attempt;
        private readonly SubjectRef player, companion;
        private readonly AgentId titan;
        private readonly int lethalBelow;
        private readonly IConfrontationWorld world;
        private readonly Dictionary<string, ConfrontationIncidentSave> incidents = new(StringComparer.Ordinal);
        private readonly HashSet<string> releases = new(StringComparer.Ordinal);
        private ConfrontationIncidentSave active;

        public event Action<DuelDecision> Decided;

        public CompanionConfrontationReducer(string attempt, in SubjectRef player, in SubjectRef companion,
            AgentId titan, int lethalBelow, IConfrontationWorld world)
        {
            if (!HasId(attempt) || !IsAgent(player) || !IsAgent(companion) || player.InstanceId == companion.InstanceId ||
                !titan.IsValid || lethalBelow < 0 || lethalBelow > 100)
                throw new ArgumentException("Invalid A4 binding.");
            this.attempt = attempt;
            this.player = player;
            this.companion = companion;
            this.titan = titan;
            this.lethalBelow = lethalBelow;
            this.world = world ?? throw new ArgumentNullException(nameof(world));
        }

        public bool RecordMercy(string attemptId, string incidentId, in AgentEvidence identification,
            in PhysicalActionOutcome release)
        {
            var effect = release.Effect;
            var request = effect.Request;
            var soldier = request.Target.Subject;
            if (attemptId != attempt || !HasId(incidentId) || !HasId(identification.ObservationId) ||
                identification.Kind != AgentEvidenceKind.ConfirmedSighting || identification.Channel != StimulusChannel.Sight ||
                !identification.RecognizedSubject.Equals(titan) || !IsAgent(soldier) || soldier.Equals(player) ||
                soldier.Equals(companion) || identification.Observer.Value != soldier.InstanceId ||
                identification.ObservedTick < 0 || identification.ObservedTick > effect.CommitTick ||
                effect.CommitTick < request.StartTick || !request.ExecutionId.Driver.Equals(player) ||
                release.ReleaseCause != PhysicalReleaseCause.Voluntary || release.Body.HasValue ||
                release.TargetCondition is not PhysicalActorCondition condition || condition.IsDead || condition.Carrier.IsValid ||
                !HasId(effect.EffectId) || request.ExecutionId.Number < 0 ||
                effect.StageIndex != PhysicalActions.ReleaseStageIndex)
                return false;

            var key = EffectId(new ActionEffectKey(request.ExecutionId, effect.EffectId, effect.StageIndex, soldier));
            if (incidents.TryGetValue(incidentId, out var prior))
                return prior.release == key && prior.identification == identification.ObservationId &&
                    prior.releasedAt == effect.CommitTick;
            if (releases.Contains(key) || !world.IsQualifiedMercy(attempt, identification, release))
                return false;

            incidents.Add(incidentId, new ConfrontationIncidentSave
            {
                incident = incidentId, soldier = soldier.InstanceId, soldierGeneration = soldier.Generation,
                identification = identification.ObservationId, release = key, releasedAt = effect.CommitTick
            });
            releases.Add(key);
            return true;
        }

        public bool TryOpen(string incidentId, string knownEvidenceId, string meetingFactId, long tick, out string duelId)
        {
            duelId = null;
            if (!HasId(incidentId) || !incidents.TryGetValue(incidentId, out var incident) ||
                !HasId(knownEvidenceId) || !HasId(meetingFactId) || tick < incident.releasedAt ||
                world.IsEggTerminal(tick))
                return false;
            if (incident.openedAt >= 0 && incident.interruptedAt < 0 &&
                incident.knowledge == knownEvidenceId && incident.meeting == meetingFactId && tick >= incident.openedAt)
            {
                duelId = DuelId(incidentId);
                return true;
            }
            if (active != null || incident.decidedAt >= 0 || (incident.interruptedAt >= 0 && tick <= incident.interruptedAt) ||
                incident.meeting == meetingFactId ||
                !world.KnowsMercy(companion, incidentId, incident.identification, incident.release, knownEvidenceId, tick) ||
                !world.CanMeet(player, companion, meetingFactId, tick))
                return false;

            incident.openedAt = tick;
            incident.interruptedAt = -1;
            incident.knowledge = knownEvidenceId;
            incident.meeting = meetingFactId;
            active = incident;
            duelId = DuelId(incidentId);
            return true;
        }

        public bool TryInterrupt(string duelId, long tick)
        {
            if (active == null || DuelId(active.incident) != duelId || tick < active.openedAt)
                return false;
            active.interruptedAt = tick;
            active = null;
            return true;
        }

        public bool TryResolve(string duelId, in Incapacitated outcome, long tick, out DuelDecision decision)
        {
            decision = default;
            var source = outcome.Cause.Execution.Driver;
            var playerWon = outcome.Target.Equals(companion) && source.Equals(player);
            var companionWon = outcome.Target.Equals(player) && source.Equals(companion);
            if ((!playerWon && !companionWon) || outcome.Tick > tick || outcome.WakeTick <= outcome.Tick ||
                !HasId(outcome.Cause.EffectId) || outcome.Cause.Ordinal < 0 || outcome.Cause.Execution.Number < 0 ||
                (outcome.Cause.Recipient.HasValue && !outcome.Cause.Recipient.Value.Equals(outcome.Target)))
                return false;

            var incident = FindDuel(duelId);
            if (incident == null || outcome.Tick < incident.openedAt)
                return false;
            var outcomeId = EffectId(outcome.Cause);
            if (incident.decidedAt >= 0)
            {
                if (outcomeId != incident.outcome || outcome.Tick != incident.decidedAt)
                    return false;
                decision = MakeDecision(incident);
                return true;
            }
            if (incident != active || outcome.Tick != tick || world.IsEggTerminal(tick) || !world.IsDuelEffect(duelId, outcome))
                return false;

            var affinity = world.ReadAffinity(new AgentId(companion.InstanceId), new AgentId(player.InstanceId));
            if (affinity < 0 || affinity > 100)
                throw new InvalidOperationException("Invalid affinity at duel resolution.");
            incident.affinity = affinity;
            incident.outcome = outcomeId;
            incident.decidedAt = outcome.Tick;
            incident.disposition = playerWon ? DuelDisposition.TuxedoWon :
                affinity < lethalBelow ? DuelDisposition.Lethal : DuelDisposition.LeftToRecover;
            active = null;
            decision = MakeDecision(incident);
            Decided?.Invoke(decision);
            return true;
        }

        public ConfrontationSaveSection CaptureSection() => new()
        {
            attempt = attempt, player = player.InstanceId, playerGeneration = player.Generation,
            companion = companion.InstanceId, companionGeneration = companion.Generation, titan = titan.Value,
            lethalBelow = lethalBelow,
            incidents = incidents.Values.OrderBy(value => value.incident, StringComparer.Ordinal).Select(value => value.Copy()).ToArray()
        };

        public void RestoreSection(ConfrontationSaveSection section, long checkpointTick)
        {
            if (section == null || section.version != ConfrontationSaveSection.CurrentVersion || section.attempt != attempt ||
                section.player != player.InstanceId || section.playerGeneration != player.Generation ||
                section.companion != companion.InstanceId || section.companionGeneration != companion.Generation ||
                section.titan != titan.Value || section.lethalBelow != lethalBelow || section.incidents == null)
                throw new ArgumentException("Invalid A4 checkpoint.", nameof(section));

            var restored = new Dictionary<string, ConfrontationIncidentSave>(StringComparer.Ordinal);
            var restoredReleases = new HashSet<string>(StringComparer.Ordinal);
            ConfrontationIncidentSave restoredActive = null;
            foreach (var value in section.incidents)
            {
                if (value == null || !HasId(value.incident) || !HasId(value.soldier) || value.soldierGeneration < 0 ||
                    !HasId(value.identification) || !HasId(value.release) || !restoredReleases.Add(value.release) ||
                    !restored.TryAdd(value.incident, value.Copy()) || value.releasedAt < 0 || value.releasedAt > checkpointTick ||
                    !ValidTick(value.openedAt, value.releasedAt, checkpointTick) ||
                    !ValidTick(value.interruptedAt, value.openedAt, checkpointTick) ||
                    !ValidTick(value.decidedAt, value.openedAt, checkpointTick) ||
                    (value.openedAt >= 0) != (HasId(value.knowledge) && HasId(value.meeting)) ||
                    (value.decidedAt >= 0) != HasId(value.outcome) ||
                    (value.decidedAt >= 0 && (value.interruptedAt >= 0 || value.affinity < 0 || value.affinity > 100 ||
                     !Enum.IsDefined(typeof(DuelDisposition), value.disposition) ||
                     (value.disposition == DuelDisposition.Lethal && value.affinity >= lethalBelow) ||
                     (value.disposition == DuelDisposition.LeftToRecover && value.affinity < lethalBelow))))
                    throw new ArgumentException("Invalid A4 incident in checkpoint.", nameof(section));
                if (value.openedAt >= 0 && value.interruptedAt < 0 && value.decidedAt < 0)
                {
                    if (restoredActive != null)
                        throw new ArgumentException("More than one active confrontation.", nameof(section));
                    restoredActive = restored[value.incident];
                }
            }
            incidents.Clear();
            foreach (var entry in restored)
                incidents.Add(entry.Key, entry.Value);
            releases.Clear();
            releases.UnionWith(restoredReleases);
            active = restoredActive;
        }

        private ConfrontationIncidentSave FindDuel(string duelId)
        {
            var prefix = attempt.Length.ToString(System.Globalization.CultureInfo.InvariantCulture) + ":" + attempt;
            if (duelId == null || !duelId.StartsWith(prefix, StringComparison.Ordinal) ||
                !incidents.TryGetValue(duelId.Substring(prefix.Length), out var value) || value.openedAt < 0)
                return null;
            return value;
        }

        private DuelDecision MakeDecision(ConfrontationIncidentSave value) =>
            new(DuelId(value.incident), value.outcome, value.disposition, value.affinity, value.decidedAt);

        private string DuelId(string incident) => FormattableString.Invariant($"{attempt.Length}:{attempt}{incident}");

        private static string EffectId(in ActionEffectKey effect)
        {
            var actor = effect.Execution.Driver;
            var target = effect.Recipient.GetValueOrDefault();
            return FormattableString.Invariant(
                $"{(int)actor.Kind}:{actor.InstanceId.Length}:{actor.InstanceId}:{actor.Generation}:{effect.Execution.Number}:{effect.EffectId.Length}:{effect.EffectId}:{effect.Ordinal}:{(int)target.Kind}:{target.InstanceId?.Length ?? 0}:{target.InstanceId}:{target.Generation}");
        }

        private static bool ValidTick(long tick, long start, long end) => tick == -1 || (start >= 0 && tick >= start && tick <= end);
        private static bool HasId(string id) => !string.IsNullOrWhiteSpace(id);
        private static bool IsAgent(in SubjectRef value) => value.Kind == SubjectKind.Agent &&
            HasId(value.InstanceId) && value.Generation >= 0;
    }
}
