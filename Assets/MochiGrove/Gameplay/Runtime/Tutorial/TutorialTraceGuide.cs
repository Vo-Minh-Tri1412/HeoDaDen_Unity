using System;
using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Tutorial
{
    [Serializable]
    public sealed class TutorialTraceGuide
    {
        [SerializeField] private Vector2[] points = Array.Empty<Vector2>();
        [SerializeField] private float tolerance;
        [SerializeField] private string textKey;

        public IReadOnlyList<Vector2> Points => points;
        public string TextKey => textKey;

        internal bool IsValid()
        {
            if (points == null || points.Length < 2 || !float.IsFinite(tolerance) || tolerance <= 0)
                return false;

            for (int i = 0; i < points.Length; i++)
                if (!InViewport(points[i]) || (i > 0 && points[i].Equals(points[i - 1])))
                    return false;
            return true;
        }

        internal bool Matches(IReadOnlyList<Vector2> stroke, float aspect)
        {
            if (stroke == null || stroke.Count < 2 || !float.IsFinite(aspect) || aspect <= 0)
                return false;

            double radiusSquared = (double)tolerance * tolerance;
            if (!(DistanceSquared(stroke[0], points[0], aspect) <= radiusSquared) ||
                !(DistanceSquared(stroke[stroke.Count - 1], points[points.Length - 1], aspect) <= radiusSquared))
                return false;

            int next = 1;
            bool moved = false;
            for (int i = 1; i < stroke.Count; i++)
            {
                if (!InViewport(stroke[i - 1]) || !InViewport(stroke[i]))
                    return false;

                moved |= !stroke[i - 1].Equals(stroke[i]);
                // One sampled segment can cross several guided points during a fast stroke.
                double first = 0;
                while (next < points.Length && TryEnter(stroke[i - 1], stroke[i], points[next],
                    aspect, radiusSquared, ref first))
                    next++;
            }

            return moved && next == points.Length;
        }

        private static bool TryEnter(Vector2 from, Vector2 to, Vector2 point, float aspect,
            double radiusSquared, ref double first)
        {
            double dx = ((double)to.x - from.x) * aspect, dy = (double)to.y - from.y;
            double px = ((double)point.x - from.x) * aspect, py = (double)point.y - from.y;
            double lengthSquared = dx * dx + dy * dy;
            if (lengthSquared == 0)
                return px * px + py * py <= radiusSquared;

            double center = (px * dx + py * dy) / lengthSquared;
            double perpendicularX = px - center * dx, perpendicularY = py - center * dy;
            double overlap = radiusSquared - perpendicularX * perpendicularX - perpendicularY * perpendicularY;
            if (overlap < 0)
                return false;

            double halfWidth = Math.Sqrt(overlap / lengthSquared);
            double entry = Math.Max(first, center - halfWidth);
            if (entry > Math.Min(1, center + halfWidth))
                return false;

            first = entry;
            return true;
        }

        private static bool InViewport(Vector2 point) =>
            point.x >= 0 && point.x <= 1 && point.y >= 0 && point.y <= 1;

        private static double DistanceSquared(Vector2 a, Vector2 b, float aspect)
        {
            double dx = ((double)a.x - b.x) * aspect, dy = (double)a.y - b.y;
            return dx * dx + dy * dy;
        }
    }
}
