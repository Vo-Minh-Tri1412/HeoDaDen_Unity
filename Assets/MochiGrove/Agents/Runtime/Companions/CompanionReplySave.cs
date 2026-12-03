using System;
using MochiGrove.Agents.Runtime.Contracts.Companions;

namespace MochiGrove.Agents.Runtime.Companions
{
    [Serializable]
    public sealed class CompanionReplySave
    {
        public CompanionRequestSave request, alternative;
        public Answer answer;
        public bool hasAlternative;
        public string reason;
        public long tick;

        public CompanionReplySave(in ReplyFact value)
        {
            request = new CompanionRequestSave(value.Request);
            hasAlternative = value.Alternative.HasValue;
            if (value.Alternative is CompanionRequest candidate)
                alternative = new CompanionRequestSave(candidate);
            answer = value.Answer;
            reason = value.ReasonId;
            tick = value.Tick;
        }

        public ReplyFact Read()
        {
            if (request == null || (hasAlternative && alternative == null))
                throw new ArgumentException("Missing companion reply payload.");
            return new ReplyFact(request.Read(), answer, string.IsNullOrEmpty(reason) ? null : reason,
                hasAlternative ? alternative.Read() : null, tick);
        }
    }
}
