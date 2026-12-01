using System;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MochiGrove.World.Editor.BiomeCover
{
    internal sealed class GrassGeometryScope : IDisposable
    {
        private readonly Mesh mesh = new();
        public Vector3[] Vertices { get; private set; }
        public Vector2[] Uv => mesh.uv;
        public int[] Triangles => mesh.triangles;

        public void Set(MeshFilter[] parts, Transform model)
        {
            mesh.CombineMeshes(parts.Select(p => new CombineInstance {
                mesh = p.sharedMesh,
                transform = model.worldToLocalMatrix * p.transform.localToWorldMatrix
            }).ToArray(), true, true);
            mesh.RecalculateBounds();
            var box = mesh.bounds;
            var foot = new Vector3(box.center.x, box.min.y, box.center.z);
            float across = 1 / Mathf.Max(box.size.x, box.size.z);
            float height = 1 / box.size.y;
            var vertices = mesh.vertices;
            for (int i = 0; i < vertices.Length; i++)
                vertices[i] = Vector3.Scale(vertices[i] - foot, new Vector3(across, height, across));
            Vertices = vertices;
        }

        public void Dispose() => Object.DestroyImmediate(mesh);
    }
}