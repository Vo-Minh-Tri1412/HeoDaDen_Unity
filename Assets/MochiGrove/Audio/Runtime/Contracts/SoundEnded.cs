namespace MochiGrove.Audio.Runtime.Contracts
{
    public readonly struct SoundEnded
    {
        public readonly string TraceId;
        public readonly long Tick;

        public SoundEnded(string traceId, long tick) => (TraceId, Tick) = (traceId, tick);
    }
}
