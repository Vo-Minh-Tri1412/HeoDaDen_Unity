using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Agents.Runtime
{
    /// <summary>MountTravel commits occupancy changes for motor, casting, and animation adapters.</summary>
    public readonly struct SeatChanged
    {
        public readonly ActionExecutionId Execution;
        public readonly SubjectRef Horse;
        public readonly string SeatId;
        public readonly AgentId Rider;
        public readonly bool Occupied;
        public readonly long Tick, Revision;
        public SeatChanged(ActionExecutionId execution, SubjectRef horse, string seatId, AgentId rider,
            bool occupied, long tick, long revision) =>
            (Execution, Horse, SeatId, Rider, Occupied, Tick, Revision) =
            (execution, horse, seatId, rider, occupied, tick, revision);
    }
}
