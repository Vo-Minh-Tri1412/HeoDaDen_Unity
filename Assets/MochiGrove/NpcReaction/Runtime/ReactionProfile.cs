using System;
using UnityEngine;

namespace MochiGrove.NpcReaction.Runtime
{
    [CreateAssetMenu(menuName = "MochiGrove/NPC/Reaction Profile")]
    public sealed class ReactionProfile : ScriptableObject
    {
        [SerializeField, Min(0.1f)] private float sightRange = 18;
        [SerializeField, Range(1, 360)] private float fieldOfView = 140;
        [SerializeField, Min(0)] private float recognitionSeconds = .5f;
        [SerializeField, Min(.1f)] private float sightMemorySeconds = 5;
        [SerializeField, Min(.1f)] private float clueMemorySeconds = 3;
        [SerializeField, Min(.01f)] private float scanInterval = .05f;
        [SerializeField, Min(.1f)] private float moveSpeed = 1.6f;
        [SerializeField, Min(.1f)] private float withdrawalDistance = 2.5f;
        [SerializeField] private ReactionRule[] rules;

        public float SightRange => sightRange;
        public float FieldOfView => fieldOfView;
        public float RecognitionSeconds => recognitionSeconds;
        public float SightMemorySeconds => sightMemorySeconds;
        public float ClueMemorySeconds => clueMemorySeconds;
        public float ScanInterval => scanInterval;
        public float MoveSpeed => moveSpeed;
        public float WithdrawalDistance => withdrawalDistance;
        internal ReactionRule[] Rules => rules;

        internal void Validate()
        {
            if (!Positive(sightRange) || !Positive(fieldOfView) || fieldOfView > 360 ||
                !float.IsFinite(recognitionSeconds) || recognitionSeconds < 0 ||
                !Positive(sightMemorySeconds) || !Positive(clueMemorySeconds) ||
                !Positive(scanInterval) || !Positive(moveSpeed) || !Positive(withdrawalDistance) ||
                rules == null || rules.Length == 0)
                throw new InvalidOperationException("Reaction profile has invalid tuning or no decision rules.");

            for (int i = 0; i < rules.Length; ++i)
            {
                var rule = rules[i];
                if (rule == null || rule.All == null || rule.All.Length == 0 || !Enum.IsDefined(typeof(ReactionAction), rule.Action))
                    throw new InvalidOperationException("Each reaction rule needs conditions and a valid action.");
                foreach (var condition in rule.All)
                    if (!Enum.IsDefined(typeof(ReactionCondition), condition))
                        throw new InvalidOperationException("Invalid reaction condition.");
            }
            var final = rules[rules.Length - 1];
            if (final.All.Length != 1 || final.All[0] != ReactionCondition.Always)
                throw new InvalidOperationException("The last reaction rule must be an Always fallback.");
        }

        private static bool Positive(float value) => float.IsFinite(value) && value > 0;
    }
}
