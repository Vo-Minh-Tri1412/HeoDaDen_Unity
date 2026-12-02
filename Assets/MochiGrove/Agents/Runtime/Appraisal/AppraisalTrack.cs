namespace MochiGrove.Agents.Runtime
{
    internal readonly struct AppraisalTrack
    {
        internal AgentAttention Attention { get; }
        internal AppraisalDecision Decision { get; }
        internal long EndedTick { get; }
        internal long LatestTick { get; }

        internal AppraisalTrack(in AgentAttention attention, in AppraisalDecision decision, long endedTick, long latestTick)
        {
            Attention = attention;
            Decision = decision;
            EndedTick = endedTick;
            LatestTick = latestTick;
        }

        internal bool IsCurrent(long tick) => Attention.SampleTick <= tick && tick < Attention.ExpiresTick &&
            (EndedTick < 0 || tick < EndedTick);
    }
}
