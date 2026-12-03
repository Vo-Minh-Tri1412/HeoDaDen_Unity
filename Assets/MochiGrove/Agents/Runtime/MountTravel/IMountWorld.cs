using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Agents.Runtime.MountTravel
{
    public interface IMountWorld
    {
        // Cargo includes the mounted rider and all carried containers once, via InventoryLedger and CarryLoad.
        bool TryReadHorse(in SubjectRef horse, SubjectRef? rider, out MountFrame frame);
        bool TryReadRider(in SubjectRef rider, out AgentWorldPoint pose, out bool alive);

        // Step targets use authored physical anchors. A negative side selects the left side, a positive side the right.
        // Report phaseEnd only at the authored entry, seat or final supported dismount anchor.
        bool TryPairTarget(in SubjectRef horse, in SubjectRef rider, string seatId, SeatPhase phase, int side,
            long tick, out AgentWorldPoint destination, out bool phaseEnd);

        // Sweeps both bodies and confirms any seat fit/support again before committing the rider pose.
        // null preserves authority, true hands off to horse, false hands back to walking.
        bool TryMoveRider(in SubjectRef horse, in SubjectRef rider, string seatId, in AgentWorldPoint from,
            in AgentWorldPoint to, SeatPhase phase, bool? seatAuthority, long tick);

        bool TryReleaseIncapacitated(in SubjectRef horse, in SubjectRef rider, string seatId,
            in AgentWorldPoint origin, long tick);
        StepSupport ResolveSegment(in SubjectRef horse, in AgentWorldPoint from, in AgentWorldPoint goal,
            float maxMetres, long tick, out AgentWorldPoint directionTarget);
        bool TryCommitStep(in SubjectRef horse, in AgentWorldPoint from, in AgentWorldPoint to,
            string gait, long footingRevision, long tick);
        void OnSupportLost(in SubjectRef horse, long tick);
        void RequestStream(in AgentWorldPoint location);
        bool TryReadRoutineTarget(in SubjectRef horse, long tick, out AgentWorldPoint target);
    }
}
