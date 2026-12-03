namespace MochiGrove.Agents.Runtime.Companions.Content
{
    /// <summary>Integration locks an authorized frame during Request. Ready is published only for a stored blob
    /// tied to that exact request, tick, incarnation and view profile.</summary>
    public interface ILetterSnapshotCapture
    {
        bool Request(in LetterCaptureRequest request);
        bool IsReady(string captureId);
    }
}
