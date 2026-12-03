using System;
using System.Collections.Generic;
using System.Linq;

namespace MochiGrove.PlayerMap.Runtime.Knowledge
{
    /// <summary>In-memory section for checkpoint preparation. The host owns serialization and migration.</summary>
    public sealed class KnowledgeSnapshot
    {
        public static int CurrentVersion => 1;
        public int Version { get; }
        public string AttemptId { get; }
        public string RecipientId { get; }
        public long CheckpointTick { get; }
        public IReadOnlyList<KnowledgeEntry> Entries { get; }
        public IReadOnlyDictionary<string, KnowledgeSightSample> LastSight { get; }

        public KnowledgeSnapshot(int version, string attemptId, string recipientId, long checkpointTick,
            IEnumerable<KnowledgeEntry> entries, IReadOnlyDictionary<string, KnowledgeSightSample> lastSight = null)
        {
            Version = version;
            AttemptId = attemptId;
            RecipientId = recipientId;
            CheckpointTick = checkpointTick;
            Entries = Array.AsReadOnly(entries.ToArray());
            var samples = lastSight != null
                ? new Dictionary<string, KnowledgeSightSample>(lastSight, StringComparer.Ordinal)
                : new Dictionary<string, KnowledgeSightSample>(StringComparer.Ordinal);
            LastSight = new System.Collections.ObjectModel.ReadOnlyDictionary<string, KnowledgeSightSample>(samples);
        }
    }
}
