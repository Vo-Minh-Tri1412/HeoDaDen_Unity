using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MochiGrove.World.Editor
{
    public static class TerrainProxyMesh
    {
        public static Mesh Build(TerrainData data, int resolution, float skirtDepth)
        {
            int end = data.heightmapResolution - 1, stride = end / (resolution - 1);
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uv = new List<Vector2>();
            var triangles = new List<int>();
            int Add(float x, float z)
            {
                float u = x / end, v = z / end;
                vertices.Add(new Vector3(u * data.size.x, data.GetInterpolatedHeight(u, v), v * data.size.z));
                normals.Add(data.GetInterpolatedNormal(u, v));
                uv.Add(new Vector2(u, v));
                return vertices.Count - 1;
            }
            for (int z = 0; z < resolution; z++) for (int x = 0; x < resolution; x++) Add(x * stride, z * stride);
            for (int z = 0; z < resolution - 1; z++)
                for (int x = 0; x < resolution - 1; x++)
                {
                    int bl = z * resolution + x, tl = bl + resolution, tr = tl + 1, br = bl + 1;
                    if (x > 0 && z > 0 && x < resolution - 2 && z < resolution - 2)
                    { triangles.AddRange(new[] { bl, tl, br, br, tl, tr }); continue; }
                    // Keep every original boundary sample while coarsening only the interior.
                    var polygon = new List<int> { bl };
                    if (x == 0) for (int k = 1; k < stride; k++) polygon.Add(Add(0, z * stride + k));
                    polygon.Add(tl);
                    if (z == resolution - 2) for (int k = 1; k < stride; k++) polygon.Add(Add(x * stride + k, end));
                    polygon.Add(tr);
                    if (x == resolution - 2) for (int k = 1; k < stride; k++) polygon.Add(Add(end, (z + 1) * stride - k));
                    polygon.Add(br);
                    if (z == 0) for (int k = 1; k < stride; k++) polygon.Add(Add((x + 1) * stride - k, 0));
                    int centre = Add((x + 0.5f) * stride, (z + 0.5f) * stride);
                    for (int i = 0; i < polygon.Count; i++)
                        triangles.AddRange(new[] { centre, polygon[i], polygon[(i + 1) % polygon.Count] });
                }
            // Downward skirts hide small GPU terrain-LOD differences beyond the detailed radius.
            for (int side = 0; side < 4; side++)
            {
                int previousTop = -1, previousBottom = -1;
                for (int i = 0; i <= end; i++)
                {
                    float x = side == 0 ? 0 : side == 1 ? end : i;
                    float z = side == 2 ? 0 : side == 3 ? end : i;
                    int top = Add(x, z), bottom = vertices.Count;
                    vertices.Add(vertices[top] - Vector3.up * skirtDepth); normals.Add(normals[top]); uv.Add(uv[top]);
                    if (i > 0)
                    {
                        if (side == 0 || side == 3) triangles.AddRange(new[] { previousTop, top, previousBottom, top, bottom, previousBottom });
                        else triangles.AddRange(new[] { previousTop, previousBottom, top, top, previousBottom, bottom });
                    }
                    previousTop = top; previousBottom = bottom;
                }
            }
            var mesh = new Mesh { name = data.name + "_Distant", indexFormat = vertices.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(vertices); mesh.SetNormals(normals); mesh.SetUVs(0, uv); mesh.SetTriangles(triangles, 0); mesh.RecalculateBounds();
            return mesh;
        }
    }
}
