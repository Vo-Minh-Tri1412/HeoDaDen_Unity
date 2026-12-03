using System;
using MochiGrove.Agents.Runtime;

namespace MochiGrove.TitanMission.Integration
{
    [Serializable]
    internal struct AgentCasualtyProofSave
    {
        public string death;
        public AgentEvidenceSave evidence;

        internal AgentCasualtyProofSave(CasualtyObservation value)
        {
            death = value.DeathId;
            evidence = new AgentEvidenceSave(value.Evidence);
        }

        internal CasualtyObservation ToObservation() => new(death, evidence.ToEvidence());
    }
}
