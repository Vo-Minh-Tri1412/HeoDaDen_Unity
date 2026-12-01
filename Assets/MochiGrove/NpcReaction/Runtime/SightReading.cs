using UnityEngine;

namespace MochiGrove.NpcReaction.Runtime
{
    public readonly struct SightReading
    {
        internal ReactionTarget Target { get; }
        public Vector3 Point { get; }
        public bool Visible => Target != null;

        internal SightReading(ReactionTarget target, Vector3 point)
        {
            Target = target;
            Point = point;
        }
    }
}
