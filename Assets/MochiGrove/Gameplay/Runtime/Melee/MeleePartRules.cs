using System;

namespace MochiGrove.Gameplay.Runtime.Melee
{
    public readonly struct MeleePartRules
    {
        public readonly float InjuryCapacity, GripThreshold;
        public readonly bool Stunnable, Subduable;
        public readonly string ReleaseSocketId;

        public MeleePartRules(float injuryCapacity, bool stunnable, bool subduable,
            float gripThreshold = 0, string releaseSocketId = null)
        {
            if (!(injuryCapacity > 0 && float.IsFinite(injuryCapacity)) || !MeleeRules.Unit(gripThreshold))
                throw new ArgumentException("Invalid exact part definition.");
            (InjuryCapacity, Stunnable, Subduable, GripThreshold, ReleaseSocketId) =
                (injuryCapacity, stunnable, subduable, gripThreshold, releaseSocketId);
        }
    }
}
