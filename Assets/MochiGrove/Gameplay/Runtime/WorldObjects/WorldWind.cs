using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.WorldObjects
{
    /// <summary>Session wind. Ambient phase is a pure function of the saved world clock and authored seed.</summary>
    public sealed class WorldWind
    {
        private readonly List<WindGust> gusts = new(16);
        private readonly WindTuning tuning;
        private readonly LayerMask blockers;
        private double seconds;
        private long sample = -1;
        private Vector3 current, next;
        public Vector3 Ambient { get; private set; }
        public bool HasGusts => gusts.Count != 0;
        public Vector3? LabWind { get; set; }

        public WorldWind(WindTuning tuning, LayerMask blockers)
        {
            this.tuning = tuning;
            this.blockers = blockers;
        }

        public void Step(double worldSeconds, float fog)
        {
            seconds = worldSeconds;
            for (int i = gusts.Count - 1; i >= 0; i--)
                if (seconds - gusts[i].Started >= tuning.GustSeconds)
                    gusts.RemoveAt(i);

            const double sampleSeconds = 12;
            double phase = seconds / sampleSeconds;
            long index = (long)phase;
            if (sample != index)
            {
                if (sample + 1 == index && sample >= 0) current = next;
                else current = AmbientKey(index);
                next = AmbientKey(index + 1);
                sample = index;
            }
            float blend = (float)(phase - index);
            Ambient = LabWind ?? Vector3.LerpUnclamped(current, next, blend * blend * (3 - 2 * blend))
                * (1 - .15f * Mathf.Clamp01(fog));
        }

        private Vector3 AmbientKey(long index)
        {
            float strength = Noise(index, tuning.Seed);
            float angle = Mathf.PI * 2 * Noise(index, ~tuning.Seed);
            return new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) *
                (strength * strength * tuning.MaximumSpeed);
        }

        private static float Noise(long index, int seed)
        {
            unchecked
            {
                uint value = (uint)index * 0x9e3779b9u ^ (uint)seed;
                value = (value ^ (value >> 16)) * 0x7feb352du;
                value = (value ^ (value >> 15)) * 0x846ca68bu;
                return ((value ^ (value >> 16)) >> 8) / 16777215f;
            }
        }

        public void AddGust(Vector3 from, Vector3 to, Vector3 direction, float radius,
            float impulse, float falloff, Transform excludedBody = null)
        {
            direction.y = 0;
            direction.Normalize();
            float speed = tuning.GustSpeed * Mathf.Sqrt(impulse / 64);
            // Adjacent projectile segments share their capsule until its size reaches one metre.
            for (int i = gusts.Count - 1; i >= 0; i--)
            {
                var prior = gusts[i];
                if (direction == Vector3.zero || prior.Speed != speed || prior.ExcludedBody != excludedBody
                    || prior.Radius != radius || prior.Falloff != falloff || Vector3.Dot(prior.Direction, direction) < .99f ||
                    (prior.To - from).sqrMagnitude > .0001f || (prior.From - to).sqrMagnitude > 1) continue;
                prior.To = to;
                prior.Started = seconds;
                gusts[i] = prior;
                return;
            }
            if (gusts.Count == 64) gusts.RemoveAt(0);
            gusts.Add(new WindGust
            {
                From = from, To = to, Direction = direction, Radius = radius,
                Speed = speed, Falloff = falloff, Started = seconds, ExcludedBody = excludedBody
            });
        }

        public Vector3 Sample(Vector3 point, float exposure, Transform receiver = null)
        {
            if (gusts.Count == 0) return Ambient * exposure;
            Vector3 gust = Vector3.zero;
            float strongest = 0;
            foreach (var source in gusts)
            {
                Vector3 candidate = source.Sample(point, seconds, tuning.GustSeconds, blockers, receiver);
                float strength = candidate.sqrMagnitude;
                if (strength <= strongest) continue;
                strongest = strength;
                gust = candidate;
            }
            float localOverride = Mathf.Clamp01(Mathf.Sqrt(strongest) / tuning.MaximumSpeed);
            return Ambient * (exposure * (1 - localOverride)) + gust;
        }
    }
}
