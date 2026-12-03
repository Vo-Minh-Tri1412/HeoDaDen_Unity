namespace MochiGrove.Agents.Runtime
{
    public readonly struct AppraisalRuleEpisode
    {
        public readonly bool Matched;
        public readonly int Steps;
        public readonly long ExpiresTick, NextRepeatTick;
        public readonly string OccurrenceId;

        public AppraisalRuleEpisode(bool matched, int steps, long expiresTick, long nextRepeatTick, string occurrenceId) =>
            (Matched, Steps, ExpiresTick, NextRepeatTick, OccurrenceId) =
            (matched, steps, expiresTick, nextRepeatTick, occurrenceId);
    }
}
