using System;

namespace MochiGrove.TitanMission.Integration
{
    /// <summary>The checkpoint preparer supplies a validated candidate for MissionStore and the restore integrator.</summary>
    internal sealed class PreparedSandboxCheckpoint
    {
        internal MissionCheckpoint Checkpoint { get; }
        internal string AttemptId { get; }
        internal long Tick { get; }

        internal PreparedSandboxCheckpoint(MissionCheckpoint checkpoint, string attemptId, long tick)
        {
            Checkpoint = checkpoint ?? throw new ArgumentNullException(nameof(checkpoint));
            if (string.IsNullOrWhiteSpace(attemptId))
                throw new ArgumentException("Expected an attempt ID.", nameof(attemptId));
            if (tick < 0)
                throw new ArgumentOutOfRangeException(nameof(tick));

            AttemptId = attemptId;
            Tick = tick;
        }
    }
}
