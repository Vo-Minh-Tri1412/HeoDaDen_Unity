namespace MochiGrove.Agents.Runtime
{
    /// <summary>Schedule owns search focus and claims for Information, Agent decisions, and PhysicalActions.</summary>
    public interface ISearchRoutine
    {
        bool TryInvestigate(AgentId actor, in AgentEvidence evidence, long tick);
        bool TryApplyOrder(AgentId actor, in SearchOrder order, long tick);
        bool TryGetSearchFocus(AgentId actor, long tick, out AgentWorldPoint center, out float uncertaintyMeters);
    }
}
