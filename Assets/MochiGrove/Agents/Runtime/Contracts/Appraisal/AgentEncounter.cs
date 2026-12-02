using System.Collections.Generic;

namespace MochiGrove.Agents.Runtime
{
    /// <summary>A dated description as perceived by the original observer.</summary>
    public readonly struct AgentEncounter
    {
        public string EncounterId { get; }
        public AgentId Observer { get; }
        public AgentId RecognizedTarget { get; }
        public AgentWorldPoint Location { get; }
        public long ObservedTick { get; }
        public long ExpiresTick { get; }
        public float Confidence01 { get; }
        public IReadOnlyList<string> DescriptionTags { get; }

        public AgentEncounter(string encounterId, AgentId observer, AgentId recognizedTarget,
            AgentWorldPoint location, long observedTick, long expiresTick, float confidence01,
            IReadOnlyList<string> descriptionTags)
        {
            EncounterId = encounterId;
            Observer = observer;
            RecognizedTarget = recognizedTarget;
            Location = location;
            ObservedTick = observedTick;
            ExpiresTick = expiresTick;
            Confidence01 = confidence01;
            DescriptionTags = descriptionTags;
        }
    }
}
