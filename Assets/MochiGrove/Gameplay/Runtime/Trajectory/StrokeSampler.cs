using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Trajectory
{
    // Spatial sampling, not one point per render frame. The unsampled endpoint remains visible.
    public sealed class StrokeSampler : IReadOnlyList<Vector2>
    {
        private readonly Vector2[] points = new Vector2[256];
        private int stored;
        private Vector2 cursor;
        private float aspect;
        private float spacing;
        private float carried;
        private int limit;
        public bool Exceeded { get; private set; }
        private bool HasEndpoint => stored > 0 && (cursor - points[stored - 1]).sqrMagnitude > 1e-12f;
        public int Count => Exceeded ? limit + 1 : stored + (HasEndpoint ? 1 : 0);
        public Vector2 this[int index]
        {
            get
            {
                if (index < 0 || index >= Count) throw new ArgumentOutOfRangeException(nameof(index));
                return index < stored ? points[index] : cursor;
            }
        }

        public void Begin(Vector2 start, float viewportAspect, TrajectorySettings settings)
        {
            if (!float.IsFinite(viewportAspect) || viewportAspect <= 0 || settings.StrokeSpacing <= 0 ||
                !float.IsFinite(start.x) || !float.IsFinite(start.y)) throw new ArgumentException("Invalid stroke context.");
            aspect = viewportAspect; spacing = settings.StrokeSpacing; limit = settings.MaximumRawPoints;
            cursor = points[0] = start; stored = 1; carried = 0; Exceeded = false;
        }

        public void Append(Vector2 end)
        {
            if (stored == 0) throw new InvalidOperationException("Begin the stroke before sampling.");
            if (!float.IsFinite(end.x) || !float.IsFinite(end.y)) { Exceeded = true; return; }
            Vector2 segmentStart = cursor;
            cursor = end;
            if (Exceeded) return;
            float distance = Metric(end - segmentStart);
            while (distance + carried >= spacing && distance > 1e-9f)
            {
                if (stored >= limit) { Exceeded = true; return; }
                float needed = spacing - carried;
                segmentStart = Vector2.LerpUnclamped(segmentStart, end, needed / distance);
                points[stored++] = segmentStart;
                distance -= needed;
                carried = 0;
            }
            carried += distance;
            if (Count > limit) Exceeded = true;
        }

        private float Metric(Vector2 delta) => new Vector2(delta.x * aspect, delta.y).magnitude;
        public IEnumerator<Vector2> GetEnumerator()
        { for (int i = 0; i < Count; ++i) yield return this[i]; }
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
