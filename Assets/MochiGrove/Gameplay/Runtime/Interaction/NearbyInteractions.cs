using System;
using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Interaction
{
    public sealed class NearbyInteractions
    {
        private readonly float rangeSquared;
        private readonly Func<Vector3, Vector3, bool> obstructed;
        private readonly WorldInteraction[] actions;

        public NearbyInteractions(float range, Func<Vector3, Vector3, bool> obstructed, params WorldInteraction[] actions)
        {
            if (!float.IsFinite(range) || range <= 0) throw new ArgumentOutOfRangeException(nameof(range));
            if (actions == null || Array.IndexOf(actions, null) >= 0) throw new ArgumentException(nameof(actions));
            rangeSquared = range * range;
            this.obstructed = obstructed ?? throw new ArgumentNullException(nameof(obstructed));
            this.actions = (WorldInteraction[])actions.Clone();
        }

        public string PromptAt(Vector3 origin) => Find(origin, out bool blocked) is WorldInteraction action && !blocked
            ? action.Prompt : null;

        public InteractionOutcome TryExecute(Vector3 origin)
        {
            var action = Find(origin, out bool blocked);
            if (action == null) return InteractionOutcome.NoTarget;
            if (blocked) return InteractionOutcome.Blocked;
            return action.Execute() ? InteractionOutcome.Completed : InteractionOutcome.Rejected;
        }

        private WorldInteraction Find(Vector3 origin, out bool blocked)
        {
            WorldInteraction selected = null;
            Vector3 target = default;
            float best = rangeSquared;
            foreach (var action in actions)
            {
                if (action.Position() is not Vector3 point) continue;
                float distance = (point - origin).sqrMagnitude;
                if (!(distance <= best) || (selected != null && distance == best)) continue;
                selected = action;
                target = point;
                best = distance;
            }
            blocked = selected != null && obstructed(origin, target);
            return selected;
        }
    }
}
