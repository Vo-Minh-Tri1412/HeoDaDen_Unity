namespace MochiGrove.Agents.Runtime
{
    public interface IWildlifeWorld
    {
        bool CanExecute(in WildlifeActionRequest request);
        bool TryCommit(in WildlifeActionRequest request, out AgentWorldPoint effectLocation);
    }
}
