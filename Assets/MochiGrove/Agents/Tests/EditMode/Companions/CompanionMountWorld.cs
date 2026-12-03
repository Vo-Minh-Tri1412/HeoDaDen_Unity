using System;
using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using UnityEngine;

namespace MochiGrove.Agents.Tests.EditMode.Companions
{
    internal sealed class CompanionMountWorld : IMountTravel
    {
        internal readonly Dictionary<SubjectRef, (SeatPhase Phase, AgentId Rider)> Seats = new();

        public bool TryOrder(in ActionExecutionId execution, in SubjectRef horse, long tick, RideOrder order,
            AgentWorldPoint? waypoint) => throw new NotSupportedException();

        public void Steer(in SubjectRef rider, Vector2 move, string requestedGaitId, long tick) =>
            throw new NotSupportedException();

        public event Action<SeatChanged> SeatCommitted
        {
            add { }
            remove { }
        }

        public bool TryRead(in SubjectRef horse, out (SeatPhase phase, AgentId rider, string seatId,
            long seatRevision, string gaitId, float stamina01, bool autoTravel) state)
        {
            if (!Seats.TryGetValue(horse, out var seat))
            {
                state = default;
                return false;
            }
            state = (seat.Phase, seat.Rider, "seat", 1, "walk", 1, false);
            return true;
        }
    }
}
