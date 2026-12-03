namespace MochiGrove.Agents.Runtime.TitanBehaviour
{
    public readonly struct TitanDecision
    {
        public readonly string IntentId, ObservationId;
        public readonly TitanTask Task;
        public readonly AgentWorldPoint? Target;

        public TitanDecision(string intentId, TitanTask task, string observationId, AgentWorldPoint? target) =>
            (IntentId, Task, ObservationId, Target) = (intentId, task, observationId, target);
    }
}
