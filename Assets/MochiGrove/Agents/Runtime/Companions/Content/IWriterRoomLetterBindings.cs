using MochiGrove.Agents.Runtime.Letters;

namespace MochiGrove.Agents.Runtime.Companions.Content
{
    /// <summary>Authoring resolves prose, wiki links and catalog aliases into explicit approved game references.</summary>
    public interface IWriterRoomLetterBindings
    {
        string TextKey(string storyletId, string text);
        LetterCondition Condition(string expression);
        LetterMediaSlot Media(string reference, LetterMediaKind kind, int index);
        StoryletMapClaim Claim(string id, string playerText, string provenance);
        LetterReplyChoice Reply(string id, string text, string condition, string consequence);
    }
}
