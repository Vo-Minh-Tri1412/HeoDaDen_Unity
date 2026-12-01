using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Actions
{
    // A press is retained only briefly on the simulation clock. The latest press wins.
    internal sealed class ActionInputBuffer
    {
        private ActionKind pending;
        private long expiresAt;
        internal Vector3 Direction { get; private set; }

        internal void Press(ActionKind action, Vector3 direction, long tick, int lifetimeTicks)
        {
            pending = action;
            Direction = direction;
            expiresAt = tick + lifetimeTicks;
        }

        internal ActionKind Read(long tick)
        {
            if (tick > expiresAt) Clear();
            return pending;
        }

        internal void Clear() => pending = ActionKind.None;
    }
}
