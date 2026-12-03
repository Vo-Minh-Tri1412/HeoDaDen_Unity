using System;
using UnityEngine;

namespace MochiGrove.Agents.Runtime
{
    public static class StealthTraceRules
    {
        public static float FootfallIntensity(bool supportedContact, float gaitGain, float speedGain,
            float surfaceGain, float loadGain)
        {
            ValidateGain(gaitGain);
            ValidateGain(speedGain);
            ValidateGain(surfaceGain);
            ValidateGain(loadGain);
            return supportedContact
                ? (float)Math.Min(float.MaxValue, (double)gaitGain * speedGain * surfaceGain * loadGain) : 0;
        }

        public static float ImpactIntensity(float relativeEnergy, float materialGain, float minimumEnergy)
        {
            ValidateGain(relativeEnergy);
            ValidateGain(materialGain);
            ValidateGain(minimumEnergy);
            return relativeEnergy >= minimumEnergy
                ? (float)Math.Min(float.MaxValue, (double)relativeEnergy * materialGain) : 0;
        }

        public static float CluePriority(in AgentEvidence evidence, float rolePriority, long tick)
        {
            ValidateGain(rolePriority);
            if (tick < evidence.ObservedTick || tick >= evidence.ExpiresTick) return 0;
            double freshness = (double)(evidence.ExpiresTick - tick) / (evidence.ExpiresTick - evidence.ObservedTick);
            return (float)(evidence.Confidence01 * freshness * rolePriority);
        }

        public static bool Outranks(in AgentEvidence challenger, float challengerPriority,
            in AgentEvidence current, float currentPriority, float switchMargin, long tick)
        {
            ValidateGain(switchMargin);
            float candidate = CluePriority(challenger, challengerPriority, tick);
            float held = CluePriority(current, currentPriority, tick);
            if (candidate <= 0) return false;
            if (held <= 0) return true;
            return candidate > held + switchMargin || switchMargin == 0 && candidate == held &&
                StringComparer.Ordinal.Compare(challenger.ObservationId, current.ObservationId) < 0;
        }

        internal static AgentWorldPoint Quantize(in AgentWorldPoint point, float cell, ref float radius)
        {
            Vector3 source = point.Position;
            var center = new Vector3(Mathf.Round(source.x / cell) * cell, Mathf.Round(source.y / cell) * cell,
                Mathf.Round(source.z / cell) * cell);
            radius += Mathf.Sqrt(3) * cell * 0.5f;
            return new AgentWorldPoint(point.RegionId, center);
        }

        private static void ValidateGain(float gain)
        {
            if (!float.IsFinite(gain) || gain < 0) throw new ArgumentOutOfRangeException(nameof(gain));
        }
    }
}
