namespace MochiGrove.Agents.Runtime
{
    public readonly struct CasualtyObservation
    {
        public string DeathId { get; }
        public AgentEvidence Evidence { get; }

        public CasualtyObservation(string deathId, AgentEvidence evidence)
        {
            DeathId = deathId;
            Evidence = evidence;
        }
    }
}
