using System;

namespace MochiGrove.Agents.Runtime.Claims
{
    [Serializable]
    public sealed class ClaimSave
    {
        public string id, definition, scope, exposedBy;
        public AgentId speaker, listener, subject;
        public EvidenceCriterion contradiction;
        public int trustLoss;
        public long fromTick, throughTick, spokenAt, exposedAt = -1;

        internal ClaimSave Copy() => (ClaimSave)MemberwiseClone();
    }
}
