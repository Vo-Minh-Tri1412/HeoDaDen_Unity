using System;
using MochiGrove.Agents.Runtime.Letters;

namespace MochiGrove.Agents.Runtime.Companions.Content
{
    public sealed class LetterMediaSlot
    {
        public LetterAttachment Attachment { get; }
        public string FallbackImageId { get; }
        public bool Required { get; }

        // MediaId is an asset ID for authored media and a capture profile ID for a live slot.
        public LetterMediaSlot(LetterAttachment attachment, bool required = false, string fallbackImageId = null)
        {
            if (!Enum.IsDefined(typeof(LetterMediaKind), attachment.Kind) ||
                !InformationReadings.HasId(attachment.SlotId) || !InformationReadings.HasId(attachment.MediaId) ||
                (fallbackImageId != null && attachment.Kind != LetterMediaKind.LiveSnapshot))
                throw new ArgumentException("Invalid letter media slot.");
            Attachment = attachment;
            Required = required;
            FallbackImageId = fallbackImageId;
        }
    }
}
