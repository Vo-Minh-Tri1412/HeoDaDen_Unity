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

        public float SightRange => sightRange;
        public float FieldOfView => fieldOfView;
        public float RecognitionSeconds => recognitionSeconds;
        public float SightMemorySeconds => sightMemorySeconds;
        public float ClueMemorySeconds => clueMemorySeconds;
        public float ScanInterval => scanInterval;
        public float MoveSpeed => moveSpeed;
        public float WithdrawalDistance => withdrawalDistance;
    }
}
