using System;
using MochiGrove.Agents.Runtime;

namespace MochiGrove.TitanMission.Integration
{
    [Serializable]
    internal struct AgentEscapeSave
    {
        public string id, node;
        public AgentEvidenceSave sighting;
        public long tick;

        internal AgentEscapeSave(SecureEscapeFact value)
        {
            id = value.EscapeId;
            node = value.SecuredAtNodeId;
            sighting = new AgentEvidenceSave(value.Sighting);
            tick = value.EscapeTick;
        }

        internal SecureEscapeFact ToEscape() => new(id, sighting.ToEvidence(), node, tick);
    }
}
