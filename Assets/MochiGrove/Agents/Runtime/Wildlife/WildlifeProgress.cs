namespace MochiGrove.Agents.Runtime
{
    internal sealed class WildlifeProgress
    {
        public long LastTick = -1;
        public string InteractionRef;
        public RoutineActivity? Routine;
        public string TraceIntentId;
        public string TraceInteractionRef;
        public AgentTrace Trace;
    }
}
