using System;

namespace MochiGrove.PlayerMap.Runtime
{
    /// <summary>Feedback from a committed incident. The key is resolved by GameStrings in the HUD.</summary>
    public readonly struct CornerNotice
    {
        public readonly string IncidentId, TextKey;
        public readonly long CommittedTick;
        public readonly long DurationTicks;

        public CornerNotice(string incidentId, string textKey, long committedTick, long durationTicks)
        {
            if (string.IsNullOrWhiteSpace(incidentId) || string.IsNullOrWhiteSpace(textKey) ||
                committedTick < 0 || durationTicks <= 0)
                throw new ArgumentException("Invalid committed incident notice.", nameof(incidentId));

            (IncidentId, TextKey, CommittedTick, DurationTicks) =
                (incidentId, textKey, committedTick, durationTicks);
        }
    }
}
