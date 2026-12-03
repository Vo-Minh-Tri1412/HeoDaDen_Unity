namespace MochiGrove.PlayerMap.Runtime.Wanted
{
    public readonly struct WantedZoneRead<TKnowledge>
    {
        public PostZone Zone { get; }
        public TKnowledge Knowledge { get; }

        internal WantedZoneRead(PostZone zone, TKnowledge knowledge)
        {
            Zone = zone;
            Knowledge = knowledge;
        }
    }
}
