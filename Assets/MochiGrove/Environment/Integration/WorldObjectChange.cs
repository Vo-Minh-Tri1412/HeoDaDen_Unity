using System;
using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    [Serializable]
    public sealed class WorldObjectChange
    {
        public string id;
        public bool spent, toppled;
        public double burnSecondsRemaining;
        public Quaternion fallRotation;

        public bool IsValid()
        {
            if (!Guid.TryParseExact(id, "N", out var key) || key == Guid.Empty ||
                !double.IsFinite(burnSecondsRemaining) || burnSecondsRemaining < 0 ||
                spent && burnSecondsRemaining != 0 || !spent && !toppled && burnSecondsRemaining == 0)
                return false;
            if (!toppled) return true;
            float length = Quaternion.Dot(fallRotation, fallRotation);
            return float.IsFinite(length) && Mathf.Abs(length - 1) < .01f;
        }
    }
}
