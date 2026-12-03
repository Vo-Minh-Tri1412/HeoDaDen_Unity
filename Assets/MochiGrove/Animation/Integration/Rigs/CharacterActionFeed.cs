using System;
using MochiGrove.Animation.Runtime.Contracts;
using MochiGrove.Gameplay.Runtime.Actions;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.Gameplay.Runtime.Presentation;
using static MochiGrove.Animation.Integration.Rigs.CharacterActionProfile;

namespace MochiGrove.Animation.Integration.Rigs
{
    public sealed class CharacterActionFeed : ICharacterActionView
    {
        private readonly IActionAnimation timeline;
        private readonly AnimationRoleRead role;
        private readonly string castId;
        private ActionExecutionId execution;
        private ActionKind kind;
        private string segment;
        private int sequence;
        private long finishTick;

        public CharacterActionFeed(IActionAnimation timeline, AnimationRoleRead role, string castId)
        {
            this.timeline = timeline ?? throw new ArgumentNullException(nameof(timeline));
            this.role = role;
            this.castId = castId;
        }

        public void ReadMelee(string actionId, long number, ActionTiming timing, int elapsed, long tick)
        {
            if (!Begin(actionId, ActionKind.Melee, number, tick)) return;
            // The player advances its first elapsed tick during the admission step.
            long start = tick - Math.Max(1, elapsed);
            finishTick = start + timing.Duration;
            if (elapsed < timing.ActiveStart) Phase(Entry, VisualPhase.Entry, tick, Math.Max(tick, start + timing.ActiveStart));
            else if (elapsed < timing.ActiveEnd)
            {
                if (Phase(Active, VisualPhase.Execute, tick, start + timing.ActiveEnd)) Mark(HitOpen, tick);
            }
            else
            {
                if (segment == Active) Mark(HitClose, tick);
                Phase(Recovery, VisualPhase.Recovery, tick, Math.Max(tick, start + timing.MotionEnd));
            }
        }

        public void ReadCast(long number, long tick)
        {
            if (Begin(castId, ActionKind.Ability, number, tick) && segment == null)
                Phase(Entry, VisualPhase.Entry, tick, null);
        }

        public void CommitCast(long number, long tick, int motionTicks, int recoveryTicks)
        {
            ReadCast(number, tick);
            if (kind != ActionKind.Ability || execution.Number != number || segment != Entry) return;
            Mark(Release, tick);
            Phase(Recovery, VisualPhase.Recovery, tick, tick + motionTicks);
            finishTick = tick + recoveryTicks;
        }

        public void CommitMeleeContact(long tick)
        {
            if (kind == ActionKind.Melee && segment == Active) Mark(Contact, tick);
        }

        public void End(long tick)
        {
            if (kind == ActionKind.None) return;
            if (segment == Active) Mark(HitClose, tick);
            if (tick < finishTick || segment == Entry)
                timeline.Sync(new AnimationPhaseRead(execution, ++sequence, VisualPhase.Interrupt, Interrupt, tick, tick, tick));
            timeline.Sync(new AnimationPhaseRead(execution, ++sequence, VisualPhase.Finished, null, tick, tick, tick));
            kind = ActionKind.None;
            segment = null;
        }

        public bool TrySample(long tick, out ActionKind action, out double clipSeconds)
        {
            action = kind;
            clipSeconds = 0;
            if (!timeline.TrySample(role.Subject, tick, out var track)) return false;
            clipSeconds = track.ClipSeconds;
            return true;
        }

        public bool Restore(string actionId, ActionKind ownerKind, long number, int ownerSequence, VisualPhase phase,
            string ownerSegment, long phaseStart, long? phaseEnd, long ownerFinish, long savedTick)
        {
            if (kind != ActionKind.None || ownerKind is not (ActionKind.Ability or ActionKind.Melee) ||
                phase == VisualPhase.Finished || ownerFinish < savedTick || ownerSequence < 0 ||
                phaseStart < 0 || phaseStart > savedTick || phaseEnd < phaseStart)
                return false;
            if (!Begin(actionId, ownerKind, number, savedTick, BindMode.Restore)) return false;
            if (!timeline.Sync(new AnimationPhaseRead(execution, ownerSequence, phase, ownerSegment,
                savedTick, phaseStart, phaseEnd)))
            {
                End(savedTick);
                return false;
            }
            segment = ownerSegment;
            sequence = ownerSequence;
            finishTick = ownerFinish;
            return true;
        }

        private bool Begin(string actionId, ActionKind action, long number, long tick, BindMode mode = BindMode.Live)
        {
            if (kind == action && execution.Number == number) return true;
            End(tick);
            var next = new ActionExecutionId(role.Subject, number);
            if (timeline.Bind(new AnimationRequest(actionId, next, role, null, tick, mode)) == BindResult.Rejected)
                return false;
            execution = next;
            kind = action;
            sequence = 0;
            finishTick = long.MaxValue;
            return true;
        }

        private bool Phase(string id, VisualPhase phase, long tick, long? end)
        {
            if (segment == id || !timeline.Sync(new AnimationPhaseRead(execution, ++sequence, phase, id, tick, tick, end)))
                return false;
            segment = id;
            return true;
        }

        private void Mark(string markerId, long tick) =>
            timeline.Mark(new AnimationAnchorRead(execution, ++sequence, markerId, tick));
    }
}
