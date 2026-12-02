using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MochiGrove.World.Editor.Ecosystem
{
    /// <summary>
    /// Generates large faceted landforms that break up flat ground: glacial ice (spire clusters, seracs, pressure
    /// ridges, ice boulders) and bedrock (pinnacles, stacked tors, fins). Each form is a single flat-shaded mesh built
    /// from tapered prisms, saved as a prefab under <see cref="Root"/>. Generation is seeded, so the set is reproducible;
    /// prefabs that already exist are kept so materials or meshes edited by hand are not overwritten.
    /// </summary>
    public static class LandformGenerator
    {
        public const string Root = "Assets/MochiGrove/World/Generated/Ecosystem/Landforms";
        private const string RockAlbedo = "Assets/ThirdParty/RealisticEnvironment/dark_rock_02/dark_rock_02_diff_2k.jpg";
        private const string RockNormal = "Assets/ThirdParty/RealisticEnvironment/dark_rock_02/dark_rock_02_nor_gl_2k.png";

        public enum Kind { IceSpires, IceSerac, IceRidge, IceBoulder, RockPinnacle, RockTor, RockFin }

        /// <summary>Prefab paths for a kind, creating any missing variants.</summary>
        public static List<string> Ensure(Kind kind, int variants)
        {
            WorldAssetFiles.EnsureFolder(Root);
            var paths = new List<string>();
            for (int i = 0; i < variants; i++)
            {
                string path = $"{Root}/{kind}_{i:D2}.prefab";
                if (!AssetDatabase.LoadAssetAtPath<GameObject>(path)) Build(kind, i, path);
                paths.Add(path);
            }
            return paths;
        }

        private static void Build(Kind kind, int index, string path)
        {
            var random = new System.Random(unchecked((int)kind * 7919 + index * 104729 + 17));
            var builder = new MeshBuilder();
            bool ice = kind <= Kind.IceBoulder;
            switch (kind)
            {
                case Kind.IceSpires:
                {
                    int count = random.Next(4, 8);
                    for (int i = 0; i < count; i++)
                    {
                        float height = Range(random, 6f, 22f) * (i == 0 ? 1.2f : 1f);
                        var offset = Circle(random, i == 0 ? 0f : Range(random, 2f, 6f));
                        builder.Prism(random, new Vector3(offset.x, 0, offset.y), Range(random, 1.4f, 3.6f), height,
                            random.Next(5, 8), taper: Range(random, 0.05f, 0.35f), tilt: Range(random, 4f, 24f), spire: true);
                    }
                    break;
                }
                case Kind.IceSerac:
                {
                    int count = random.Next(1, 4);
                    for (int i = 0; i < count; i++)
                    {
                        var offset = Circle(random, i == 0 ? 0f : Range(random, 4f, 8f));
                        builder.Prism(random, new Vector3(offset.x, 0, offset.y), Range(random, 4f, 8f), Range(random, 6f, 13f),
                            random.Next(4, 7), taper: Range(random, 0.6f, 0.9f), tilt: Range(random, 2f, 12f), spire: false);
                    }
                    break;
                }
                case Kind.IceRidge:
                {
                    int count = random.Next(6, 12);
                    float x = 0;
                    for (int i = 0; i < count; i++)
                    {
                        x += Range(random, 2.2f, 4f);
                        builder.Prism(random, new Vector3(x, 0, Range(random, -1.5f, 1.5f)), Range(random, 2.5f, 4.5f), Range(random, 3.5f, 9f),
                            random.Next(4, 6), taper: Range(random, 0.4f, 0.8f), tilt: Range(random, 25f, 55f) * (random.Next(2) * 2 - 1),
                            spire: false, squash: 0.35f, tiltAxis: Vector3.right);
                    }
                    break;
                }
                case Kind.IceBoulder:
                    builder.Prism(random, Vector3.zero, Range(random, 3f, 5f), Range(random, 2f, 4.5f), random.Next(5, 8),
                        taper: Range(random, 0.5f, 0.8f), tilt: Range(random, 5f, 20f), spire: false);
                    break;
                case Kind.RockPinnacle:
                {
                    builder.Prism(random, Vector3.zero, Range(random, 2.5f, 4.5f), Range(random, 9f, 20f), random.Next(6, 9),
                        taper: Range(random, 0.25f, 0.5f), tilt: Range(random, 0f, 8f), spire: false, jag: 0.35f);
                    int extra = random.Next(1, 4);
                    for (int i = 0; i < extra; i++)
                    {
                        var offset = Circle(random, Range(random, 3f, 6f));
                        builder.Prism(random, new Vector3(offset.x, 0, offset.y), Range(random, 1.5f, 3f), Range(random, 4f, 10f),
                            random.Next(5, 8), taper: Range(random, 0.3f, 0.6f), tilt: Range(random, 3f, 14f), spire: false, jag: 0.35f);
                    }
                    break;
                }
                case Kind.RockTor:
                {
                    // Granite tor: stacked, weathered blocks shrinking upward.
                    float y = 0, radius = Range(random, 4f, 6.5f);
                    int levels = random.Next(3, 6);
                    for (int i = 0; i < levels; i++)
                    {
                        float h = Range(random, 1.8f, 3.6f);
                        var offset = Circle(random, Range(random, 0f, radius * 0.25f));
                        builder.Prism(random, new Vector3(offset.x, y - 0.25f, offset.y), radius, h + 0.25f, random.Next(5, 8),
                            taper: Range(random, 0.75f, 0.95f), tilt: Range(random, 0f, 6f), spire: false, jag: 0.25f);
                        y += h;
                        radius *= Range(random, 0.6f, 0.85f);
                    }
                    break;
                }
                case Kind.RockFin:
                    builder.Prism(random, Vector3.zero, Range(random, 5f, 9f), Range(random, 7f, 16f), random.Next(5, 7),
                        taper: Range(random, 0.3f, 0.6f), tilt: Range(random, 5f, 18f), spire: false, squash: 0.3f, jag: 0.4f,
                        tiltAxis: Vector3.right);
                    break;
            }

            var mesh = builder.ToMesh($"{kind}_{index:D2}");
            string meshPath = path.Replace(".prefab", "_mesh.asset");
            AssetDatabase.CreateAsset(mesh, meshPath);
            var root = new GameObject(Path.GetFileNameWithoutExtension(path));
            try
            {
                root.AddComponent<MeshFilter>().sharedMesh = mesh;
                root.AddComponent<MeshRenderer>().sharedMaterial = ice ? IceMaterial() : RockMaterial();
                root.AddComponent<MeshCollider>().sharedMesh = mesh;
                PrefabUtility.SaveAsPrefabAsset(root, path, out bool success);
                if (!success) throw new IOException("Could not save landform " + path);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static Material IceMaterial()
        {
            string path = Root + "/Ice.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material) return material;
            material = new Material(Shader.Find("MochiGrove/Ice") ?? throw new InvalidOperationException("Ice shader not found."))
                { enableInstancing = true };
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static Material RockMaterial()
        {
            string path = Root + "/Rock.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material) return material;
            material = new Material(Shader.Find("MochiGrove/SnowLit") ?? throw new InvalidOperationException("SnowLit shader not found."))
                { enableInstancing = true };
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(RockAlbedo));
            material.SetColor("_BaseColor", new Color(0.82f, 0.8f, 0.78f));
            material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(RockNormal));
            material.SetFloat("_BumpScale", 1f);
            material.SetFloat("_SnowAmount", 0f);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static float Range(System.Random random, float min, float max) => min + (float)random.NextDouble() * (max - min);

        private static Vector2 Circle(System.Random random, float radius)
        {
            float angle = (float)random.NextDouble() * Mathf.PI * 2f;
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
        }

        /// <summary>Flat-shaded faceted mesh made of tapered prisms, with box-projected UVs (4 m per tile).</summary>
        private sealed class MeshBuilder
        {
            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<Vector2> uvs = new List<Vector2>();
            private readonly List<int> triangles = new List<int>();
            private Vector3 inside;

            public void Prism(System.Random random, Vector3 basePosition, float radius, float height, int sides,
                float taper, float tilt, bool spire, float squash = 1f, float jag = 0.15f, Vector3? tiltAxis = null)
            {
                float yaw = Range(random, 0f, 360f);
                var rotation = Quaternion.AngleAxis(yaw, Vector3.up) *
                               Quaternion.AngleAxis(tilt, tiltAxis ?? new Vector3(Range(random, -1f, 1f), 0, Range(random, -1f, 1f)).normalized);
                var radii = new float[sides];
                var angles = new float[sides];
                for (int i = 0; i < sides; i++)
                {
                    radii[i] = radius * Range(random, 1f - jag, 1f + jag * 0.5f);
                    angles[i] = (i + Range(random, -0.25f, 0.25f)) / sides * Mathf.PI * 2f;
                }
                // Rings: buried base, waist, shoulder; top is a point (spire) or a tilted cut face.
                float[] heights = { -0.15f * height, 0.45f * height, 0.82f * height };
                float[] scales = { 1.05f, Range(random, 0.8f, 1f), Mathf.Lerp(taper, 1f, 0.35f) };
                var rings = new Vector3[heights.Length][];
                for (int r = 0; r < heights.Length; r++)
                {
                    rings[r] = new Vector3[sides];
                    var wobble = new Vector2(Range(random, -0.12f, 0.12f), Range(random, -0.12f, 0.12f)) * radius;
                    for (int i = 0; i < sides; i++)
                    {
                        float rr = radii[i] * scales[r] * Range(random, 0.92f, 1.08f);
                        var local = new Vector3(Mathf.Cos(angles[i]) * rr + wobble.x, heights[r], Mathf.Sin(angles[i]) * rr * squash + wobble.y);
                        rings[r][i] = basePosition + rotation * local;
                    }
                }
                inside = basePosition + rotation * new Vector3(0, height * 0.4f, 0);
                for (int r = 0; r < rings.Length - 1; r++)
                    for (int i = 0; i < sides; i++)
                    {
                        int j = (i + 1) % sides;
                        Quad(rings[r][i], rings[r][j], rings[r + 1][j], rings[r + 1][i]);
                    }
                var top = rings[rings.Length - 1];
                if (spire)
                {
                    var apex = basePosition + rotation * new Vector3(Range(random, -0.2f, 0.2f) * radius, height, Range(random, -0.2f, 0.2f) * radius);
                    for (int i = 0; i < sides; i++) Triangle(top[i], top[(i + 1) % sides], apex);
                }
                else
                {
                    // Tilted, slightly ridged cap.
                    var tiltPlane = new Vector2(Range(random, -0.25f, 0.25f), Range(random, -0.25f, 0.25f));
                    var cap = new Vector3[sides];
                    var centre = Vector3.zero;
                    for (int i = 0; i < sides; i++)
                    {
                        var local = Quaternion.Inverse(rotation) * (top[i] - basePosition);
                        local.y = height + local.x * tiltPlane.x + local.z * tiltPlane.y;
                        local.x *= taper / Mathf.Max(scales[2], 0.01f);
                        local.z *= taper / Mathf.Max(scales[2], 0.01f);
                        cap[i] = basePosition + rotation * local;
                        centre += cap[i];
                    }
                    centre /= sides;
                    centre += rotation * Vector3.up * Range(random, 0f, 0.12f) * height;
                    for (int i = 0; i < sides; i++)
                    {
                        int j = (i + 1) % sides;
                        Quad(top[i], top[j], cap[j], cap[i]);
                        Triangle(cap[i], cap[j], centre);
                    }
                }
            }

            private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                Triangle(a, b, c);
                Triangle(a, c, d);
            }

            private void Triangle(Vector3 a, Vector3 b, Vector3 c)
            {
                // Faces point away from a point inside the current prism (all prisms are roughly convex).
                var normal = Vector3.Cross(b - a, c - a);
                if (normal.sqrMagnitude < 1e-8f) return;
                if (Vector3.Dot(normal, (a + b + c) / 3f - inside) < 0) (b, c) = (c, b);
                normal = Vector3.Cross(b - a, c - a).normalized;
                int start = vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c);
                uvs.Add(BoxUv(a, normal)); uvs.Add(BoxUv(b, normal)); uvs.Add(BoxUv(c, normal));
                triangles.Add(start); triangles.Add(start + 1); triangles.Add(start + 2);
            }

            private static Vector2 BoxUv(Vector3 v, Vector3 n)
            {
                var a = new Vector3(Mathf.Abs(n.x), Mathf.Abs(n.y), Mathf.Abs(n.z));
                var uv = a.y >= a.x && a.y >= a.z ? new Vector2(v.x, v.z) : a.x >= a.z ? new Vector2(v.z, v.y) : new Vector2(v.x, v.y);
                return uv / 4f;
            }

            public Mesh ToMesh(string name)
            {
                var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                mesh.SetVertices(vertices);
                mesh.SetUVs(0, uvs);
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
