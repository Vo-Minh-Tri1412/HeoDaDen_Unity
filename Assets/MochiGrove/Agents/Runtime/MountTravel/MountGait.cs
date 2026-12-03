using System;

namespace MochiGrove.Agents.Runtime.MountTravel
{
    public readonly struct MountGait
    {
        public readonly string Id;
        public readonly float MetresPerSecond, DrainPerSecond, MinimumStamina, MaximumCargo;

        public MountGait(string id, float metresPerSecond, float drainPerSecond, float minimumStamina, float maximumCargo)
        {
            if (string.IsNullOrWhiteSpace(id) || !float.IsFinite(metresPerSecond) || metresPerSecond <= 0 ||
                !float.IsFinite(drainPerSecond) || drainPerSecond < 0 || !(minimumStamina >= 0 && minimumStamina <= 1) ||
                !float.IsFinite(maximumCargo) || maximumCargo < 0)
                throw new ArgumentException("Invalid gait.");
            (Id, MetresPerSecond, DrainPerSecond, MinimumStamina, MaximumCargo) =
                (id, metresPerSecond, drainPerSecond, minimumStamina, maximumCargo);
        }
    }
}
