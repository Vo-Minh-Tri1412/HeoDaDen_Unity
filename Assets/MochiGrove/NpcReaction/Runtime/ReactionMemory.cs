using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.NpcReaction.Runtime
{
    public sealed class ReactionMemory
    {
        private readonly Dictionary<string, double> firstWitnessed = new Dictionary<string, double>(System.StringComparer.Ordinal);
        private ReactionTarget visibleTarget;
        private double visibleSince;
        private double lastSeenAt;
        private double clueAt;
        public bool Visible { get; private set; }
        public bool HasLastSeen { get; private set; }
        public Vector3 LastSeen { get; private set; }
        public string LastSeenIdentity { get; private set; }
        public string ConfirmedIdentity { get; private set; }
        public bool ConfirmationThisTick { get; private set; }
        public bool HasClue { get; private set; }
        public Vector3 CluePosition { get; private set; }
        public ClueOrigin ClueOrigin { get; private set; }
        public string ClueReporter { get; private set; }

        public bool TryFirstWitnessedAt(string identity, out double at) => firstWitnessed.TryGetValue(identity, out at);

        public bool RecordClue(Vector3 point, double now, ClueOrigin origin, string reporter = null)
        {
            if (!double.IsFinite(now) || now < 0 || !float.IsFinite(point.x) || !float.IsFinite(point.y) ||
                !float.IsFinite(point.z) || HasClue && now < clueAt) return false;
            HasClue = true;
            CluePosition = point;
            ClueOrigin = origin;
            ClueReporter = origin == ClueOrigin.Reported ? reporter : null;
            clueAt = now;
            return true;
        }

        internal void Observe(SightReading reading, double now, float recognitionSeconds, float sightSeconds, float clueSeconds)
        {
            ConfirmationThisTick = false;
            Visible = reading.Visible;
            if (HasClue && now - clueAt >= clueSeconds) ClearClue();

            if (!Visible)
            {
                visibleTarget = null;
                ConfirmedIdentity = null;
                if (HasLastSeen && now - lastSeenAt >= sightSeconds)
                {
                    HasLastSeen = false;
                    LastSeen = default;
                    LastSeenIdentity = null;
                }
                return;
            }

            if (visibleTarget != reading.Target)
            {
                visibleSince = now;
                visibleTarget = reading.Target;
                ConfirmedIdentity = null;
            }
            HasLastSeen = true;
            LastSeen = reading.Point;
            lastSeenAt = now;
            if (ConfirmedIdentity == null && now - visibleSince >= recognitionSeconds)
            {
                ConfirmedIdentity = reading.Target.Identity;
                // The first observed timestamp survives temporary loss. A new recognition episode
                // can emit an observation again without changing the original witness order.
                firstWitnessed.TryAdd(ConfirmedIdentity, now);
                ConfirmationThisTick = true;
            }
            LastSeenIdentity = ConfirmedIdentity;
        }

        public void Observe(SightReading reading, double now, ReactionProfile profile) =>
            Observe(reading, now, profile.RecognitionSeconds, profile.SightMemorySeconds, profile.ClueMemorySeconds);

        internal void ClearClue()
        {
            HasClue = false;
            CluePosition = default;
            ClueReporter = null;
        }
    }
}
