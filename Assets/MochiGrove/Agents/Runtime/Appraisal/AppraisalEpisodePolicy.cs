using System;

namespace MochiGrove.Agents.Runtime
{
    public sealed class AppraisalEpisodePolicy
    {
        private readonly Func<AppraisalProfile, AppraisalRule, int> repeatTicks;
        private readonly Func<AgentPerceptionSample, string, string> occurrence;
        public int RetentionTicks { get; }

        public AppraisalEpisodePolicy(int retentionTicks,
            Func<AppraisalProfile, AppraisalRule, int> witnessedWarningTicks = null,
            Func<AgentPerceptionSample, string, string> witnessedOccurrenceId = null)
        {
            if (retentionTicks <= 0) throw new ArgumentOutOfRangeException(nameof(retentionTicks));
            RetentionTicks = retentionTicks;
            repeatTicks = witnessedWarningTicks;
            occurrence = witnessedOccurrenceId;
        }

        internal int RepeatTicks(AppraisalProfile profile, in AppraisalRule rule) =>
            Math.Max(0, repeatTicks?.Invoke(profile, rule) ?? 0);

        internal string Occurrence(in AgentPerceptionSample sample, string signalId) =>
            occurrence?.Invoke(sample, signalId);
    }
}
