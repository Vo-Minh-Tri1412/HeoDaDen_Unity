using System;
using System.Collections.Generic;
using System.Linq;
using MochiGrove.Agents.Runtime.Letters;

namespace MochiGrove.Agents.Runtime.Companions.Content
{
    /// <summary>Local C10 projection. Freeze before handing the message to Information.</summary>
    public sealed class CompanionContentFact
    {
        public OrbPayload Payload { get; }
        public string SourceFactId { get; }
        public string StoryletId { get; }
        public string TextKey { get; }
        public int Day { get; }
        public IReadOnlyList<LetterAttachment> Attachments { get; }
        public IReadOnlyList<LetterReplyChoice> Choices { get; }

        internal CompanionContentFact(OrbPayload payload, string sourceFactId, LetterStorylet storylet, int day,
            IEnumerable<LetterAttachment> attachments)
        {
            Payload = payload;
            SourceFactId = sourceFactId;
            StoryletId = storylet.Id;
            TextKey = storylet.TextKey;
            Day = day;
            Attachments = Array.AsReadOnly(attachments.ToArray());
            Choices = storylet.Choices;
        }
    }
}
