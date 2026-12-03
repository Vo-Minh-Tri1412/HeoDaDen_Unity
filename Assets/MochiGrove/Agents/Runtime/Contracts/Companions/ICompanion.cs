using System;

namespace MochiGrove.Agents.Runtime.Contracts.Companions
{
    /// <summary>Companion owns affinity, accepted work, and risk decisions for Interaction and MissionFlow.</summary>
    public interface ICompanion
    {
        bool TryPropose(in CompanionRequest request, long tick, out ReplyFact reply);
        bool RecordKnownChoice(in KnownChoice choice);
        int ReadAffinity(AgentId observer, AgentId toward);
        void Step(AgentId agent, long tick);
        event Action<ReplyFact> Decided;
    }
}
