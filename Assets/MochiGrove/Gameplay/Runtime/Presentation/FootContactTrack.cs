using System;
using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Presentation
{
    [Serializable]
    public sealed class FootContactTrack
    {
        [SerializeField] private AnimationClip clip;
        [SerializeField, Tooltip("Normalized markers in playback order, starting with the left foot. Alternate L/R and wrap once at the clip boundary.")]
        private float[] markers = Array.Empty<float>();
        [SerializeField, Tooltip("Optional measured offsets from the foot socket to the boot support patch, in model axes.")]
        private Vector3[] supportOffsets = Array.Empty<Vector3>();
        [SerializeField, Min(.01f)] private float metersPerContact = .75f;

        internal float MetersPerContact => metersPerContact;

        internal bool Matches(AnimationClip expected)
        {
            if (!clip || clip != expected || markers == null || markers.Length < 2 || markers.Length % 2 != 0 ||
                !float.IsFinite(metersPerContact) || metersPerContact <= 0f) return false;
            foreach (float marker in markers)
                if (!float.IsFinite(marker) || marker < 0f || marker >= 1f) return false;
            if (supportOffsets != null && supportOffsets.Length != 0)
            {
                if (supportOffsets.Length != markers.Length) return false;
                foreach (var offset in supportOffsets)
                    if (!float.IsFinite(offset.x) || !float.IsFinite(offset.y) || !float.IsFinite(offset.z)) return false;
            }
            float previous = markers[0];
            for (int i = 1; i < markers.Length; i++)
            {
                float next = Unwrap(markers[i]);
                if (next - previous < .001f) return false;
                previous = next;
            }
            return markers[0] + 1f - previous >= .001f;
        }

        internal double ClipSeconds(double stepPhase)
        {
            double cycle = stepPhase - Math.Floor(stepPhase / markers.Length) * markers.Length;
            int index = (int)cycle;
            float from = Unwrap(markers[index]);
            float to = index + 1 < markers.Length ? Unwrap(markers[index + 1]) : markers[0] + 1f;
            double normalized = from + (to - from) * (cycle - index);
            return (normalized - Math.Floor(normalized)) * clip.length;
        }

        private float Unwrap(float marker) => marker < markers[0] ? marker + 1f : marker;

        internal Vector3 SupportOffset(long step) => supportOffsets == null || supportOffsets.Length == 0
            ? Vector3.zero
            : supportOffsets[(int)((step % markers.Length + markers.Length) % markers.Length)];
    }
}
