namespace MochiGrove.PlayerMap.Runtime.Knowledge
{
    public readonly struct KnowledgeMapMarker
    {
        public readonly string EntryId, NameKey, GroupKey, IconId;
        public readonly MapAffiliation Affiliation;
        public readonly MapIcon Icon;
        public readonly MapLineStyle LineStyle;
        public readonly KnowledgeSource Source;
        public readonly KnownArea Area;
        public readonly KnownRoutineWindow? HoverWindow;
        public readonly KnownRouteSegment Route;
        public readonly KnowledgeAge Age;
        public readonly bool QuestionMark;
        public readonly float Freshness01;
        public readonly float? FanDegrees, RangeMeters;
        public readonly long AgeTicks;
        public readonly long? ArrivalTicksRemaining;

        internal KnowledgeMapMarker(string entryId, string nameKey, string groupKey, string iconId,
            MapAffiliation affiliation, MapIcon icon, MapLineStyle lineStyle, KnowledgeSource source, KnownArea area,
            KnownRoutineWindow? hoverWindow, KnownRouteSegment route, KnowledgeAge age, bool questionMark,
            float freshness01, float? fanDegrees, float? rangeMeters, long ageTicks, long? arrivalTicksRemaining)
        {
            EntryId = entryId;
            NameKey = nameKey;
            GroupKey = groupKey;
            IconId = iconId;
            Affiliation = affiliation;
            Icon = icon;
            LineStyle = lineStyle;
            Source = source;
            Area = area;
            HoverWindow = hoverWindow;
            Route = route;
            Age = age;
            QuestionMark = questionMark;
            Freshness01 = freshness01;
            FanDegrees = fanDegrees;
            RangeMeters = rangeMeters;
            AgeTicks = ageTicks;
            ArrivalTicksRemaining = arrivalTicksRemaining;
        }
    }
}
