namespace MochiGrove.TitanMission.Integration
{
    /// <summary>The checkpoint preparer classifies candidate reads for MissionStore's load selector.</summary>
    internal enum CheckpointReadStatus { Ready, Corrupt, UnsupportedVersion, MissingContent }
}
