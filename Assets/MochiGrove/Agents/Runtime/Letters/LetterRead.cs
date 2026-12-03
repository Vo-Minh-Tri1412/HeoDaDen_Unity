using System.Collections.Generic;
using MochiGrove.Agents.Runtime.Companions.Content;

namespace MochiGrove.Agents.Runtime.Letters
{
    public readonly struct LetterRead
    {
        internal readonly CompanionContentFact Content;
        public readonly OrbReceipt Receipt;
        public readonly bool IsRead;

        public string TextKey => Content.TextKey;
        public string StoryletId => Content.StoryletId;
        public int Day => Content.Day;
        public long AuthoredTick => Content.Payload.CreatedTick;
        public IReadOnlyList<LetterAttachment> Attachments => Content.Attachments;
        public IReadOnlyList<LetterMapClaim> Claims => Content.Payload.Claims;

        internal LetterRead(CompanionContentFact content, OrbReceipt receipt, bool isRead) =>
            (Content, Receipt, IsRead) = (content, receipt, isRead);
    }
}
