using System;
using UnityEngine;

namespace MochiGrove.Agents.Runtime
{
    [Serializable]
    public sealed class AgentRecord
    {
        [SerializeField] private AgentId id;
        [SerializeField] private string archetypeId;

        public AgentId Id => id;
        public string ArchetypeId => archetypeId;
        public string regionId;
        public Vector3 position;
        public Quaternion rotation = Quaternion.identity;
        public AgentDetail detail;
        public AgentNeeds needs;
        public PartCondition[] parts = Array.Empty<PartCondition>();
        public SocketAttachment[] attachments = Array.Empty<SocketAttachment>();
        public AgentAction action = new();
        public long nextScanTick = -1;
        public long nextEvaluateTick = -1;

        public AgentRecord(AgentId id, string archetypeId)
        {
            if (!id.IsValid) throw new ArgumentException("Expected a stable agent ID.", nameof(id));
            if (string.IsNullOrWhiteSpace(archetypeId) || archetypeId != archetypeId.Trim())
                throw new ArgumentException("Expected a stable archetype ID.", nameof(archetypeId));
            this.id = id;
            this.archetypeId = archetypeId;
        }
    }
}
