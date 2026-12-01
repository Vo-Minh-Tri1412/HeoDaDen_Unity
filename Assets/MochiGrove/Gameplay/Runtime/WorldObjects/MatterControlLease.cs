using System;
using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.WorldObjects
{
    public sealed class MatterControlLease : IDisposable
    {
        private MovableWorldObject owner;
        public int ActorId { get; }
        public bool IsActive => owner && owner.Owns(this);
        public Vector3 Center => IsActive ? owner.Center : default;

        internal MatterControlLease(MovableWorldObject owner, int actorId)
        {
            this.owner = owner;
            ActorId = actorId;
        }

        public bool TryMoveTowards(Vector3 point, float metersPerSecond, float acceleration) =>
            IsActive && float.IsFinite(metersPerSecond) &&
            metersPerSecond > 0 && float.IsFinite(acceleration) && acceleration > 0 &&
            owner.Drive(this, point, metersPerSecond, acceleration);

        public void Dispose()
        {
            var previous = owner;
            owner = null;
            if (previous) previous.Release(this);
        }
    }
}
