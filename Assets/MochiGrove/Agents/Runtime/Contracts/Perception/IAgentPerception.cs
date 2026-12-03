using System;
using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Agents.Runtime
{
    /// <summary>Perception owns track state and commits observations for Appraisal, Memory, and MissionFlow.</summary>
    public interface IAgentPerception
    {
        void Advance(long tick);
        void InvalidateSight(in SubjectRef subject, long tick);
        void Scan(in SubjectRef observer, in SubjectRef subject, long tick, long expiresTick);
        void SenseTrace(in SubjectRef observer, in AgentTraceCandidate candidate, long tick);
        bool TryReadSight(in SubjectRef observer, in SubjectRef subject, long tick, out SightReading reading);
        bool TryReadActorSample(in SubjectRef observer, in SubjectRef subject, long tick,
            out AgentPerceptionSample sample, out IReadOnlyList<string> descriptionTags);
        event Action<AgentEvidence> Observed;
    }
}
