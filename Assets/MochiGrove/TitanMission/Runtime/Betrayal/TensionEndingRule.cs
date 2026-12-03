using System;
using MochiGrove.Agents.Runtime.Wanted;
using UnityEngine;

namespace MochiGrove.TitanMission.Runtime.Betrayal
{
    [Serializable]
    public struct TensionEndingRule
    {
        // TODO(author) Author outcome IDs and choose the inclusive cutoffs.
        [SerializeField] private string outcomeId;
        [SerializeField, Min(0)] private float minimumWar, maximumWar, minimumSupport, maximumSupport;
        [SerializeField] private SubjectKnowledgeLevel minimumKnowledge, maximumKnowledge;

        public string OutcomeId => outcomeId;
        public bool IsValid => !string.IsNullOrWhiteSpace(outcomeId) &&
            TensionDefinition.ValidWeight(minimumWar) && TensionDefinition.ValidWeight(maximumWar) &&
            TensionDefinition.ValidWeight(minimumSupport) && TensionDefinition.ValidWeight(maximumSupport) &&
            minimumWar <= maximumWar && minimumSupport <= maximumSupport &&
            Enum.IsDefined(typeof(SubjectKnowledgeLevel), minimumKnowledge) &&
            Enum.IsDefined(typeof(SubjectKnowledgeLevel), maximumKnowledge) && minimumKnowledge <= maximumKnowledge;

        public bool Matches(TensionSummary summary) =>
            summary.WarPressure >= minimumWar && summary.WarPressure <= maximumWar &&
            summary.PublicSupport >= minimumSupport && summary.PublicSupport <= maximumSupport &&
            summary.Knowledge >= minimumKnowledge && summary.Knowledge <= maximumKnowledge;
    }
}
