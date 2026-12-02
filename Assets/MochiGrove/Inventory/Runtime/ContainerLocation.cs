using System;
using UnityEngine;

namespace MochiGrove.Inventory
{
    /// <summary>
    /// Where a container physically is: carried by a holder (player, horse, ...) or lying in the world.
    /// Access rules are decided by the game from this location, never by the container itself.
    /// </summary>
    [Serializable]
    public struct ContainerLocation
    {
        public string holder;
        public Vector3 position;

        public string Holder => string.IsNullOrEmpty(holder) ? null : holder;
        public bool InWorld => Holder == null;
        public Vector3 Position => position;

        public static ContainerLocation HeldBy(string holderId)
        {
            if (string.IsNullOrWhiteSpace(holderId)) throw new ArgumentException(nameof(holderId));
            return new ContainerLocation { holder = holderId };
        }

        public static ContainerLocation At(Vector3 point)
        {
            if (!float.IsFinite(point.x) || !float.IsFinite(point.y) || !float.IsFinite(point.z))
                throw new ArgumentException(nameof(point));
            return new ContainerLocation { position = point };
        }

        public bool IsHeldBy(string holderId) => Holder != null && Holder == holderId;
    }
}
