using System;
using System.Collections.Generic;

namespace MochiGrove.Agents.Runtime
{
    public sealed partial class PhysicalActions
    {
        public PhysicalActionsSnapshot CaptureSnapshot()
        {
            if (updating)
                throw new InvalidOperationException("Capture physical actions between simulation operations.");

            var progress = new PhysicalActionProgress[executions.Count];
            executions.Values.CopyTo(progress, 0);
            Array.Sort(progress, (left, right) =>
            {
                int actorOrder = StringComparer.Ordinal.Compare(left.actor.Value, right.actor.Value);
                return actorOrder != 0 ? actorOrder : left.execution.CompareTo(right.execution);
            });

            var targets = new List<AgentId>(wakes.Keys);
            targets.Sort((left, right) => StringComparer.Ordinal.Compare(left.Value, right.Value));
            var recovery = new List<PhysicalWakeProgress>();
            foreach (var target in targets)
                recovery.AddRange(wakes[target]);
            return new PhysicalActionsSnapshot { tick = currentTick, executions = progress, wakes = recovery.ToArray() };
        }

        public bool TryRestore(PhysicalActionsSnapshot snapshot)
        {
            if (updating || currentTick != 0 || executions.Count != 0 || snapshot == null ||
                snapshot.version != PhysicalActionsSnapshot.CurrentVersion || snapshot.tick < 0 ||
                snapshot.executions == null || snapshot.wakes == null)
                return false;

            var restoredExecutions = new Dictionary<(AgentId, long), PhysicalActionProgress>();
            var restoredActive = new Dictionary<AgentId, (long, AgentAction)>();
            foreach (var progress in snapshot.executions)
            {
                bool hasBody = !string.IsNullOrEmpty(progress.bodyId);
                if (!InformationReadings.HasId(progress.actor.Value) || hasBody == progress.targetActor.IsValid ||
                    (!hasBody && !InformationReadings.HasId(progress.targetActor.Value)) ||
                    !ValidRequest(progress.Request) || progress.stageStartTick > snapshot.tick ||
                    !verbs.TryGetValue(progress.verbId, out var verb) || !ValidProgress(progress, verb) ||
                    !restoredExecutions.TryAdd((progress.actor, progress.execution), progress))
                    return false;

                bool mayRelease = progress.nextStage > 0 && verb.ReleaseEffectId != null && !progress.releaseCommitted;
                if (progress.phase != AgentActionPhase.Execute && !mayRelease)
                    continue;
                AgentAction action = null;
                if (progress.phase == AgentActionPhase.Execute)
                {
                    action = new AgentAction();
                    EnterStage(action, progress.verbId);
                }
                if (!restoredActive.TryAdd(progress.actor, (progress.execution, action)))
                    return false;
            }

            var restoredWakes = new Dictionary<AgentId, List<PhysicalWakeProgress>>();
            var restoredWakeKeys = new HashSet<(AgentId, long, int)>();
            foreach (var wake in snapshot.wakes)
            {
                if (!wake.target.IsValid || !restoredExecutions.TryGetValue((wake.actor, wake.execution), out var source) ||
                    !source.targetActor.Equals(wake.target) || wake.sourceStage < 0 || wake.sourceStage >= source.nextStage ||
                    wake.wakeTick < source.startTick || string.IsNullOrWhiteSpace(verbs[source.verbId].Definition.WakeEffectId) ||
                    !restoredWakeKeys.Add((wake.actor, wake.execution, wake.sourceStage)))
                    return false;
                if (!restoredWakes.TryGetValue(wake.target, out var candidates))
                {
                    candidates = new List<PhysicalWakeProgress>();
                    restoredWakes.Add(wake.target, candidates);
                }
                if (candidates.Count != 0 && candidates[0].wakeTick != wake.wakeTick)
                    return false;
                candidates.Add(wake);
            }

            executions = restoredExecutions;
            active = restoredActive;
            wakes = restoredWakes;
            currentTick = snapshot.tick;
            return true;
        }

        private static bool ValidProgress(in PhysicalActionProgress progress, PhysicalVerbBinding verb)
        {
            int count = verb.Definition.Stages.Count;
            if (progress.nextStage < 0 || progress.nextStage > count || progress.stageStartTick < progress.startTick ||
                progress.releaseCause is < PhysicalReleaseCause.None or > PhysicalReleaseCause.Death ||
                (progress.releaseCause != PhysicalReleaseCause.None && progress.phase != AgentActionPhase.Interrupt) ||
                (progress.releaseCommitted && (progress.phase != AgentActionPhase.Interrupt ||
                    progress.nextStage == 0 || verb.ReleaseEffectId == null)))
                return false;

            return progress.phase switch
            {
                AgentActionPhase.Execute => progress.nextStage < count,
                AgentActionPhase.Commit => progress.nextStage == count,
                AgentActionPhase.Interrupt => true,
                _ => false
            };
        }
    }
}
