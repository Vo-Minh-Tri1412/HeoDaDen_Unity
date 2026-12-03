namespace MochiGrove.TitanMission.Integration
{
    /// <summary>The sandbox checkpoint preparer validates owner snapshots for MissionStore and the restore integrator.</summary>
    internal interface ISandboxCheckpointPreparation
    {
        CheckpointReadStatus TryPrepare(MissionCheckpoint candidate, out PreparedSandboxCheckpoint prepared,
            out string diagnostic);
    }
}
