namespace MochiGrove.PlayerMap.Runtime
{
    /// <summary>Position disclosed by a current qualified sight sample, never saved to the journal by projection.</summary>
    public readonly struct KnowledgeSightSample
    {
        public readonly long Tick;
        public readonly KnownArea Area;

        public KnowledgeSightSample(long tick, KnownArea area) => (Tick, Area) = (tick, area);
    }
}
