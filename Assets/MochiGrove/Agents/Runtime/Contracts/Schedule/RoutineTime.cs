namespace MochiGrove.Agents.Runtime
{
    public readonly struct RoutineTime
    {
        public long Tick { get; }
        public long WorldDay { get; }
        public float WorldHour { get; }

        public RoutineTime(long tick, long worldDay, float worldHour)
        {
            Tick = tick;
            WorldDay = worldDay;
            WorldHour = worldHour;
        }
    }
}
