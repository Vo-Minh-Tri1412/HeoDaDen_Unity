using System;
using MochiGrove.Agents.Runtime;
using UnityEngine;

namespace MochiGrove.Audio.Runtime
{
    internal static class AcousticValue
    {
        public static bool Id(string value) => !string.IsNullOrWhiteSpace(value) && value == value.Trim();
        public static bool OptionalId(string value) => value == null || Id(value);
        public static bool NonNegative(float value) => float.IsFinite(value) && value >= 0;
        public static bool InRange(float value, float max) => NonNegative(value) && value <= max;
        public static bool Point(in AgentWorldPoint value) => Id(value.RegionId) && Finite(value.Position);
        public static bool Finite(Vector3 value) =>
            float.IsFinite(value.x) && float.IsFinite(value.y) && float.IsFinite(value.z);
        public static float Unit(double value) => (float)Math.Clamp(value, 0, 1);
        public static bool Match(string rule, string value) => rule == null || rule == value;
        public static bool Overlap(string first, string second) => first == null || second == null || first == second;
    }
}
