using System;
using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Actions
{
    /// <summary>Runs one tick timeline on an actor's shared action slot.</summary>
    public sealed class TimedAction
    {
        private readonly ActionCoordinator coordinator;
        private readonly ActionKind kind;
        private ActionToken token;

        public ActionTiming Timing { get; private set; }
        public int ElapsedTicks { get; private set; }
        public bool IsRunning => coordinator.Owns(token);
        public long ExecutionId => token.Value;
        public ActionPhase Phase => !IsRunning ? ActionPhase.None :
            ElapsedTicks < Timing.ActiveStart ? ActionPhase.Windup :
            ElapsedTicks < Timing.ActiveEnd ? ActionPhase.Active : ActionPhase.Recovery;
        public float MotionProgress => IsRunning ? Mathf.Clamp01((float)ElapsedTicks / Timing.MotionEnd) : 0;
        public float ExitBlend => IsRunning && Timing.ExitBlend > 0
            ? Mathf.Clamp01((float)(ElapsedTicks - Timing.MotionEnd) / Timing.ExitBlend)
            : 0;

        public TimedAction(ActionCoordinator coordinator, ActionKind kind)
        {
            if (kind == ActionKind.None) throw new ArgumentOutOfRangeException(nameof(kind));
            this.coordinator = coordinator ?? throw new ArgumentNullException(nameof(coordinator));
            this.kind = kind;
        }

        public bool TryBegin(ActionTiming timing)
        {
            if (!timing.IsValid || !coordinator.TryAcquire(kind, out var acquired)) return false;
            token = acquired;
            Timing = timing;
            ElapsedTicks = 0;
            return true;
        }

        public void Step()
        {
            if (IsRunning && ++ElapsedTicks >= Timing.Duration) Cancel();
        }

        public void Cancel() => coordinator.Release(token);
    }
}
