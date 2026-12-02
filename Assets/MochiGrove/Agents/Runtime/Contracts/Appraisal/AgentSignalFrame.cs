using System.Collections.Generic;

namespace MochiGrove.Agents.Runtime
{
    /// <summary>Authoritative emissions for the world sampler.</summary>
    public readonly struct AgentSignalFrame
    {
        public AgentId Actor { get; }
        public AgentWorldPoint Position { get; }
        public long Tick { get; }
        public IReadOnlyList<AgentSignalValue> Signals { get; }

        public AgentSignalFrame(AgentId actor, AgentWorldPoint position, long tick,
            IReadOnlyList<AgentSignalValue> signals)
        {
            Actor = actor;
            Position = position;
            Tick = tick;
            Signals = signals;
        }
    }
}
