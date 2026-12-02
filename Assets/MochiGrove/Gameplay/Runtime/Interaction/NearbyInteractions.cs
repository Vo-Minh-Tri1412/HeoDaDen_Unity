using System;
using MochiGrove.Gameplay.Runtime.Localization;
using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Interaction
{
    public sealed class NearbyInteractions
    {
        private const float ViewDirectionWeight = 0.75f;
        private readonly float range;
        private readonly float rangeSquared;
        private readonly Func<Vector3, Vector3, bool> obstructed;
        private readonly WorldInteraction[] actions;

        public NearbyInteractions(float range, Func<Vector3, Vector3, bool> obstructed, params WorldInteraction[] actions)
        {
            if (!float.IsFinite(range) || range <= 0) throw new ArgumentOutOfRangeException(nameof(range));
            if (actions == null || Array.IndexOf(actions, null) >= 0) throw new ArgumentException(nameof(actions));
            this.range = range;
            rangeSquared = range * range;
            this.obstructed = obstructed ?? throw new ArgumentNullException(nameof(obstructed));
            this.actions = (WorldInteraction[])actions.Clone();
        }

        public WorldInteraction TargetAt(Vector3 origin, Vector3 viewDirection = default) =>
            Find(origin, viewDirection, out bool blocked) is WorldInteraction action && !blocked ? action : null;

        public string PromptAt(Vector3 origin, Vector3 viewDirection = default, string bindingDisplay = null, StringTable strings = null) =>
            TargetAt(origin, viewDirection)?.FormatPrompt(bindingDisplay, strings);

        public InteractionOutcome TryExecute(Vector3 origin, Vector3 viewDirection = default)
        {
            var action = Find(origin, viewDirection, out bool blocked);
            if (action == null) return InteractionOutcome.NoTarget;
            if (blocked) return InteractionOutcome.Blocked;
            return action.Execute() ? InteractionOutcome.Completed : InteractionOutcome.Rejected;
        }

        private WorldInteraction Find(Vector3 origin, Vector3 viewDirection, out bool blocked)
        {
            WorldInteraction selected = null;
            Vector3 target = default;
            float bestScore = float.PositiveInfinity;
            bool hasView = viewDirection.sqrMagnitude > 1e-6f;
            Vector3 normalizedView = hasView ? viewDirection.normalized : Vector3.zero;
            foreach (var action in actions)
            {
                if (action.Position() is not Vector3 point) continue;
                Vector3 offset = point - origin;
                float distanceSquared = offset.sqrMagnitude;
                if (distanceSquared > rangeSquared) continue;
                float distance = Mathf.Sqrt(distanceSquared);
                float score = distance / range;
                if (hasView && distanceSquared > 1e-6f)
                {
                    float dot = Vector3.Dot(normalizedView, offset / distance);
                    score += (1f - dot) * 0.5f * ViewDirectionWeight;
                }
                if (!(score < bestScore)) continue;
                selected = action;
                target = point;
                bestScore = score;
            }
            blocked = selected != null && obstructed(origin, target);
            return selected;
        }
    }
}
