namespace MochiGrove.Agents.Runtime.Letters
{
    public readonly struct LetterAttachment
    {
        public readonly string SlotId, MediaId, CaptionKey;
        public readonly LetterMediaKind Kind;

        public LetterAttachment(string slotId, LetterMediaKind kind, string mediaId, string captionKey = null) =>
            (SlotId, Kind, MediaId, CaptionKey) = (slotId, kind, mediaId, captionKey);
    }
}
