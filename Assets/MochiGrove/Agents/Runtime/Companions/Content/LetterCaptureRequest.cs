using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Agents.Runtime.Companions.Content
{
    public readonly struct LetterCaptureRequest
    {
        public readonly string AttemptId, CaptureId, SourceFactId, ProfileId;
        public readonly SubjectRef Photographer;
        public readonly AgentWorldPoint Point;
        public readonly long EventTick;

        public LetterCaptureRequest(string attemptId, string captureId, string sourceFactId, string profileId,
            SubjectRef photographer, AgentWorldPoint point, long eventTick) =>
            (AttemptId, CaptureId, SourceFactId, ProfileId, Photographer, Point, EventTick) =
            (attemptId, captureId, sourceFactId, profileId, photographer, point, eventTick);
    }
}
