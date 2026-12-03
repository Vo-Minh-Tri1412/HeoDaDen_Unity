namespace MochiGrove.Agents.Runtime.Companions.Content
{
    /// <summary>WorldCalendar supplies the boundary and Companion supplies readings sealed as of EndTick - 1.</summary>
    public readonly struct LetterDay
    {
        public readonly int Day;
        public readonly long StartTick, EndTick, ComposeBeforeTick;
        public readonly string PlaceTypeId, MissionStateId, LastReplyChoiceId;
        public readonly int? Affinity, HealthPercent;

        public LetterDay(int day, long startTick, long endTick, long composeBeforeTick, string placeTypeId = null,
            string missionStateId = null, string lastReplyChoiceId = null, int? affinity = null, int? healthPercent = null) =>
            (Day, StartTick, EndTick, ComposeBeforeTick, PlaceTypeId, MissionStateId, LastReplyChoiceId, Affinity, HealthPercent) =
            (day, startTick, endTick, composeBeforeTick, placeTypeId, missionStateId, lastReplyChoiceId, affinity, healthPercent);
    }
}
