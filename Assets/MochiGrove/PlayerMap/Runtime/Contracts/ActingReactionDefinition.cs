using System;

namespace MochiGrove.PlayerMap.Runtime
{
    public sealed class ActingReactionDefinition
    {
        public string Id { get; }
        public string NameKey { get; }
        public string SignalId { get; }
        public string QualifierId { get; }
        public long DurationTicks { get; }

        public ActingReactionDefinition(string id, string nameKey, string signalId, string qualifierId,
            long durationTicks)
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(nameKey) ||
                string.IsNullOrWhiteSpace(signalId) || string.IsNullOrWhiteSpace(qualifierId) || durationTicks <= 0)
                throw new ArgumentException("Invalid acting reaction definition.", nameof(id));

            (Id, NameKey, SignalId, QualifierId, DurationTicks) = (id, nameKey, signalId, qualifierId, durationTicks);
        }
    }
}
