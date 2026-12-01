using UnityEngine;

namespace MochiGrove.NpcReaction.Runtime
{
    // An estimated noise/trace position. It deliberately carries no target reference or identity.
    public readonly struct ReactionClue
    {
        public Vector3 Position { get; }
        public float AudibleRange { get; }

        public ReactionClue(Vector3 position, float audibleRange)
        {
            Position = position;
            AudibleRange = audibleRange;
        }

        internal bool IsValid => float.IsFinite(Position.x) && float.IsFinite(Position.y) &&
            float.IsFinite(Position.z) && float.IsFinite(AudibleRange) && AudibleRange > 0;
    }
}
