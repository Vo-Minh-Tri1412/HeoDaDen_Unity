using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using UnityEngine;

namespace MochiGrove.Agents.Runtime.MountTravel
{
    internal sealed class MountEntry
    {
        internal MountState State;
        internal MountDefinition Definition;
        internal SeatPhase Phase;
        internal ActionExecutionId? Transition;
        internal long ReservationUntil;
        internal int Side;

        internal bool RevalidateWaypoint;
        internal long InputTick = -1;
        internal Vector2 Input;
        internal string RequestedGait;
    }
}
