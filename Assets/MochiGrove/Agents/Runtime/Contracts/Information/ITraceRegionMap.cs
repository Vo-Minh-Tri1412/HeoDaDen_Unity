namespace MochiGrove.Agents.Runtime
{
    /// <summary>World Integration owns region transforms used by Information's long-range candidate query.</summary>
    public interface ITraceRegionMap
    {
        bool TryProject(in AgentWorldPoint point, string targetRegionId, out AgentWorldPoint projected);
    }
}
