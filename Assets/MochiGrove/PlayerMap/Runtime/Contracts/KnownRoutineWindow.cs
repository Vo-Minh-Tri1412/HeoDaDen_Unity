namespace MochiGrove.PlayerMap.Runtime
{
    public readonly struct KnownRoutineWindow
    {
        public readonly string DisclosureId, EditionId, SupersedesEditionId, RoutineId, BlockId, RouteDisclosureId;
        public readonly int StartMinute, EndMinute;

        public KnownRoutineWindow(string disclosureId, string editionId, string supersedesEditionId,
            string routineId, string blockId, string routeDisclosureId, int startMinute, int endMinute) =>
            (DisclosureId, EditionId, SupersedesEditionId, RoutineId, BlockId, RouteDisclosureId,
                StartMinute, EndMinute) = (disclosureId, editionId, supersedesEditionId, routineId,
                blockId, routeDisclosureId, startMinute, endMinute);

        public bool ContainsMinute(double minute) => StartMinute != EndMinute && minute >= 0 && minute < 1440 &&
            (StartMinute < EndMinute ? minute >= StartMinute && minute < EndMinute :
                minute >= StartMinute || minute < EndMinute);

        public bool TryGetStartDay(long day, double minute, out long startDay)
        {
            startDay = day;
            if (!ContainsMinute(minute)) return false;
            if (StartMinute > EndMinute && minute < EndMinute)
            {
                if (day == long.MinValue) return false;
                startDay = day - 1;
            }
            return true;
        }

        internal bool IsValid => StartMinute >= 0 && StartMinute < 1440 && EndMinute >= 0 &&
            EndMinute < 1440 && StartMinute != EndMinute && EditionId != SupersedesEditionId &&
            !string.IsNullOrWhiteSpace(DisclosureId) && !string.IsNullOrWhiteSpace(EditionId) &&
            !string.IsNullOrWhiteSpace(RoutineId) && !string.IsNullOrWhiteSpace(BlockId);
    }
}
