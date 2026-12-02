using System.Collections.Generic;

namespace MochiGrove.Agents.Runtime
{
    public readonly struct WildlifeOpportunity
    {
        public string InteractionRef { get; }
        public AgentEvidence Evidence { get; }
        public IReadOnlyList<string> PerceivedTags { get; }

        public WildlifeOpportunity(string interactionRef, AgentEvidence evidence,
            IReadOnlyList<string> perceivedTags)
        {
            InteractionRef = interactionRef;
            Evidence = evidence;
            PerceivedTags = perceivedTags;
        }
    }
}
