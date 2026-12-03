namespace MochiGrove.PlayerMap.Runtime
{
    /// <summary>Additional details disclosed by the source. Names and groups use GameStrings keys.</summary>
    public readonly struct KnowledgeDetails
    {
        public readonly string NameKey, GroupKey, RevealsSpeciesId;
        public readonly bool Uncertain;
        public readonly float? FanDegrees, RangeMeters;
        public readonly long? EstimatedArrivalTick;
        public readonly KnownRouteSegment Route;

        public KnowledgeDetails(string nameKey = null, string groupKey = null, string revealsSpeciesId = null,
            bool uncertain = false, float? fanDegrees = null, float? rangeMeters = null,
            long? estimatedArrivalTick = null, KnownRouteSegment route = null) =>
            (NameKey, GroupKey, RevealsSpeciesId, Uncertain, FanDegrees, RangeMeters, EstimatedArrivalTick, Route) =
            (nameKey, groupKey, revealsSpeciesId, uncertain, fanDegrees, rangeMeters, estimatedArrivalTick, route);
    }
}
