using System;
using UnityEngine;

namespace MochiGrove.Agents.Runtime
{
    [Serializable]
    public struct AgentSenses
    {
        [Min(0)] public float sightRange;
        [Range(0, 360)] public float fieldOfView;
        [Min(0)] public float identificationSeconds;
        [Min(0)] public float hearingThreshold;
        [Min(0)] public float scentThreshold;

        internal bool IsValid => Nonnegative(sightRange) && Nonnegative(fieldOfView) && fieldOfView <= 360 &&
            Nonnegative(identificationSeconds) && Nonnegative(hearingThreshold) && Nonnegative(scentThreshold);

        private static bool Nonnegative(float value) => float.IsFinite(value) && value >= 0;
    }
}
