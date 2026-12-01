using System;
using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.World.Runtime
{
    /// <summary>Finds a route through surveyed and local points using the caller's live traversal rules.</summary>
    public sealed class TerrainRouteGraph
    {
        private readonly Vector3[] points;
        private readonly float[] distance;
        private readonly int[] previous;
        private readonly bool[] settled;
        private readonly int anchorCount;
        private const int LocalCount = 8;

        public TerrainRouteGraph(IReadOnlyList<Vector3> anchors)
        {
            anchorCount = anchors.Count;
            points = new Vector3[anchorCount + LocalCount + 2];
            for (int i = 0; i < anchorCount; i++) points[i + 2] = anchors[i];
            distance = new float[points.Length];
            previous = new int[points.Length];
            settled = new bool[points.Length];
        }

        public bool TryFind(Vector3 origin, Vector3 destination, Func<Vector3, Vector3, bool> canTraverse,
            List<Vector3> route, bool localDetours = true)
        {
            route.Clear();
            if (canTraverse(origin, destination))
            {
                route.Add(destination);
                return true;
            }

            points[0] = origin;
            points[1] = destination;
            int count = anchorCount + 2;
            if (localDetours)
            {
                Vector3 bearing = destination - origin;
                bearing.y = 0;
                float startAngle = Mathf.Atan2(bearing.z, bearing.x);
                for (int i = 0; i < LocalCount; i++)
                {
                    float angle = startAngle + i * (2 * Mathf.PI / LocalCount);
                    points[count++] = origin + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * 3;
                }
            }
            Array.Fill(distance, float.PositiveInfinity);
            Array.Fill(previous, -1);
            Array.Clear(settled, 0, settled.Length);
            distance[0] = 0;

            for (int iteration = 0; iteration < count; iteration++)
            {
                int current = -1;
                float nearest = float.PositiveInfinity;
                for (int i = 0; i < count; i++)
                {
                    if (settled[i] || distance[i] >= nearest) continue;
                    nearest = distance[i];
                    current = i;
                }
                if (current < 0) return false;
                if (current == 1)
                {
                    for (int cursor = current; cursor > 0; cursor = previous[cursor])
                        route.Add(points[cursor]);
                    route.Reverse();
                    return true;
                }

                settled[current] = true;
                for (int next = 1; next < count; next++)
                {
                    if (settled[next] || current == 0 && next == 1) continue;
                    Vector3 delta = points[next] - points[current];
                    delta.y = 0;
                    float proposed = nearest + delta.magnitude;
                    if (proposed >= distance[next] || !canTraverse(points[current], points[next])) continue;
                    distance[next] = proposed;
                    previous[next] = current;
                }
            }
            return false;
        }
    }
}
