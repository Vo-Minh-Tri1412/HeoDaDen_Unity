using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Agents.Runtime.MountTravel
{
    public struct MountState
    {
        public SubjectRef Horse;
        public string DefinitionId, CargoContainerId;
        public long Tick, SeatRevision, CalmSince, AlarmExpires, BlockedSince, LastAlarmTick;
        public float Stamina, Alarm, FleeRemaining;
        public bool Frightened;
        public SubjectRef? Rider;
        public AgentWorldPoint? AlarmOrigin, Waypoint, PendingOrigin;
        public string Gait;
        public ActionExecutionId? PendingRelease;
    }
}
