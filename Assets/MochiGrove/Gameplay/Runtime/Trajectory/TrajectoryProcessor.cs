using System;
using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Trajectory
{
    // Preview is valid until the next Build; Freeze copies only the committed trajectory.
    public sealed class TrajectoryProcessor
    {
        private readonly Vector3[] first = new Vector3[1024];
        private readonly Vector3[] second = new Vector3[1024];
        private readonly Vector3[] output = new Vector3[256];
        public int Count { get; private set; }
        public float Length { get; private set; }
        public Vector3 this[int index] => index >= 0 && index < Count ? output[index] : throw new ArgumentOutOfRangeException(nameof(index));

        public TrajectoryError Build(IReadOnlyList<Vector2> stroke, CameraSnapshot camera, Vector3 origin,
            Vector3 endpoint, TrajectorySettings settings)
        {
            Count = 0; Length = 0;
            if (stroke == null || stroke.Count < 2 || settings.Range <= 0 || !Finite(origin) || !Finite(endpoint) ||
                !Finite(camera.Position) || !float.IsFinite(camera.Aspect) || camera.Aspect <= 0 ||
                !float.IsFinite(camera.VerticalFov) || camera.VerticalFov <= 1 || camera.VerticalFov >= 179 ||
                !float.IsFinite(Quaternion.Dot(camera.Rotation, camera.Rotation)) ||
                Mathf.Abs(Quaternion.Dot(camera.Rotation, camera.Rotation) - 1) > 0.001f)
                return TrajectoryError.InvalidInput;
            if (stroke.Count > settings.MaximumRawPoints) return TrajectoryError.RawPointLimit;
            float screenLength = 0;
            for (int i = 0; i < stroke.Count; ++i)
            {
                Vector2 point = stroke[i];
                if (!float.IsFinite(point.x) || !float.IsFinite(point.y) || point.x < 0 || point.x > 1 || point.y < 0 || point.y > 1)
                    return TrajectoryError.InvalidInput;
                if (i == 0) continue;
                float distance = ScreenDistance(stroke[i - 1], point, camera.Aspect);
                if (distance < 1e-8f) return TrajectoryError.InvalidInput;
                screenLength += distance;
            }
            if (screenLength < settings.MinimumStroke) return TrajectoryError.StrokeTooShort;
            float originDepth = Vector3.Dot(origin - camera.Position, camera.Forward);
            float endDepth = Vector3.Dot(endpoint - camera.Position, camera.Forward);
            if (originDepth <= 0.001f || endDepth <= originDepth + 0.001f) return TrajectoryError.BehindCamera;
            if (Vector3.Distance(origin, endpoint) > settings.Range + 0.001f) return TrajectoryError.OutsideRange;
            float travelled = 0;
            float frustumHeightFactor = 2 * Mathf.Tan(camera.VerticalFov * Mathf.Deg2Rad * 0.5f);
            for (int i = 0; i < stroke.Count; ++i)
            {
                if (i > 0) travelled += ScreenDistance(stroke[i - 1], stroke[i], camera.Aspect);
                float t = travelled / screenLength;
                Vector2 deviation = stroke[i] - Vector2.LerpUnclamped(stroke[0], stroke[stroke.Count - 1], t);
                float metres = Mathf.LerpUnclamped(originDepth, endDepth, t) * frustumHeightFactor;
                Vector3 offset = camera.Right * (deviation.x * camera.Aspect * metres) + camera.Up * (deviation.y * metres);
                first[i] = Vector3.LerpUnclamped(origin, endpoint, t) + offset * (4 * t * (1 - t));
            }
            first[0] = origin; first[stroke.Count - 1] = endpoint;
            int count = Smooth(first, stroke.Count, second);
            count = Smooth(second, count, first);
            float length = 0;
            for (int i = 0; i < count; ++i)
            {
                if (!Finite(first[i])) return TrajectoryError.InvalidInput;
                if (Vector3.Distance(origin, first[i]) > settings.Range + 0.001f) return TrajectoryError.OutsideRange;
                if (i > 0) length += Vector3.Distance(first[i - 1], first[i]);
            }
            if (!float.IsFinite(length) || length > settings.MaximumLength) return TrajectoryError.PathTooLong;
            if (length < 0.001f) return TrajectoryError.InvalidInput;
            if (!Resample(first, count, settings.Spacing, settings.MaximumWorldPoints))
            { Count = 0; return TrajectoryError.WorldPointLimit; }
            for (int i = 1; i < Count - 1; ++i)
            {
                Vector3 a = output[i] - output[i - 1];
                Vector3 b = output[i + 1] - output[i];
                float la = a.magnitude, lb = b.magnitude;
                if (la < 1e-6f || lb < 1e-6f) { Count = 0; return TrajectoryError.InvalidInput; }
                float cross = Vector3.Cross(a, b).magnitude;
                if (Vector3.Dot(a / la, b / lb) < -0.999f)
                { Count = 0; return TrajectoryError.ExcessiveCurvature; }
                if (cross < 1e-8f) continue;
                float radius = la * lb * (a + b).magnitude / (2 * cross);
                if (radius + 1e-4f < settings.MinimumRadius)
                { Count = 0; return TrajectoryError.ExcessiveCurvature; }
            }
            Length = 0;
            for (int i = 1; i < Count; ++i) Length += Vector3.Distance(output[i - 1], output[i]);
            return TrajectoryError.None;
        }

        public TrajectorySnapshot Freeze()
        {
            if (Count < 2) throw new InvalidOperationException("No valid trajectory to commit.");
            return new TrajectorySnapshot(output, Count, Length);
        }

        private static int Smooth(Vector3[] source, int count, Vector3[] destination)
        {
            int written = 0;
            destination[written++] = source[0];
            for (int i = 0; i < count - 1; ++i)
            {
                destination[written++] = Vector3.LerpUnclamped(source[i], source[i + 1], 0.25f);
                destination[written++] = Vector3.LerpUnclamped(source[i], source[i + 1], 0.75f);
            }
            destination[written++] = source[count - 1];
            return written;
        }

        private bool Resample(Vector3[] source, int count, float spacing, int maximum)
        {
            Count = 1; output[0] = source[0];
            float next = spacing, travelled = 0;
            for (int i = 1; i < count; ++i)
            {
                float length = Vector3.Distance(source[i - 1], source[i]);
                if (length < 1e-8f) continue;
                while (next <= travelled + length)
                {
                    if (Count >= maximum) return false;
                    output[Count++] = Vector3.LerpUnclamped(source[i - 1], source[i], (next - travelled) / length);
                    next += spacing;
                }
                travelled += length;
            }
            if ((output[Count - 1] - source[count - 1]).sqrMagnitude > 1e-8f)
            {
                if (Count >= maximum) return false;
                output[Count++] = source[count - 1];
            }
            else output[Count - 1] = source[count - 1];
            return Count >= 2;
        }

        private static float ScreenDistance(Vector2 a, Vector2 b, float aspect) =>
            new Vector2((b.x - a.x) * aspect, b.y - a.y).magnitude;
        private static bool Finite(Vector3 value) => float.IsFinite(value.x) && float.IsFinite(value.y) && float.IsFinite(value.z);
    }
}
