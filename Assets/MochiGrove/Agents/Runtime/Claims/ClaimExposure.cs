namespace MochiGrove.Agents.Runtime.Claims
{
    public readonly struct ClaimExposure
    {
        public readonly string ClaimId, DefinitionId, ScopeId, EvidenceId;
        public readonly AgentId Speaker, Recipient, Subject;
        public readonly long Tick;

        internal ClaimExposure(ClaimSave claim)
        {
            (ClaimId, DefinitionId, ScopeId, EvidenceId) =
                (claim.id, claim.definition, claim.scope, claim.exposedBy);
            (Speaker, Recipient, Subject, Tick) = (claim.speaker, claim.listener, claim.subject, claim.exposedAt);
        }
    }
}
