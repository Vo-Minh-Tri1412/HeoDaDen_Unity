using System;
using System.Collections.Generic;
using System.Linq;

namespace MochiGrove.Agents.Runtime.Letters
{
    public sealed class LetterReplyChoice
    {
        public string Id { get; }
        public string TextKey { get; }
        public string ConditionId { get; }
        public string PolicyId { get; }
        public IReadOnlyList<string> ShareKinds { get; }

        public LetterReplyChoice(string id, string textKey, string conditionId = null, string policyId = null,
            IEnumerable<string> shareKinds = null)
        {
            if (!InformationReadings.HasId(id) || !InformationReadings.HasId(textKey))
                throw new ArgumentException("Invalid reply choice identity.");
            Id = id;
            TextKey = textKey;
            ConditionId = conditionId;
            PolicyId = policyId;
            ShareKinds = Array.AsReadOnly(shareKinds?.ToArray() ?? Array.Empty<string>());
        }
    }
}
