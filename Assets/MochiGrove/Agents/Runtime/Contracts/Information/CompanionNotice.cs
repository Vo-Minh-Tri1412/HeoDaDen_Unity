namespace MochiGrove.Agents.Runtime
{
    /// <summary>Companion supplies a self-report or surveyed area for Information transit and recipient knowledge.</summary>
    public readonly struct CompanionNotice
    {
        public readonly string NoticeId, KindId, RequestId, ReasonId;
        public readonly AgentId Author;
        public readonly AgentWorldPoint SubjectArea;
        public readonly float RadiusMeters;
        public readonly long ObservedTick;
        public CompanionNotice(string noticeId, string kindId, string requestId, string reasonId,
            AgentId author, AgentWorldPoint subjectArea, float radiusMeters, long observedTick)
        {
            NoticeId = noticeId; KindId = kindId; RequestId = requestId; ReasonId = reasonId;
            Author = author; SubjectArea = subjectArea; RadiusMeters = radiusMeters; ObservedTick = observedTick;
        }
    }
}
