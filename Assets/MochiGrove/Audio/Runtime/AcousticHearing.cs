using System;
using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using MochiGrove.Audio.Runtime.Contracts;
using UnityEngine;

namespace MochiGrove.Audio.Runtime
{
    /// <summary>Shared acoustic sample for hearing qualification and spatial playback.</summary>
    public static class AcousticHearing
    {
        public static bool TrySample(in AgentTrace trace, in AgentWorldPoint ear, long tick, IAcousticPath path,
            out float strength, out float transmission)
        {
            strength = transmission = 0;
            if ((trace.Channels & StimulusChannel.Hearing) == 0 || tick < trace.RefreshedTick ||
                tick >= trace.ExpiresTick || !AcousticValue.Point(trace.Location) || !AcousticValue.Point(ear) ||
                trace.Location.RegionId != ear.RegionId || !AcousticValue.InRange(trace.Cover01, 1) ||
                !AcousticValue.NonNegative(trace.RangeMeters) || !AcousticValue.NonNegative(trace.Intensity))
                return false;

            double range = (double)trace.RangeMeters * (1 - trace.Cover01);
            double x = (double)trace.Location.Position.x - ear.Position.x;
            double y = (double)trace.Location.Position.y - ear.Position.y;
            double z = (double)trace.Location.Position.z - ear.Position.z;
            double distance = Math.Sqrt(x * x + y * y + z * z);
            if (range <= 0 || distance >= range || path == null ||
                !path.TryReadTransmission(trace.Location, ear, tick, out float gain) ||
                !AcousticValue.InRange(gain, 1))
                return false;

            transmission = gain;
            strength = AcousticValue.Unit(trace.Intensity * (1 - distance / range) * gain);
            return true;
        }

        /// <summary>World supplies physical blocker identities, collapsing multiple colliders per blocker.</summary>
        public static float Transmission(IEnumerable<(string BlockerId, float Gain)> blockers)
        {
            var seen = new Dictionary<string, float>(StringComparer.Ordinal);
            float transmission = 1;
            foreach (var blocker in blockers)
            {
                if (!AcousticValue.Id(blocker.BlockerId) || !AcousticValue.InRange(blocker.Gain, 1))
                    throw new ArgumentException("Invalid acoustic blocker.", nameof(blockers));
                if (seen.TryAdd(blocker.BlockerId, blocker.Gain))
                    transmission *= blocker.Gain;
                else if (seen[blocker.BlockerId] != blocker.Gain)
                    throw new ArgumentException("Conflicting acoustic blocker gains.", nameof(blockers));
            }
            return transmission;
        }

        /// <summary>Sample nearby background traces before applying the ear's hearing threshold.</summary>
        public static float BackgroundMask(AcousticCatalog catalog, IReadOnlyList<AgentTraceCandidate> candidates,
            in AgentWorldPoint ear, long tick, IAcousticPath path)
        {
            double strength = 0;
            foreach (var candidate in candidates)
            {
                var trace = candidate.Trace;
                if (catalog.IsBackground(trace.KindId) &&
                    TrySample(trace, ear, tick, path, out float sample, out _))
                    strength += sample;
            }
            return AcousticValue.Unit(strength);
        }

        public static bool TryQualify(float strength, float hearingFunction, float threshold, float maskingGain,
            float mask, out float confidence)
        {
            confidence = 0;
            if (!AcousticValue.InRange(strength, 1) || !AcousticValue.InRange(hearingFunction, 1) ||
                !AcousticValue.InRange(threshold, 1) || threshold == 0 ||
                !AcousticValue.InRange(maskingGain, 1) || !AcousticValue.InRange(mask, 1))
                return false;

            float heard = strength * hearingFunction;
            if (heard <= 0 || heard < AcousticValue.Unit(threshold + (double)maskingGain * mask)) return false;
            confidence = heard;
            return true;
        }

        public static AgentWorldPoint Estimate(in AgentWorldPoint source, float confidence, float weakCell,
            float strongCell, float minUncertainty, out float radius)
        {
            if (!AcousticValue.Point(source) || !AcousticValue.InRange(confidence, 1) ||
                !AcousticValue.NonNegative(weakCell) || !AcousticValue.NonNegative(strongCell) ||
                strongCell == 0 || weakCell < strongCell ||
                !AcousticValue.NonNegative(minUncertainty) || minUncertainty == 0)
                throw new ArgumentException("Invalid audible estimate.");

            double cell = (double)weakCell + ((double)strongCell - weakCell) * confidence;
            var p = source.Position;
            var center = new Vector3(Snap(p.x, cell), Snap(p.y, cell), Snap(p.z, cell));
            double dx = (double)p.x - center.x;
            double dy = (double)p.y - center.y;
            double dz = (double)p.z - center.z;
            radius = (float)Math.Max(minUncertainty,
                Math.Max(cell * Math.Sqrt(3) / 2, Math.Sqrt(dx * dx + dy * dy + dz * dz)));
            return new AgentWorldPoint(source.RegionId, center);
        }

        private static float Snap(float coordinate, double cell) =>
            (float)Math.Clamp(Math.Round(coordinate / cell) * cell, -float.MaxValue, float.MaxValue);
    }
}
