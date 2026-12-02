namespace MochiGrove.Agents.Runtime
{
    /// <summary>Trusted projection for simulation gates and player feedback.</summary>
    public readonly struct AgentAttention
    {
        public AgentId Observer { get; }
        public AgentId ObservedActor { get; }
        public AgentWorldPoint ObserverPosition { get; }
        public AgentAttitude Attitude { get; }
        public float Detection01 { get; }
        public long SampleTick { get; }
        public long ExpiresTick { get; }

        public AgentAttention(AgentId observer, AgentId observedActor, AgentWorldPoint observerPosition,
            AgentAttitude attitude, float detection01, long sampleTick, long expiresTick)
        {
            Observer = observer;
            ObservedActor = observedActor;
            ObserverPosition = observerPosition;
            Attitude = attitude;
            Detection01 = detection01;
            SampleTick = sampleTick;
            ExpiresTick = expiresTick;
        }
    }
}
