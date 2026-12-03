using System.Collections.Generic;
using MochiGrove.PlayerMap.Runtime.Knowledge;
using UnityEngine;
using UnityEngine.UI;

namespace MochiGrove.PlayerUI
{
    [AddComponentMenu("")]
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class PlayerUiKnowledgeStroke : MaskableGraphic
    {
        private readonly List<Vector2> route = new();
        private readonly List<Vector2> outline = new();
        private Vector2? point, fanOrigin;
        private float ink, gap;
        private bool fill;

        internal void Clear()
        {
            route.Clear();
            outline.Clear();
            point = fanOrigin = null;
            fill = false;
        }

        internal void SetRoute(IEnumerable<Vector3> points, System.Func<Vector3, Vector2?> project)
        {
            foreach (var vertex in points)
            {
                var pixel = project(vertex);
                route.Add(pixel ?? new Vector2(float.NaN, float.NaN));
            }
        }

        internal void SetPoint(Vector2 pixel) => point = pixel;

        internal void AddOutline(Vector2 pixel) => outline.Add(pixel);

        internal void SetFill(Vector2 origin)
        {
            fanOrigin = origin;
            fill = true;
        }

        internal void Present(Color tint, MapLineStyle certainty)
        {
            color = tint;
            (ink, gap) = PlayerUiKnowledgePresentation.StrokePattern(certainty);
            SetVerticesDirty();
        }

        internal float HitDistance(Vector2 cursor)
        {
            float distanceSquared = point.HasValue ? (cursor - point.Value).sqrMagnitude : float.PositiveInfinity;
            return Mathf.Min(distanceSquared, Mathf.Min(PathDistance(route, cursor), PathDistance(outline, cursor)));
        }

        private static float PathDistance(List<Vector2> path, Vector2 cursor)
        {
            float best = float.PositiveInfinity;
            for (int i = 1; i < path.Count; i++)
            {
                var start = path[i - 1];
                var span = path[i] - start;
                float lengthSquared = span.sqrMagnitude;
                if (!float.IsFinite(lengthSquared) || lengthSquared <= 0) continue;
                float t = Mathf.Clamp01(Vector2.Dot(cursor - start, span) / lengthSquared);
                best = Mathf.Min(best, (cursor - (start + t * span)).sqrMagnitude);
            }
            return best;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (fill && fanOrigin.HasValue)
            {
                var wash = PlayerUiFrame.WithAlpha(color, color.a * .19f);
                for (int i = 1; i < outline.Count; i++)
                    Triangle(mesh, fanOrigin.Value, outline[i - 1], outline[i], wash);
            }

            DrawPath(mesh, outline, 2);
            DrawPath(mesh, route, 3);
            if (point is not Vector2 center) return;
            var previous = center + Vector2.right * 15;
            for (int i = 1; i <= 24; i++)
            {
                float theta = i * Mathf.PI / 12;
                var next = center + new Vector2(Mathf.Cos(theta), Mathf.Sin(theta)) * 15;
                Stroke(mesh, previous, next, 2, (i - 1) * 3.915f);
                previous = next;
            }
        }

        private void DrawPath(VertexHelper mesh, List<Vector2> path, float width)
        {
            float phase = 0;
            for (int i = 1; i < path.Count && mesh.currentVertCount < 63000; i++)
            {
                float length = (path[i] - path[i - 1]).magnitude;
                if (!float.IsFinite(length))
                {
                    phase = 0;
                    continue;
                }
                Stroke(mesh, path[i - 1], path[i], width, phase);
                phase = (phase + length) % Period;
            }
        }

        private float Period => ink + gap;

        private void Stroke(VertexHelper mesh, Vector2 start, Vector2 end, float width, float phase)
        {
            var span = end - start;
            float length = span.magnitude;
            if (!float.IsFinite(length) || length < .01f) return;

            // Clip before tessellating dashes so zoomed/offscreen routes do not flood the Canvas mesh.
            var size = rectTransform.rect.size;
            float from = 0, to = 1;
            if (!Clip(-span.x, start.x + 2, ref from, ref to) ||
                !Clip(span.x, size.x + 2 - start.x, ref from, ref to) ||
                !Clip(-span.y, start.y + 2, ref from, ref to) ||
                !Clip(span.y, size.y + 2 - start.y, ref from, ref to)) return;
            if (gap == 0)
            {
                Quad(mesh, start + span * from, start + span * to, width);
                return;
            }

            float period = Period;
            float first = from * length;
            float last = to * length;
            float dash = first - (phase + first) % period;
            var direction = span / length;
            for (; dash < last && mesh.currentVertCount < 63000; dash += period)
            {
                float begin = Mathf.Max(first, dash);
                float finish = Mathf.Min(last, dash + ink);
                if (begin < finish) Quad(mesh, start + direction * begin, start + direction * finish, width);
            }
        }

        private static bool Clip(float direction, float distance, ref float from, ref float to)
        {
            if (direction == 0) return distance >= 0;
            float hit = distance / direction;
            if (direction < 0) from = Mathf.Max(from, hit);
            else to = Mathf.Min(to, hit);
            return from <= to;
        }

        private void Quad(VertexHelper mesh, Vector2 start, Vector2 end, float width)
        {
            var edge = Vector2.Perpendicular((end - start).normalized) * (width / 2);
            int i = mesh.currentVertCount;
            Vertex(mesh, start - edge, color);
            Vertex(mesh, start + edge, color);
            Vertex(mesh, end + edge, color);
            Vertex(mesh, end - edge, color);
            mesh.AddTriangle(i, i + 1, i + 2);
            mesh.AddTriangle(i, i + 2, i + 3);
        }

        private static void Triangle(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Color tint)
        {
            int i = mesh.currentVertCount;
            Vertex(mesh, a, tint);
            Vertex(mesh, b, tint);
            Vertex(mesh, c, tint);
            mesh.AddTriangle(i, i + 1, i + 2);
        }

        private static void Vertex(VertexHelper mesh, Vector2 pixel, Color tint) =>
            mesh.AddVert(new Vector2(pixel.x, -pixel.y), tint, Vector2.zero);
    }
}
