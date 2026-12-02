namespace MochiGrove.Agents.Runtime
{
    public interface IAgentSignalSource
    {
        bool TryRead(AgentId actor, long tick, out AgentSignalFrame frame);
    }
}
