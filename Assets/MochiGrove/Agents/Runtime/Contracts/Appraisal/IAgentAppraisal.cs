using System;
using System.Collections.Generic;

namespace MochiGrove.Agents.Runtime
{
    /// <summary>Appraisal owns attitude and episode state consumed by Agent decisions and PhysicalActions.</summary>
    public interface IAgentAppraisal : IAgentAttention
    {
        AppraisalDecision Evaluate(AgentId perceivedActor, AgentWorldPoint observerPosition,
            in AgentPerceptionSample perception, in AppraisalContext context, AppraisalProfile profile, string currentIntentId);
        void EndPerception(AgentId observer, string trackId, long tick);

        AppraisalDecision EvaluateAt(long tick, AgentId perceivedActor, AgentWorldPoint observerPosition,
            in AgentPerceptionSample perception, in AppraisalContext context, AppraisalProfile profile,
            string currentIntentId) =>
            EvaluateAt(tick, perceivedActor, observerPosition, perception, context, profile, currentIntentId, null);

        /// <summary>Compatibility overload for the existing writer's sampler-filtered description tags.</summary>
        AppraisalDecision EvaluateAt(long tick, AgentId perceivedActor, AgentWorldPoint observerPosition,
            in AgentPerceptionSample perception, in AppraisalContext context, AppraisalProfile profile,
            string currentIntentId, IReadOnlyList<string> descriptionTags);

        /// <summary>Requires an Appraisal writer enrolled for qualified clues.</summary>
        AppraisalDecision EvaluateClue(AgentId recipient, long tick, in AgentEvidence evidence,
            in AppraisalContext context, AppraisalProfile profile, string currentIntentId) =>
            throw new NotSupportedException("The legacy Appraisal writer cannot evaluate evidence clues.");

        /// <summary>Legacy writers leave disposition unqualified until they support a track-based read.</summary>
        bool TryReadDisposition(AgentId observer, string trackId, long tick, out AgentAttitude attitude)
        {
            attitude = default;
            return false;
        }
    }
}
