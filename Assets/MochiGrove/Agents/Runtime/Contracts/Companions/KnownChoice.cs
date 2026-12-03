namespace MochiGrove.Agents.Runtime.Contracts.Companions
{
    /// <summary>The qualified choice-evidence adapter supplies a known incident for Companion affinity.</summary>
    public readonly struct KnownChoice
    {
        public readonly string IncidentId, EvidenceId, PolicyId;
        public readonly AgentId Decider, Observer;
        public readonly long Tick;
        public KnownChoice(string incidentId, string evidenceId, string policyId,
            AgentId decider, AgentId observer, long tick)
        {
            IncidentId = incidentId; EvidenceId = evidenceId; PolicyId = policyId;
            Decider = decider; Observer = observer; Tick = tick;
        }
    }
}
