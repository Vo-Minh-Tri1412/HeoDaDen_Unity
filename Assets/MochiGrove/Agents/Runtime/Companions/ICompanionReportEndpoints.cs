namespace MochiGrove.Agents.Runtime.Companions
{
    public interface ICompanionReportEndpoints
    {
        bool TryReadPosition(AgentId actor, long tick, out AgentWorldPoint position);
        bool CanExchangeLocally(AgentId sender, AgentId recipient, long tick);
    }
}
