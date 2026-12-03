using System;

namespace MochiGrove.Agents.Runtime
{
    internal sealed class AppraisalEpisode
    {
        internal AppraisalProfile Profile { get; }
        internal AppraisalRuleEpisode[] Rules { get; }
        internal long LastTick { get; private set; } = -1;
        internal long BasisExpires { get; private set; }

        internal AppraisalEpisode(AppraisalProfile profile, int ruleCount)
        {
            Profile = profile;
            Rules = new AppraisalRuleEpisode[ruleCount];
        }

        internal void Observe(long tick, long expiresTick)
        {
            if (tick > BasisExpires) EndBasis(tick);
            LastTick = tick;
            BasisExpires = expiresTick;
        }

        internal void EvaluateRule(int index, long tick, bool matched, int steps, int repeatTicks,
            string occurrenceId, int retentionTicks)
        {
            var previous = Rules[index];
            int held = tick < previous.ExpiresTick ? previous.Steps : 0;
            if (!matched)
            {
                Rules[index] = new AppraisalRuleEpisode(false, held, previous.ExpiresTick, 0, previous.OccurrenceId);
                return;
            }

            bool newOccurrence = occurrenceId != null && !StringComparer.Ordinal.Equals(occurrenceId, previous.OccurrenceId);
            bool starts = occurrenceId == null ? !previous.Matched : newOccurrence;
            long repeats = 0;
            if (!starts && repeatTicks > 0 && previous.NextRepeatTick > 0 && tick >= previous.NextRepeatTick)
                repeats = 1 + (tick - previous.NextRepeatTick) / repeatTicks;
            double sum = held + (double)(starts ? 1 : repeats) * steps;
            int next = (int)Math.Clamp(sum, -(int)AgentAttitude.Hostile, (int)AgentAttitude.Hostile);
            long repeatAt = previous.NextRepeatTick;
            if (repeatTicks > 0 && (starts || repeatAt == 0))
                repeatAt = AddTicks(tick, repeatTicks);
            else if (repeats > 0)
                repeatAt = AddTicks(previous.NextRepeatTick, repeats * repeatTicks);

            Rules[index] = new AppraisalRuleEpisode(true, next, AddTicks(BasisExpires, retentionTicks),
                repeatAt, occurrenceId ?? previous.OccurrenceId);
        }

        internal AgentAttitude AttitudeAt(long tick)
        {
            int attitude = 0;
            foreach (var rule in Rules)
                if (tick < rule.ExpiresTick)
                    attitude = Math.Clamp(attitude + rule.Steps, (int)AgentAttitude.Normal, (int)AgentAttitude.Hostile);
            return (AgentAttitude)attitude;
        }

        internal bool CanDiscard(long tick)
        {
            if (tick <= BasisExpires) return false;
            foreach (var rule in Rules)
                if (tick < rule.ExpiresTick) return false;
            return true;
        }

        internal void EndBasis(long tick)
        {
            BasisExpires = Math.Min(tick, BasisExpires);
            for (int i = 0; i < Rules.Length; i++)
            {
                var rule = Rules[i];
                Rules[i] = new AppraisalRuleEpisode(false, rule.Steps, rule.ExpiresTick, 0, rule.OccurrenceId);
            }
        }

        internal void Restore(long tick, long expiry, AppraisalRuleEpisode[] rules)
        {
            LastTick = tick;
            BasisExpires = expiry;
            Array.Copy(rules, Rules, rules.Length);
        }

        private static long AddTicks(long from, long delta) => from + Math.Min(delta, long.MaxValue - from);
    }
}
