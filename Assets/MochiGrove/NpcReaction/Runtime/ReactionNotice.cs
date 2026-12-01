using UnityEngine;

namespace MochiGrove.NpcReaction.Runtime
{
    // Observations and reports carry only confirmed identity and the sampled visible point.
    public readonly struct ReactionNotice
    {
        public NpcReactionAgent Observer { get; }
        public ReactionNoticeKind Kind { get; }
        public string Identity { get; }
        public Vector3 ObservedPoint { get; }
        public double At { get; }
        public double FirstWitnessedAt { get; }

        internal ReactionNotice(NpcReactionAgent observer, ReactionNoticeKind kind, string identity,
            Vector3 position, double at, double firstWitnessedAt)
        {
            Observer = observer;
            Kind = kind;
            Identity = identity;
            ObservedPoint = position;
            At = at;
            FirstWitnessedAt = firstWitnessedAt;
        }
    }
}
