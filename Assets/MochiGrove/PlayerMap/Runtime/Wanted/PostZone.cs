using System;
using System.Collections.Generic;
using MochiGrove.PlayerMap.Runtime.Knowledge;
using UnityEngine;

namespace MochiGrove.PlayerMap.Runtime.Wanted
{
    /// <summary>An authored post boundary in region-local X/Z metres.</summary>
    [Serializable]
    public sealed class PostZone
    {
        [SerializeField] private string postId;
        [SerializeField] private string regionId;
        [SerializeField] private string nameKey;
        [SerializeField] private MapAffiliation affiliation;
        [SerializeField] private int priority;
        [SerializeField] private Vector2[] boundary;

        public string PostId => postId;
        public string RegionId => regionId;
        public string NameKey => nameKey;
        public MapAffiliation Affiliation => affiliation;
        public int Priority => priority;
        public int VertexCount => boundary?.Length ?? 0;
        public Vector2 VertexAt(int index) => boundary[index];

        public PostZone(string postId, string regionId, string nameKey, MapAffiliation affiliation,
            int priority, IReadOnlyList<Vector2> boundary)
        {
            this.postId = postId;
            this.regionId = regionId;
            this.nameKey = nameKey;
            this.affiliation = affiliation;
            this.priority = priority;
            this.boundary = boundary == null ? Array.Empty<Vector2>() : new Vector2[boundary.Count];
            for (int i = 0; i < this.boundary.Length; i++)
                this.boundary[i] = boundary[i];
        }

        internal bool IsValid()
        {
            if (string.IsNullOrWhiteSpace(postId) || string.IsNullOrWhiteSpace(regionId) ||
                string.IsNullOrWhiteSpace(nameKey) || affiliation < MapAffiliation.Unknown ||
                affiliation > MapAffiliation.Wildlife || VertexCount < 3)
                return false;

            double twiceArea = 0;
            for (int i = 0; i < boundary.Length; i++)
            {
                var start = boundary[i];
                var end = boundary[Next(i)];
                if (!IsFinite(start) || start.Equals(end))
                    return false;
                twiceArea += (double)start.x * end.y - (double)start.y * end.x;
            }
            if (twiceArea == 0)
                return false;

            for (int i = 0; i < boundary.Length; i++)
            {
                int iEnd = Next(i);
                var start = boundary[i];
                var end = boundary[iEnd];
                var after = boundary[Next(iEnd)];
                if (OnEdge(start, end, after) || OnEdge(end, after, start))
                    return false;

                for (int j = i + 1; j < boundary.Length; j++)
                {
                    int jEnd = Next(j);
                    if (iEnd != j && jEnd != i && Intersects(start, end, boundary[j], boundary[jEnd]))
                        return false;
                }
            }
            return true;
        }

        internal bool Contains(Vector2 point)
        {
            if (!IsFinite(point))
                return false;

            bool inside = false;
            for (int i = 0; i < boundary.Length; i++)
            {
                var start = boundary[i];
                var end = boundary[Next(i)];
                if (OnEdge(start, end, point))
                    return true;

                if ((start.y > point.y) != (end.y > point.y) &&
                    point.x < start.x + ((double)end.x - start.x) * ((double)point.y - start.y) / ((double)end.y - start.y))
                    inside = !inside;
            }
            return inside;
        }

        private int Next(int index) => (index + 1) % boundary.Length;

        private static bool IsFinite(Vector2 point) => float.IsFinite(point.x) && float.IsFinite(point.y);

        private static double Turn(Vector2 a, Vector2 b, Vector2 c) =>
            ((double)b.x - a.x) * ((double)c.y - a.y) - ((double)b.y - a.y) * ((double)c.x - a.x);

        private static bool OnEdge(Vector2 a, Vector2 b, Vector2 point) =>
            Turn(a, b, point) == 0 &&
            point.x >= Math.Min(a.x, b.x) && point.x <= Math.Max(a.x, b.x) &&
            point.y >= Math.Min(a.y, b.y) && point.y <= Math.Max(a.y, b.y);

        private static bool Intersects(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            double cSide = Turn(a, b, c);
            double dSide = Turn(a, b, d);
            double aSide = Turn(c, d, a);
            double bSide = Turn(c, d, b);
            return (cSide != 0 && dSide != 0 && aSide != 0 && bSide != 0 &&
                    (cSide > 0) != (dSide > 0) && (aSide > 0) != (bSide > 0)) ||
                OnEdge(a, b, c) || OnEdge(a, b, d) || OnEdge(c, d, a) || OnEdge(c, d, b);
        }
    }
}
