using System;
using System.Collections.Generic;
using MochiGrove.Dialogue.Runtime.Ports;

namespace MochiGrove.Dialogue.Runtime
{
    /// <summary>Immutable section data for the host's checkpoint codec.</summary>
    public sealed class DialogueHistorySnapshot
    {
        public const int CurrentVersion = 1;

        public int Version { get; }
        public string AttemptId { get; }
        public IReadOnlyList<DialogueRepeatRead> Rows { get; }

        public DialogueHistorySnapshot(int version, string attemptId, IEnumerable<DialogueRepeatRead> rows)
        {
            if (rows == null)
                throw new ArgumentNullException(nameof(rows));
            Version = version;
            AttemptId = attemptId;
            Rows = new List<DialogueRepeatRead>(rows).AsReadOnly();
        }
    }
}
