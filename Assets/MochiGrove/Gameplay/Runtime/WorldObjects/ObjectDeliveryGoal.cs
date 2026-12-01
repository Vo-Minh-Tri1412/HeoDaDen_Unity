using System;
using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.WorldObjects
{
    // A goal asks where the designated object ended up, regardless of the action that moved it.
    public sealed class ObjectDeliveryGoal
    {
        private readonly MovableWorldObject cargo;
        private readonly Bounds zone;
        private float rested;
        public bool Completed { get; private set; }

        public ObjectDeliveryGoal(MovableWorldObject cargo, Bounds zone, bool completed)
        {
            this.cargo = cargo ? cargo : throw new ArgumentNullException(nameof(cargo));
            this.zone = zone;
            Completed = completed;
        }

        public bool Step(float dt)
        {
            if (Completed) return false;
            if (!cargo.Available || cargo.IsControlled || !zone.Contains(cargo.Center) || cargo.Speed > .45f)
            {
                rested = 0;
                return false;
            }
            rested += dt;
            if (rested < .35f) return false;
            Completed = true;
            return true;
        }
    }
}
