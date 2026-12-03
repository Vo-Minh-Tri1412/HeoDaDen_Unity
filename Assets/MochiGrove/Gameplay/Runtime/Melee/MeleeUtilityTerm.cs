using System;

namespace MochiGrove.Gameplay.Runtime.Melee
{
    public readonly struct MeleeUtilityTerm
    {
        public readonly string SignalId;
        public readonly float Weight;
        public readonly MeleeCurve Curve;
        public readonly bool Required;

        public MeleeUtilityTerm(string signalId, float weight, MeleeCurve curve, bool required)
        {
            if (string.IsNullOrWhiteSpace(signalId) || !float.IsFinite(weight) || curve == null)
                throw new ArgumentException("Invalid Melee utility term.");
            (SignalId, Weight, Curve, Required) = (signalId, weight, curve, required);
        }
    }
}
