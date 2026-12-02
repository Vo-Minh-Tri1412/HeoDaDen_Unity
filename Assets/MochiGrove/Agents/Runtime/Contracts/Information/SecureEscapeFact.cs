namespace MochiGrove.Agents.Runtime
{
    public readonly struct SecureEscapeFact
    {
        public string EscapeId { get; }
        public AgentEvidence Sighting { get; }
        public string SecuredAtNodeId { get; }
        public long EscapeTick { get; }

        public SecureEscapeFact(string escapeId, AgentEvidence sighting, string securedAtNodeId, long escapeTick)
        {
            EscapeId = escapeId;
            Sighting = sighting;
            SecuredAtNodeId = securedAtNodeId;
            EscapeTick = escapeTick;
        }
    }
}
