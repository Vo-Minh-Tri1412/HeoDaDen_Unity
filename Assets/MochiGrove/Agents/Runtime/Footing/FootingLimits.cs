using System;

namespace MochiGrove.Agents.Runtime.Footing
{
    public readonly struct FootingLimits
    {
        public readonly float MaxWaterDepth, MaxSlopeDegrees, RequiredClearance, DynamicLoadMultiplier;

        public FootingLimits(float maxWaterDepth, float maxSlopeDegrees, float requiredClearance, float dynamicLoadMultiplier)
        {
            if (!float.IsFinite(maxWaterDepth) || maxWaterDepth < 0 || !(maxSlopeDegrees >= 0 && maxSlopeDegrees <= 90) ||
                !float.IsFinite(requiredClearance) || requiredClearance <= 0 ||
                !float.IsFinite(dynamicLoadMultiplier) || dynamicLoadMultiplier < 1)
                throw new ArgumentException("Invalid footing limits.");
            (MaxWaterDepth, MaxSlopeDegrees, RequiredClearance, DynamicLoadMultiplier) =
                (maxWaterDepth, maxSlopeDegrees, requiredClearance, dynamicLoadMultiplier);
        }

        internal bool IsValid => RequiredClearance > 0;
    }
}
