using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Agents.Runtime.Companions.Content
{
    /// <summary>Projection supplied by a committed world, observation or receipt owner.</summary>
    public readonly struct JournalFact
    {
        public readonly string AttemptId, SourceFactId, EventKindId, PlaceTypeId;
        public readonly SubjectRef Author;
        public readonly SubjectRef? RecognizedSubject;
        public readonly AgentWorldPoint? Point;
        public readonly long OccurredTick, KnownTick;
        public readonly AgentEvidence? Observation;

        public JournalFact(string attemptId, string sourceFactId, SubjectRef author, string eventKindId, string placeTypeId,
            long occurredTick, long knownTick, AgentWorldPoint? point = null, SubjectRef? recognizedSubject = null,
            AgentEvidence? observation = null) =>
            (AttemptId, SourceFactId, Author, EventKindId, PlaceTypeId, OccurredTick, KnownTick, Point, RecognizedSubject, Observation) =
            (attemptId, sourceFactId, author, eventKindId, placeTypeId, occurredTick, knownTick, point, recognizedSubject, observation);
    }
}
