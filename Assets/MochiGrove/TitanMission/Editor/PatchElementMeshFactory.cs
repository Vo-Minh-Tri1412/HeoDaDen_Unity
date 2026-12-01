using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace MochiGrove.TitanMission.Editor
{
    /// <summary>Generates and persists lightweight procedural 3D meshes adapted from Patch elements/abilities into AssetDatabase.</summary>
    public static class PatchElementMeshFactory
    {
        private const string MeshDir = "Assets/ThirdParty/Patch/PatchEffects/Meshes";

        public static Mesh EnsureIceShardMesh() => SaveMesh("PatchIceShardMesh", BuildIceShardMesh);
        public static Mesh EnsureIceSpikeClusterMesh() => SaveMesh("PatchIceSpikeClusterMesh", BuildIceSpikeClusterMesh);
        public static Mesh EnsureEarthBoulderMesh() => SaveMesh("PatchEarthBoulderMesh", BuildEarthBoulderMesh);
        public static Mesh EnsureEarthSpikeClusterMesh() => SaveMesh("PatchEarthSpikeClusterMesh", BuildEarthSpikeClusterMesh);
        public static Mesh EnsureWaterCrownMesh() => SaveMesh("PatchWaterCrownMesh", BuildWaterCrownMesh);
        public static Mesh EnsureWindBladeMesh() => SaveMesh("PatchWindBladeMesh", BuildWindBladeMesh);
        public static Mesh EnsureWindHelixMesh() => SaveMesh("PatchWindHelixMesh", BuildWindHelixMesh);
        public static Mesh EnsureVoidTendrilsMesh() => SaveMesh("PatchVoidTendrilsMesh", BuildVoidTendrilsMesh);
        public static Mesh EnsureShockwaveRingMesh() => SaveMesh("PatchShockwaveRingMesh", BuildShockwaveRingMesh);
        public static Mesh EnsureTreeBillboardMesh() => SaveMesh("PatchTreeBillboardLOD1Mesh", BuildTreeBillboardMesh);

        private static Mesh SaveMesh(string name, Func<Mesh> builder)
        {
            if (!AssetDatabase.IsValidFolder(MeshDir))
                AssetDatabase.CreateFolder("Assets/ThirdParty/Patch/PatchEffects", "Meshes");
            string path = MeshDir + "/" + name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            var built = builder();
            built.name = name;
            if (existing)
            {
                EditorUtility.CopySerialized(built, existing);
                UnityEngine.Object.DestroyImmediate(built);
                EditorUtility.SetDirty(existing);
                return existing;
            }
            AssetDatabase.CreateAsset(built, path);
            return built;
        }

        private static Mesh BuildIceShardMesh()
        {
            var verts = new List<Vector3>();
            var cols = new List<Color>();
            var tris = new List<int>();

            // Sleek elongated faceted crystal spear along +Z with three tight streamlined side fins.
            AddHexCrystal(verts, cols, tris, Vector3.zero, Vector3.forward, 0.16f, 0.62f, 0.42f, 0.24f, 0.1f);
            for (int i = 0; i < 3; i++)
            {
                float az = i * (Mathf.PI * 2f / 3f) + 0.35f;
                Vector3 axis = new Vector3(Mathf.Cos(az) * 0.28f, Mathf.Sin(az) * 0.28f, 0.92f).normalized;
                Vector3 basePos = new Vector3(Mathf.Cos(az) * 0.10f, Mathf.Sin(az) * 0.10f, -0.18f);
                AddHexCrystal(verts, cols, tris, basePos, axis, 0.075f, 0.28f, 0.20f, 0.10f, 0.25f);
            }

            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetColors(cols);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildIceSpikeClusterMesh()
        {
            var verts = new List<Vector3>();
            var cols = new List<Color>();
            var tris = new List<int>();
            var rng = new System.Random(20491);

            // Tall angled hero spire in center
            AddHexCrystal(verts, cols, tris, new Vector3(0f, -0.15f, 0f), new Vector3(0.08f, 0.99f, 0.06f).normalized, 0.24f, 1.85f, 0.58f, 0.20f, 0f);

            // 6 radial outward-tilted main spikes
            for (int i = 0; i < 6; i++)
            {
                float az = (i / 6f) * Mathf.PI * 2f + ((float)rng.NextDouble() - 0.5f) * 0.16f;
                float ringR = 0.55f + (float)rng.NextDouble() * 0.25f;
                float tilt = 0.34f + (float)rng.NextDouble() * 0.18f;
                Vector3 basePos = new Vector3(Mathf.Cos(az) * ringR, -0.18f, Mathf.Sin(az) * ringR);
                Vector3 axis = new Vector3(Mathf.Cos(az) * Mathf.Sin(tilt), Mathf.Cos(tilt), Mathf.Sin(az) * Mathf.Sin(tilt)).normalized;
                float len = 1.15f + (float)rng.NextDouble() * 0.55f;
                float w = 0.16f + (float)rng.NextDouble() * 0.06f;
                AddHexCrystal(verts, cols, tris, basePos, axis, w, len, w * 1.55f, 0.15f, 0.1f);
            }

            // 6 low frost base crystals
            for (int i = 0; i < 6; i++)
            {
                float az = ((i + 0.5f) / 6f) * Mathf.PI * 2f;
                float ringR = 0.85f + (float)rng.NextDouble() * 0.30f;
                float tilt = 0.56f + (float)rng.NextDouble() * 0.18f;
                Vector3 basePos = new Vector3(Mathf.Cos(az) * ringR, -0.20f, Mathf.Sin(az) * ringR);
                Vector3 axis = new Vector3(Mathf.Cos(az) * Mathf.Sin(tilt), Mathf.Cos(tilt), Mathf.Sin(az) * Mathf.Sin(tilt)).normalized;
                AddHexCrystal(verts, cols, tris, basePos, axis, 0.12f, 0.58f, 0.28f, 0.12f, 0.25f);
            }

            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetColors(cols);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void AddHexCrystal(List<Vector3> verts, List<Color> cols, List<int> tris,
            Vector3 origin, Vector3 axis, float apothem, float prismLen, float tipLen, float tailLen, float seedCol)
        {
            Vector3 refVec = Mathf.Abs(axis.y) > 0.9f ? Vector3.right : Vector3.up;
            Vector3 tangent = Vector3.Cross(axis, refVec).normalized;
            Vector3 bitan = Vector3.Cross(axis, tangent).normalized;
            float r = apothem / Mathf.Cos(Mathf.PI / 6f);
            Vector3[] lo = new Vector3[6];
            Vector3[] hi = new Vector3[6];
            for (int k = 0; k < 6; k++)
            {
                float a = (k - 0.5f) * Mathf.PI / 3f;
                Vector3 rad = (tangent * Mathf.Cos(a) + bitan * Mathf.Sin(a)) * r;
                lo[k] = origin - axis * tailLen + rad * 1.08f;
                hi[k] = origin + axis * prismLen + rad * 0.86f;
            }
            Vector3 apex = origin + axis * (prismLen + tipLen);
            Vector3 baseCap = origin - axis * (tailLen + tipLen * 0.45f);

            void PushTri(Vector3 a, Vector3 b, Vector3 c, Vector3 outwardHint, float rA, float rB, float rC)
            {
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), outwardHint) < 0f)
                {
                    (b, c) = (c, b);
                    (rB, rC) = (rC, rB);
                }
                int idx = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c);
                cols.Add(new Color(rA, 1f, seedCol, 1f));
                cols.Add(new Color(rB, 1f, seedCol, 1f));
                cols.Add(new Color(rC, 0f, seedCol, 1f));
                tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 2);
            }

            for (int k = 0; k < 6; k++)
            {
                int next = (k + 1) % 6;
                Vector3 midDir = ((lo[k] + lo[next]) * 0.5f - (origin - axis * tailLen)).normalized;
                Vector3 tipOut = (midDir * 0.75f + axis * 0.65f).normalized;
                Vector3 baseOut = (midDir * 0.75f - axis * 0.65f).normalized;
                PushTri(lo[k], hi[k], hi[next], midDir, 0.1f, 0.7f, 0.7f);
                PushTri(lo[k], hi[next], lo[next], midDir, 0.1f, 0.7f, 0.1f);
                PushTri(hi[k], apex, hi[next], tipOut, 0.7f, 1.0f, 0.7f);
                PushTri(lo[next], baseCap, lo[k], baseOut, 0.1f, 0.0f, 0.1f);
            }
        }

        private static Mesh BuildEarthBoulderMesh()
        {
            var src = Resources.GetBuiltinResource<Mesh>("Sphere.fbx") ?? BuildIcosahedron(2);
            var rawVerts = src.vertices;
            var rawTris = src.triangles;
            var rng = new System.Random(7919);

            Vector3[] planes = new Vector3[7];
            float[] offsets = new float[7];
            for (int i = 0; i < 7; i++)
            {
                planes[i] = new Vector3((float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() - 0.5f).normalized;
                offsets[i] = 0.68f + (float)rng.NextDouble() * 0.18f;
            }
            Vector3[] plates = new Vector3[14];
            for (int i = 0; i < plates.Length; i++)
                plates[i] = new Vector3((float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() - 0.5f).normalized;

            var verts = new Vector3[rawVerts.Length];
            var cols = new Color[rawVerts.Length];
            for (int i = 0; i < rawVerts.Length; i++)
            {
                Vector3 n = rawVerts[i].normalized;
                float r = 0.44f + 0.08f * Mathf.Sin(n.x * 3.1f + 1.2f) * Mathf.Cos(n.z * 2.7f);
                for (int k = 0; k < 7; k++)
                {
                    float d = Vector3.Dot(n, planes[k]);
                    if (d > 0.08f) r = Mathf.Min(r, offsets[k] * 0.48f / d);
                }
                float env = r;
                float f1 = 9f, f2 = 9f;
                for (int k = 0; k < plates.Length; k++)
                {
                    float d = (n - plates[k]).sqrMagnitude;
                    if (d < f1) { f2 = f1; f1 = d; }
                    else if (d < f2) f2 = d;
                }
                float seam = 1f - Mathf.SmoothStep(0.02f, 0.14f, Mathf.Sqrt(f2) - Mathf.Sqrt(f1));
                r -= 0.04f * seam * seam;
                float ridge = 1f - Mathf.Abs(Mathf.Sin(n.x * 6.5f + n.y * 5.2f) * Mathf.Cos(n.z * 7.1f));
                r += 0.03f * ridge;
                verts[i] = new Vector3(n.x * r, n.y * r * 0.84f, n.z * r * 0.92f);
                float ao = 1f - 0.65f * Mathf.SmoothStep(0.01f, 0.08f, env - r);
                cols[i] = new Color(seam, ao, 0f, 1f);
            }

            var mesh = new Mesh { vertices = verts, triangles = rawTris, colors = cols };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            if (src.name != "Sphere") UnityEngine.Object.DestroyImmediate(src);
            return mesh;
        }

        private static Mesh BuildIcosahedron(int subdivisions)
        {
            float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
            var verts = new List<Vector3>
            {
                new Vector3(-1, t, 0).normalized, new Vector3(1, t, 0).normalized, new Vector3(-1, -t, 0).normalized, new Vector3(1, -t, 0).normalized,
                new Vector3(0, -1, t).normalized, new Vector3(0, 1, t).normalized, new Vector3(0, -1, -t).normalized, new Vector3(0, 1, -t).normalized,
                new Vector3(t, 0, -1).normalized, new Vector3(t, 0, 1).normalized, new Vector3(-t, 0, -1).normalized, new Vector3(-t, 0, 1).normalized
            };
            var tris = new List<int>
            {
                0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11,
                1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9,
                4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1
            };
            var cache = new Dictionary<long, int>();
            int Mid(int a, int b)
            {
                long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                if (cache.TryGetValue(key, out int m)) return m;
                m = verts.Count;
                verts.Add(((verts[a] + verts[b]) * 0.5f).normalized);
                cache[key] = m;
                return m;
            }
            for (int s = 0; s < subdivisions; s++)
            {
                var next = new List<int>(tris.Count * 4);
                for (int i = 0; i < tris.Count; i += 3)
                {
                    int a = tris[i], b = tris[i + 1], c = tris[i + 2];
                    int ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
                    next.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
                }
                tris = next;
            }
            return new Mesh { vertices = verts.ToArray(), triangles = tris.ToArray() };
        }

        private static Mesh BuildEarthSpikeClusterMesh()
        {
            var verts = new List<Vector3>();
            var cols = new List<Color>();
            var tris = new List<int>();
            var rng = new System.Random(13371);

            for (int s = 0; s < 7; s++)
            {
                float ringA = (s / 7f) * Mathf.PI * 2f + (float)rng.NextDouble() * 0.25f;
                float ringR = s == 0 ? 0.1f : 0.72f + (float)rng.NextDouble() * 0.55f;
                float tilt = s == 0 ? 0.08f : 0.22f + (float)rng.NextDouble() * 0.26f;
                Vector3 axis = new Vector3(Mathf.Cos(ringA) * Mathf.Sin(tilt), Mathf.Cos(tilt), Mathf.Sin(ringA) * Mathf.Sin(tilt)).normalized;
                Vector3 origin = new Vector3(Mathf.Cos(ringA) * ringR, -0.25f, Mathf.Sin(ringA) * ringR);
                Vector3 tan = Vector3.Cross(axis, Vector3.forward).normalized;
                Vector3 bit = Vector3.Cross(axis, tan).normalized;

                int sides = 7;
                int layers = 6;
                float height = s == 0 ? 2.25f : 1.35f + (float)rng.NextDouble() * 0.75f;
                float baseR = s == 0 ? 0.52f : 0.34f + (float)rng.NextDouble() * 0.14f;
                float[] facetBulge = new float[sides];
                for (int k = 0; k < sides; k++) facetBulge[k] = 0.84f + (float)rng.NextDouble() * 0.32f;

                var rings = new Vector3[layers][];
                for (int l = 0; l < layers; l++)
                {
                    float fy = (float)l / (layers - 1);
                    float y = fy * height;
                    float rad = baseR * Mathf.Lerp(1.1f, 0.22f, Mathf.Pow(fy, 0.85f));
                    rings[l] = new Vector3[sides];
                    for (int k = 0; k < sides; k++)
                    {
                        float a = (k / (float)sides) * Mathf.PI * 2f + fy * 0.2f;
                        Vector3 radial = (tan * Mathf.Cos(a) + bit * Mathf.Sin(a)) * (rad * facetBulge[k]);
                        rings[l][k] = origin + axis * y + radial;
                    }
                }
                Vector3 apex = origin + axis * (height + 0.26f) + tan * (((float)rng.NextDouble() - 0.5f) * 0.12f);

                void PushTri(Vector3 a, Vector3 b, Vector3 c, float sA, float sB, float sC, float ao)
                {
                    int idx = verts.Count;
                    verts.Add(a); verts.Add(b); verts.Add(c);
                    cols.Add(new Color(sA, ao, 0f, 1f));
                    cols.Add(new Color(sB, ao, 0f, 1f));
                    cols.Add(new Color(sC, ao, 0f, 1f));
                    tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 2);
                }

                for (int l = 0; l < layers - 1; l++)
                {
                    float seam = l == 0 ? 0.9f : (l % 2 == 0 ? 0.75f : 0.25f);
                    float ao = Mathf.Lerp(0.45f, 1.0f, (float)l / layers);
                    for (int k = 0; k < sides; k++)
                    {
                        int n = (k + 1) % sides;
                        PushTri(rings[l][k], rings[l + 1][n], rings[l + 1][k], seam, seam * 0.7f, seam * 0.7f, ao);
                        PushTri(rings[l][k], rings[l][n], rings[l + 1][n], seam, seam, seam * 0.7f, ao);
                    }
                }
                for (int k = 0; k < sides; k++)
                {
                    int n = (k + 1) % sides;
                    PushTri(rings[layers - 1][k], rings[layers - 1][n], apex, 0.45f, 0.45f, 0.15f, 1f);
                }
            }

            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetColors(cols);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildWaterCrownMesh()
        {
            const int segs = 36;
            const int stacks = 7;
            var verts = new Vector3[(segs + 1) * (stacks + 1)];
            var uvs = new Vector2[verts.Length];
            var tris = new List<int>(segs * stacks * 6);

            for (int y = 0; y <= stacks; y++)
            {
                float v = (float)y / stacks;
                for (int x = 0; x <= segs; x++)
                {
                    float u = (float)x / segs;
                    float ang = u * Mathf.PI * 2f;
                    float spike = 0.5f + 0.5f * Mathf.Sin(ang * 10f);
                    float crest = 1f + 0.42f * Mathf.Pow(spike, 2.0f) * v;
                    float r = Mathf.Lerp(0.42f, 1.38f, Mathf.Pow(v, 0.72f));
                    float h = v * 1.15f * crest;
                    int idx = y * (segs + 1) + x;
                    verts[idx] = new Vector3(Mathf.Cos(ang) * r, h, Mathf.Sin(ang) * r);
                    uvs[idx] = new Vector2(u * 4f, v);
                }
            }
            for (int y = 0; y < stacks; y++)
            for (int x = 0; x < segs; x++)
            {
                int a = y * (segs + 1) + x;
                int b = a + 1;
                int c = a + segs + 1;
                int d = c + 1;
                tris.Add(a); tris.Add(c); tris.Add(b);
                tris.Add(b); tris.Add(c); tris.Add(d);
            }
            var mesh = new Mesh { vertices = verts, uv = uvs, triangles = tris.ToArray() };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildWindBladeMesh()
        {
            const int segs = 28;
            var verts = new Vector3[(segs + 1) * 2];
            var uvs = new Vector2[verts.Length];
            var tris = new int[segs * 6];
            float halfArc = 1.05f;
            float radius = 0.92f;
            for (int i = 0; i <= segs; i++)
            {
                float u = (float)i / segs;
                float th = (u * 2f - 1f) * halfArc;
                float width = 0.34f * Mathf.Pow(Mathf.Max(Mathf.Cos(th / halfArc * Mathf.PI * 0.5f), 0f), 0.7f);
                Vector3 center = new Vector3(Mathf.Sin(th) * radius, 0f, (Mathf.Cos(th) - 1f) * radius * 0.9f + 0.25f);
                Vector3 normalXZ = new Vector3(Mathf.Sin(th), 0f, Mathf.Cos(th)).normalized;
                verts[i * 2] = center - normalXZ * width + Vector3.down * 0.03f;
                verts[i * 2 + 1] = center + normalXZ * width + Vector3.up * 0.03f;
                uvs[i * 2] = new Vector2(u, 0f);
                uvs[i * 2 + 1] = new Vector2(u, 1f);
                if (i < segs)
                {
                    int a = i * 2, b = i * 6;
                    tris[b] = a; tris[b + 1] = a + 2; tris[b + 2] = a + 1;
                    tris[b + 3] = a + 1; tris[b + 4] = a + 2; tris[b + 5] = a + 3;
                }
            }
            var mesh = new Mesh { vertices = verts, uv = uvs, triangles = tris };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildWindHelixMesh()
        {
            const int ribbons = 3;
            const int segs = 40;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            for (int rIdx = 0; rIdx < ribbons; rIdx++)
            {
                int vBase = verts.Count;
                float phase = rIdx * Mathf.PI * 2f / ribbons;
                for (int i = 0; i <= segs; i++)
                {
                    float t = (float)i / segs;
                    float rad = Mathf.Lerp(0.45f, 1.85f, Mathf.Pow(t, 1.35f));
                    float ang = phase + t * 2.2f * Mathf.PI * 2f;
                    float y = t * 3.4f;
                    Vector3 center = new Vector3(Mathf.Cos(ang) * rad, y, Mathf.Sin(ang) * rad);
                    float halfW = Mathf.Sin(t * Mathf.PI) * 0.24f + 0.04f;
                    Vector3 upTilt = (Vector3.up * 0.85f + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * 0.35f).normalized * halfW;
                    verts.Add(center - upTilt);
                    verts.Add(center + upTilt);
                    uvs.Add(new Vector2(t, 0f));
                    uvs.Add(new Vector2(t, 1f));
                }
                for (int i = 0; i < segs; i++)
                {
                    int a = vBase + i * 2;
                    tris.Add(a); tris.Add(a + 2); tris.Add(a + 1);
                    tris.Add(a + 1); tris.Add(a + 2); tris.Add(a + 3);
                }
            }
            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildVoidTendrilsMesh()
        {
            const int tendrils = 6;
            const int segs = 20;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            for (int k = 0; k < tendrils; k++)
            {
                int vBase = verts.Count;
                float baseAng = k * Mathf.PI * 2f / tendrils;
                for (int i = 0; i <= segs; i++)
                {
                    float t = (float)i / segs;
                    float curAng = baseAng + Mathf.Sin(t * 4.5f + k * 1.7f) * 0.48f;
                    float dist = Mathf.Lerp(0.28f, 2.2f, t);
                    float y = Mathf.Sin(t * Mathf.PI) * 0.75f + t * 0.45f;
                    Vector3 p = new Vector3(Mathf.Cos(curAng) * dist, y, Mathf.Sin(curAng) * dist);
                    float halfW = (1f - t) * 0.16f * Mathf.SmoothStep(0f, 0.15f, t);
                    Vector3 side = new Vector3(-Mathf.Sin(curAng), 0.35f, Mathf.Cos(curAng)).normalized * halfW;
                    verts.Add(p - side);
                    verts.Add(p + side);
                    uvs.Add(new Vector2(t, 0f));
                    uvs.Add(new Vector2(t, 1f));
                }
                for (int i = 0; i < segs; i++)
                {
                    int a = vBase + i * 2;
                    tris.Add(a); tris.Add(a + 2); tris.Add(a + 1);
                    tris.Add(a + 1); tris.Add(a + 2); tris.Add(a + 3);
                }
            }
            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildShockwaveRingMesh()
        {
            const int segs = 48;
            var verts = new Vector3[(segs + 1) * 2];
            var uvs = new Vector2[verts.Length];
            var tris = new int[segs * 6];
            for (int i = 0; i <= segs; i++)
            {
                float u = (float)i / segs;
                float a = u * Mathf.PI * 2f;
                float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                verts[i * 2] = new Vector3(ca * 0.46f, 0f, sa * 0.46f);
                verts[i * 2 + 1] = new Vector3(ca * 1.0f, 0f, sa * 1.0f);
                uvs[i * 2] = new Vector2(u, 0f);
                uvs[i * 2 + 1] = new Vector2(u, 1f);
                if (i < segs)
                {
                    int b = i * 2, tIdx = i * 6;
                    tris[tIdx] = b; tris[tIdx + 1] = b + 2; tris[tIdx + 2] = b + 1;
                    tris[tIdx + 3] = b + 1; tris[tIdx + 4] = b + 2; tris[tIdx + 5] = b + 3;
                }
            }
            var mesh = new Mesh { vertices = verts, uv = uvs, triangles = tris };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildTreeBillboardMesh()
        {
            var verts = new List<Vector3>(16);
            var uvs = new List<Vector2>(16);
            var trunkTris = new List<int>(12);
            var canopyTris = new List<int>(12);

            void AddCrossedQuads(float halfW, float yMin, float yMax, List<int> triTarget)
            {
                for (int q = 0; q < 2; q++)
                {
                    int b = verts.Count;
                    Vector3 right = q == 0 ? Vector3.right : Vector3.forward;
                    verts.Add(-right * halfW + Vector3.up * yMin);
                    verts.Add(right * halfW + Vector3.up * yMin);
                    verts.Add(right * halfW + Vector3.up * yMax);
                    verts.Add(-right * halfW + Vector3.up * yMax);
                    uvs.Add(new Vector2(0f, 0f));
                    uvs.Add(new Vector2(1f, 0f));
                    uvs.Add(new Vector2(1f, 1f));
                    uvs.Add(new Vector2(0f, 1f));
                    triTarget.Add(b); triTarget.Add(b + 2); triTarget.Add(b + 1);
                    triTarget.Add(b); triTarget.Add(b + 3); triTarget.Add(b + 2);
                }
            }

            AddCrossedQuads(0.28f, -0.35f, 3.2f, trunkTris);
            AddCrossedQuads(2.25f, 2.3f, 6.6f, canopyTris);

            var mesh = new Mesh { subMeshCount = 2 };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(trunkTris, 0);
            mesh.SetTriangles(canopyTris, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
