using System.Collections.Generic;

namespace MochiGrove.Agents.Runtime
{
    public readonly struct AgentSignalValue
    {
        public string SignalId { get; }
        public float Strength { get; }
        public IReadOnlyList<string> QualifierIds { get; }

        public AgentSignalValue(string signalId, float strength, IReadOnlyList<string> qualifierIds)
        {
            SignalId = signalId;
            Strength = strength;
            QualifierIds = qualifierIds;
        }
    }
}
