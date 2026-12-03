namespace MochiGrove.Agents.Runtime
{
    public sealed partial class AgentRoutine
    {
        internal bool OwnsInterruption(AgentId actor, string token) =>
            actors.TryGetValue(actor, out var state) && state.InterruptionId == token;

        internal bool CanInterrupt(AgentId actor) =>
            actors.TryGetValue(actor, out var state) && state.InterruptionId == null;
    }
}
