using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MochiGrove.TitanMission.Editor
{
    internal sealed class ForestPilotMesh
    {
        private readonly List<Vector3> vertices = new();
        private readonly List<Vector3> normals = new();
        private readonly List<Vector2> uv = new();
        private readonly List<Color> color = new();

        internal void AddClipped(ForestPilotVertex a, ForestPilotVertex b, ForestPilotVertex c, float seam, bool west)
        {
            var polygon = new List<ForestPilotVertex>(4);
            Clip(c, a);
            Clip(a, b);
            Clip(b, c);
            for (int i = 1; i + 1 < polygon.Count; i++)
            {
                Add(polygon[0]); Add(polygon[i]); Add(polygon[i + 1]);
            }

            void Clip(ForestPilotVertex previous, ForestPilotVertex next)
            {
                bool prevInside = west ? previous.Point.x <= seam : previous.Point.x >= seam;
                bool nextInside = west ? next.Point.x <= seam : next.Point.x >= seam;
                if (prevInside != nextInside)
                    polygon.Add(ForestPilotVertex.Lerp(previous, next,
                        (seam - previous.Point.x) / (next.Point.x - previous.Point.x)));
                if (nextInside) polygon.Add(next);
            }
        }

        private void Add(ForestPilotVertex v)
        {
            vertices.Add(v.Point);
            normals.Add(v.Normal);
            uv.Add(new Vector2(v.Point.x, v.Point.z) / 2.8f);
            color.Add(new Color(1, 1, 1, v.Alpha));
        }

        internal Mesh Build(string name)
        {
            var result = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            result.SetVertices(vertices);
            result.SetNormals(normals);
            result.SetUVs(0, uv);
            result.SetColors(color);
            var indices = new int[vertices.Count];
            for (int i = 0; i < indices.Length; i++) indices[i] = i;
            result.SetTriangles(indices, 0);
            result.RecalculateBounds();
            return result;
        }
    }
}
