using System;
using System.Collections.Generic;
using System.Linq;

namespace MochiGrove.Agents.Runtime
{
    /// <summary>Value records for mapping into the host's versioned checkpoint.</summary>
    public sealed class RoutineSnapshot
    {
        public const int CurrentVersion = 1;

        public int Version { get; }
        public IReadOnlyList<RoutineProgress> Progress { get; }
        public IReadOnlyList<RoutineCheckInRecord> CheckIns { get; }
        public IReadOnlyList<LearnedRoutine> Knowledge { get; }

        public RoutineSnapshot(int version, IEnumerable<RoutineProgress> progress, IEnumerable<RoutineCheckInRecord> checkIns,
            IEnumerable<LearnedRoutine> knowledge)
        {
            Version = version;
            Progress = Array.AsReadOnly(progress.ToArray());
            CheckIns = Array.AsReadOnly(checkIns.ToArray());
            Knowledge = Array.AsReadOnly(knowledge.ToArray());
        }
    }
}
