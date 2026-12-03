using System;
using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Melee
{
    /// <summary>Reviewed fixed-tick root and segment anchors in the move's local frame.</summary>
    public sealed class MeleeTrack
    {
        private readonly (Vector3 root, Vector3 a, Vector3 b, float yaw)[] samples;
        public string Id { get; }
        public float Thickness { get; }
        public int Ticks => samples.Length - 1;

        public MeleeTrack(string id, float thickness, float maxTravelPerTick, float maxYawPerTick,
            params (Vector3 root, Vector3 a, Vector3 b, float yaw)[] samples)
        {
            if (string.IsNullOrWhiteSpace(id) || !(thickness > 0 && float.IsFinite(thickness)) ||
                !(maxTravelPerTick > 0 && float.IsFinite(maxTravelPerTick)) ||
                !(maxYawPerTick >= 0 && maxYawPerTick <= 180) || samples == null || samples.Length < 2)
                throw new ArgumentException("Invalid Melee track definition.");

            for (int i = 0; i < samples.Length; i++)
            {
                var sample = samples[i];
                if (!Finite(sample.root) || !Finite(sample.a) || !Finite(sample.b) || !float.IsFinite(sample.yaw))
                    throw new ArgumentException("Nonfinite track sample.");
                if (i == 0) continue;
                var before = samples[i - 1];
                if ((sample.root - before.root).magnitude > maxTravelPerTick ||
                    (sample.a - before.a).magnitude > maxTravelPerTick ||
                    (sample.b - before.b).magnitude > maxTravelPerTick ||
                    Math.Abs(Mathf.DeltaAngle(before.yaw, sample.yaw)) > maxYawPerTick)
                    throw new ArgumentException("Track exceeds reviewed per-tick motion.");
            }
            (Id, Thickness, this.samples) = (id, thickness, ((Vector3, Vector3, Vector3, float)[])samples.Clone());
        }

        public (Vector3 root, Vector3 a, Vector3 b, float yaw) Sample(int elapsed) => samples[elapsed];

        private static bool Finite(Vector3 v) =>
            float.IsFinite(v.x) && float.IsFinite(v.y) && float.IsFinite(v.z);
    }
}
