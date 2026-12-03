using System.Collections.Generic;

namespace MochiGrove.Agents.Runtime.Letters
{
    public sealed class LetterReply
    {
        public string LetterId { get; }
        public LetterReplyChoice Choice { get; }
        public OrbPayload Payload { get; }
        internal IReadOnlyList<string> EntryIds { get; }

        internal LetterReply(string letterId, LetterReplyChoice choice, OrbPayload payload, string[] entryIds) =>
            (LetterId, Choice, Payload, EntryIds) = (letterId, choice, payload, System.Array.AsReadOnly(entryIds));
    }
}
