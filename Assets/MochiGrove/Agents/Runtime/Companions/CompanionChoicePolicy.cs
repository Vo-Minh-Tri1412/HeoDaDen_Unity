using System;

namespace MochiGrove.Agents.Runtime.Companions
{
    public sealed class CompanionChoicePolicy
    {
        public string Id { get; }
        public string IncidentGroup { get; }
        public string ReasonId { get; }
        public int Delta { get; }
        public int Priority { get; }

        public CompanionChoicePolicy(string id, string incidentGroup, string reasonId, int delta, int priority)
        {
            if (!InformationReadings.HasId(id) || !InformationReadings.HasId(incidentGroup) ||
                !InformationReadings.HasId(reasonId) || delta < -100 || delta > 100)
                throw new ArgumentException("Invalid companion choice policy.");
            Id = id;
            IncidentGroup = incidentGroup;
            ReasonId = reasonId;
            Delta = delta;
            Priority = priority;
        }
    }
}
