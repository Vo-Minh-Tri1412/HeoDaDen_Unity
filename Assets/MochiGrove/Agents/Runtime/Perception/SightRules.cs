using System;
using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.Agents.Runtime
{
    public static class SightRules
    {
        public static SightMeasurement Measure(PerceptionProfile profile, IReadOnlyList<SightPoint> points,
            SightStatus readiness, float motionGain, bool suppressed)
        {
            if (suppressed) return new SightMeasurement(SightStatus.NotVisible);
            if (points.Count == 0)
                return new SightMeasurement(readiness == SightStatus.NotVisible ? readiness : SightStatus.Unknown);
            if (!float.IsFinite(motionGain) || motionGain < 0 || motionGain > 2)
                return new SightMeasurement(SightStatus.Unknown);

            double total = 0, visible = 0, primary = 0;
            bool unresolved = false;
            for (int i = 0; i < points.Count; i++)
            {
                var point = points[i];
                if (!float.IsFinite(point.Weight) || point.Weight <= 0)
                    return new SightMeasurement(SightStatus.Unknown);
                total += point.Weight;
                if (!float.IsFinite(point.RangeM) || point.RangeM < 0 ||
                    !float.IsFinite(point.YawDeg) || !float.IsFinite(point.PitchDeg))
                {
                    unresolved = true;
                    continue;
                }
                bool inPrimary = profile.Primary.Contains(point);
                if (!inPrimary && !profile.Peripheral.Contains(point)) continue;
                if (!point.Ready || !AppraisalReadings.Is01(point.Transmission01) ||
                    !AppraisalReadings.Is01(point.Light01))
                {
                    unresolved = true;
                    continue;
                }

                var band = inPrimary ? profile.Primary : profile.Peripheral;
                double weighted = point.Weight * band.Gain * (1 - point.RangeM / band.RangeMeters) *
                    point.Transmission01 * point.Light01 * motionGain;
                visible += weighted;
                if (inPrimary) primary += weighted;
            }
            return visible > 0
                ? new SightMeasurement(SightStatus.Visible, Mathf.Clamp01((float)(visible / total)),
                    Mathf.Clamp01((float)(primary / total)))
                : new SightMeasurement(unresolved ? SightStatus.Unknown : SightStatus.NotVisible);
        }

        public static float SoftCoverTransmission(float densityPerMeter, float lengthMeters)
        {
            if (!float.IsFinite(densityPerMeter) || densityPerMeter < 0 ||
                !float.IsFinite(lengthMeters) || lengthMeters < 0)
                throw new ArgumentOutOfRangeException(nameof(densityPerMeter));
            return Mathf.Exp(-densityPerMeter * lengthMeters);
        }

        // The adapter supplies contributions with qualified paths and applies each source once.
        public static float GameplayLight(float ambient, ReadOnlySpan<LightContribution> sources, long tick)
        {
            double level = ambient;
            foreach (var source in sources)
                if (tick >= source.StartTick && tick < source.ExpiresTick)
                    level += source.Amount;
            return Mathf.Clamp01((float)level);
        }
    }
}
