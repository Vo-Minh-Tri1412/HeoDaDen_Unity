namespace MochiGrove.TitanMission.Runtime.Attempts
{
    public readonly struct AttemptRestartRequest
    {
        public readonly string EndedAttemptId, NewAttemptId;
        public readonly long Generation;

        public AttemptRestartRequest(string endedAttemptId, long generation, string newAttemptId) =>
            (EndedAttemptId, Generation, NewAttemptId) = (endedAttemptId, generation, newAttemptId);
    }
}
