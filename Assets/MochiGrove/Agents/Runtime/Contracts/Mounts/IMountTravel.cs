using System;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using UnityEngine;

namespace MochiGrove.Agents.Runtime
{
    /// <summary>MountTravel owns seat, gait, stamina, and waypoint state for riders, Companions, and presentation.</summary>
    public interface IMountTravel
    {
        bool TryOrder(in ActionExecutionId execution, in SubjectRef horse, long tick,
            RideOrder order, AgentWorldPoint? waypoint);
        void Steer(in SubjectRef rider, Vector2 move, string requestedGaitId, long tick);
        bool TryRead(in SubjectRef horse, out (SeatPhase phase, AgentId rider, string seatId,
            long seatRevision, string gaitId, float stamina01, bool autoTravel) state);
        event Action<SeatChanged> SeatCommitted;
    }
}
