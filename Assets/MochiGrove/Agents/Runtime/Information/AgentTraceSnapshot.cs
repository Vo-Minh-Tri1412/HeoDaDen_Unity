namespace MochiGrove.Agents.Runtime
{
    /// <summary>Trusted, detached records for the host's versioned world checkpoint.</summary>
    public sealed class AgentTraceSnapshot
    {
        public const int CurrentVersion = 1;
        public int Version { get; set; } = CurrentVersion;
        public (AgentTrace Trace, long ChangedTick)[] Traces { get; set; }
        public string[] RemovedTraceIds { get; set; }
    }
}
