using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Agents.Runtime.Letters
{
    public interface ILetterKnowledge
    {
        /// <summary>Validate and record exactly one batch per receipt. Keep stale evidence as history and authored
        /// claims separate from observations. A rejected or deferred batch leaves knowledge untouched.</summary>
        LetterWriteResult Apply(in OrbReceipt receipt, OrbPayload payload);

        /// <summary>Freeze only entries the sender knows and can disclose under the selected choice.</summary>
        bool TryFreeze(in SubjectRef sender, in SubjectRef recipient, IReadOnlyList<string> allowedKinds,
            IReadOnlyList<string> entryIds, long tick, out IReadOnlyList<LetterMapClaim> claims);
    }
}
