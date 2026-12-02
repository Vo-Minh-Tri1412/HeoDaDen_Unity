namespace MochiGrove.Agents.Runtime
{
    public readonly struct PerceivedSignal
    {
        public AgentSignalValue Value { get; }
        public StimulusChannel Channels { get; }

        public PerceivedSignal(AgentSignalValue value, StimulusChannel channels)
        {
            Value = value;
            Channels = channels;
        }
    }
}
