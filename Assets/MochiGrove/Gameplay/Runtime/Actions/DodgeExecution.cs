using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Actions
{
    internal sealed class DodgeExecution
    {
        private readonly ActionTiming timing;
        private readonly float distance;
        private Vector3 direction;
        internal TimedAction Timeline { get; }
        internal bool EvadesHits => Timeline.Phase == ActionPhase.Active;

        internal DodgeExecution(ActionCoordinator coordinator, DodgeDefinition definition)
        {
            Timeline = new TimedAction(coordinator, ActionKind.Dodge);
            (timing, distance) = definition.Snapshot();
        }

        internal bool TryBegin(Vector3 heading)
        {
            heading.y = 0;
            if (!float.IsFinite(heading.x) || !float.IsFinite(heading.z) || heading.sqrMagnitude < .0001f ||
                !Timeline.TryBegin(timing))
                return false;
            direction = heading.normalized;
            return true;
        }

        internal Vector3 Step()
        {
            Timeline.Step();
            if (!EvadesHits) return Vector3.zero;
            float ticks = timing.ActiveEnd - timing.ActiveStart;
            float from = (Timeline.ElapsedTicks - timing.ActiveStart) / ticks;
            float to = from + 1 / ticks;
            return direction * (distance * (Ease(to) - Ease(from)));
        }

        private static float Ease(float progress) => progress * progress * (3 - 2 * progress);
    }
}
