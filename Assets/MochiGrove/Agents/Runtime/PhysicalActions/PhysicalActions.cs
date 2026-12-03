using System;
using System.Collections.Generic;

namespace MochiGrove.Agents.Runtime
{
    public sealed partial class PhysicalActions : IPhysicalActions
    {
        public const int ReleaseStageIndex = -1;

        private readonly IPhysicalActionWorld world;
        private readonly PhysicalActionRules rules;
        private readonly Dictionary<string, PhysicalVerbBinding> verbs = new(StringComparer.Ordinal);
        private Dictionary<(AgentId Actor, long Execution), PhysicalActionProgress> executions = new();
        private Dictionary<AgentId, (long Execution, AgentAction Action)> active = new();
        private Dictionary<AgentId, List<PhysicalWakeProgress>> wakes = new();
        private long currentTick;
        private bool updating;

        public event Action<PhysicalActionOutcome> Committed;

        public PhysicalActions(IPhysicalActionWorld world, IAgentAttention attention, IBodyEvidenceStore bodies)
        {
            this.world = world ?? throw new ArgumentNullException(nameof(world));
            rules = new PhysicalActionRules(world, attention ?? throw new ArgumentNullException(nameof(attention)),
                bodies ?? throw new ArgumentNullException(nameof(bodies)));
        }

        // Negative indices distinguish recovery and release from authored stages in the world commit ledger.
        public static int WakeStageIndex(int sourceStageIndex)
        {
            if (sourceStageIndex < 0)
                throw new ArgumentOutOfRangeException(nameof(sourceStageIndex));
            return checked(-2 - sourceStageIndex);
        }

        public void Register(PhysicalVerbDefinition verb, string releaseEffectId = null, bool requiresTargetAttachment = false)
        {
            if (updating)
                throw new InvalidOperationException("Physical actions are updating.");
            var binding = new PhysicalVerbBinding(verb, releaseEffectId, requiresTargetAttachment || (verb && verb.RequiresTargetAttachment));
            verbs.Add(verb.Id, binding);
        }

        public bool TryStart(in PhysicalActionRequest request)
        {
            if (updating || request.StartTick < currentTick || !ValidRequest(request) ||
                active.ContainsKey(request.Actor) || executions.ContainsKey((request.Actor, request.Execution)) ||
                !verbs.TryGetValue(request.VerbId, out var verb))
                return false;

            updating = true;
            try
            {
                if (!rules.CanApply(request, verb, request.StartTick, out _, out _))
                    return false;
                var action = new AgentAction();
                EnterStage(action, request.VerbId);
                executions.Add((request.Actor, request.Execution), new PhysicalActionProgress(request));
                active.Add(request.Actor, (request.Execution, action));
                currentTick = request.StartTick;
                return true;
            }
            finally { updating = false; }
        }

        public bool TryCancel(AgentId actor, long execution, long tick) => TryRelease(actor, execution, tick);

        public bool TryRelease(AgentId actor, long execution, long tick)
        {
            if (updating || tick < currentTick ||
                !active.TryGetValue(actor, out var entry) || entry.Execution != execution)
                return false;
            var progress = executions[(actor, execution)];
            if (progress.phase == AgentActionPhase.Interrupt)
                return false;

            updating = true;
            try
            {
                currentTick = tick;
                Interrupt(ref progress, entry.Action, verbs[progress.verbId], tick);
                return true;
            }
            finally { updating = false; }
        }

        public void Step(AgentId actor, long tick)
        {
            if (updating || tick < currentTick || !actor.IsValid)
                return;
            updating = true;
            try
            {
                currentTick = tick;
                StepWake(actor, tick);
                if (!active.TryGetValue(actor, out var entry))
                    return;
                var progress = executions[(actor, entry.Execution)];
                var verb = verbs[progress.verbId];
                if (progress.phase == AgentActionPhase.Interrupt)
                    CommitRelease(ref progress, verb, tick);
                else if (progress.phase == AgentActionPhase.Execute)
                    StepStages(ref progress, entry.Action, verb, tick);
            }
            finally { updating = false; }
        }

        private void StepStages(ref PhysicalActionProgress progress, AgentAction action,
            PhysicalVerbBinding verb, long tick)
        {
            var request = progress.Request;
            var stages = verb.Definition.Stages;
            do
            {
                if (!rules.CanApply(request, verb, tick, out var contact, out var priorCondition))
                {
                    Interrupt(ref progress, action, verb, tick);
                    return;
                }
                int index = progress.nextStage;
                if (tick - progress.stageStartTick < stages[index].HoldTicks)
                    return;

                var effect = new PhysicalActionEffect(request, stages[index].EffectId, index, CopyContact(contact), tick);
                PhysicalActionOutcome outcome = default;
                if (!action.TryCommit(() => world.TryCommit(effect, out outcome)))
                {
                    Interrupt(ref progress, action, verb, tick);
                    return;
                }

                progress.nextStage++;
                if (progress.nextStage < stages.Count)
                {
                    progress.stageStartTick = tick;
                    EnterStage(action, progress.verbId);
                }
                else
                {
                    progress.phase = AgentActionPhase.Commit;
                    if (verb.ReleaseEffectId == null)
                        active.Remove(progress.actor);
                }
                executions[(progress.actor, progress.execution)] = progress;
                UpdateWake(effect, outcome.TargetCondition, priorCondition, verb);
                Publish(effect, outcome);
            }
            while (progress.phase == AgentActionPhase.Execute && stages[progress.nextStage].HoldTicks == 0);
        }

        private void Interrupt(ref PhysicalActionProgress progress, AgentAction action, PhysicalVerbBinding verb, long tick)
        {
            action?.TryInterrupt();
            progress.phase = AgentActionPhase.Interrupt;
            executions[(progress.actor, progress.execution)] = progress;
            if (progress.nextStage > 0 && verb.ReleaseEffectId != null)
                CommitRelease(ref progress, verb, tick);
            else
                active.Remove(progress.actor);
        }

        private void CommitRelease(ref PhysicalActionProgress progress, PhysicalVerbBinding verb, long tick)
        {
            var effect = new PhysicalActionEffect(progress.Request, verb.ReleaseEffectId, ReleaseStageIndex, default, tick);
            if (!world.TryCommit(effect, out var outcome))
                return;

            progress.releaseCommitted = true;
            executions[(progress.actor, progress.execution)] = progress;
            active.Remove(progress.actor);
            Publish(effect, outcome);
        }

        private void UpdateWake(in PhysicalActionEffect effect, PhysicalActorCondition? condition,
            PhysicalActorCondition? priorCondition, PhysicalVerbBinding verb)
        {
            var target = effect.Request.Target.Actor;
            if (!target.IsValid || !condition.HasValue)
                return;
            if (condition.Value.IsDead || !condition.Value.WakeTick.HasValue)
            {
                wakes.Remove(target);
                return;
            }
            var wakeTick = condition.Value.WakeTick.Value;
            if (wakeTick != priorCondition?.WakeTick)
                wakes.Remove(target);
            if (wakeTick < effect.CommitTick || string.IsNullOrWhiteSpace(verb.Definition.WakeEffectId))
                return;

            if (!wakes.TryGetValue(target, out var candidates) || candidates[0].wakeTick != wakeTick)
            {
                candidates = new List<PhysicalWakeProgress>();
                wakes[target] = candidates;
            }
            // Equal deadlines can represent a new sleep or a stage preserving the old one. The world knows the owner.
            candidates.Add(new PhysicalWakeProgress
            {
                target = target,
                actor = effect.Request.Actor,
                execution = effect.Request.Execution,
                sourceStage = effect.StageIndex,
                wakeTick = wakeTick
            });
        }

        private void StepWake(AgentId target, long tick)
        {
            if (!wakes.TryGetValue(target, out var candidates) || tick < candidates[0].wakeTick ||
                !world.TryReadActor(target, out var readings))
                return;
            if (readings.Condition.IsDead || readings.Condition.WakeTick != candidates[0].wakeTick)
            {
                wakes.Remove(target);
                return;
            }

            for (int i = candidates.Count - 1; i >= 0; i--)
            {
                var wake = candidates[i];
                var progress = executions[(wake.actor, wake.execution)];
                var verb = verbs[progress.verbId];
                var effect = new PhysicalActionEffect(progress.Request, verb.Definition.WakeEffectId,
                    WakeStageIndex(wake.sourceStage), default, tick);
                if (!world.TryCommit(effect, out var outcome))
                    continue;

                wakes.Remove(target);
                Publish(effect, outcome);
                return;
            }
        }

        private void Publish(in PhysicalActionEffect effect, in PhysicalActionOutcome outcome) =>
            Committed?.Invoke(new PhysicalActionOutcome(effect, outcome.TargetCondition, outcome.Body, outcome.ReleaseCause));

        private static PhysicalContact CopyContact(in PhysicalContact contact)
        {
            var tags = contact.ProtectiveEquipmentTags;
            if (tags == null)
                return contact;
            if (tags.Count == 0)
                return new PhysicalContact(contact.ActorPartId, contact.TargetPartId, contact.TargetSocketId,
                    Array.Empty<string>());
            var snapshot = new string[tags.Count];
            for (int i = 0; i < snapshot.Length; i++)
                snapshot[i] = tags[i];
            return new PhysicalContact(contact.ActorPartId, contact.TargetPartId, contact.TargetSocketId,
                Array.AsReadOnly(snapshot));
        }

        private static bool ValidRequest(in PhysicalActionRequest request)
        {
            bool hasBody = !string.IsNullOrEmpty(request.Target.BodyId);
            return request.Actor.IsValid && request.Execution > 0 && request.StartTick >= 0 &&
                   !string.IsNullOrWhiteSpace(request.VerbId) && request.Target.Actor.IsValid != hasBody &&
                   (!hasBody || !string.IsNullOrWhiteSpace(request.Target.BodyId));
        }

        private static void EnterStage(AgentAction action, string verbId)
        {
            action.TryEnter(verbId);
            action.TryExecute();
        }
    }
}
