using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using MochiGrove.Gameplay.Runtime.WorldObjects;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace MochiGrove.TitanMission.Editor
{
    /// <summary>
    /// Generates clean, color-coded geometric placeholder meshes and prefabs for Infinigen ecological slots
    /// that do not yet have dedicated art assets (CliffLedge, Monocot, BroadleafHerb, Pinecone, Pebbles, Litter).
    /// </summary>
    public static class InfinigenPlaceholderFactory
    {
        private const string MeshDir = "Assets/ThirdParty/InfinigenDistribution/Meshes";
        private const string MatDir = "Assets/ThirdParty/InfinigenDistribution/Materials";

        public static Mesh EnsurePebbleMesh() => SaveMesh("ProxyPebbleMesh", BuildPebbleMesh);
        public static Mesh EnsureGroundLeafMesh() => SaveMesh("ProxyGroundLeafMesh", BuildGroundLeafMesh);
        public static Mesh EnsureGroundTwigMesh() => SaveMesh("ProxyGroundTwigMesh", BuildGroundTwigMesh);
        public static Mesh EnsurePineNeedleMesh() => SaveMesh("ProxyPineNeedleMesh", BuildPineNeedleMesh);

        public static void EnsureAllPlaceholderPrefabs(string worldObjectsFolder)
        {
            if (!AssetDatabase.IsValidFolder("Assets/ThirdParty/InfinigenDistribution"))
                AssetDatabase.CreateFolder("Assets/ThirdParty", "InfinigenDistribution");
            EnsureMeshFolder();
            EnsureMatFolder();

            SaveProxyPrefab(worldObjectsFolder, "InfinigenProxy_CliffLedge",
                SaveMesh("ProxyCliffLedgeMesh", BuildCliffLedgeMesh),
                EnsureLitMat("ProxyCliffLedgeMat", new Color(0.42f, 0.44f, 0.47f, 1f), 0.10f),
                layer: 0, isTrigger: false, shadow: ShadowCastingMode.On, sinkY: -0.65f,
                colliderScale: new Vector3(0.92f, 0.88f, 0.92f), swayImpulse: 0f, lodCull: 0.002f);

            SaveProxyPrefab(worldObjectsFolder, "InfinigenProxy_Monocot",
                SaveMesh("ProxyMonocotMesh", BuildMonocotMesh),
                EnsureLitMat("ProxyMonocotMat", new Color(0.24f, 0.54f, 0.39f, 1f), 0.14f, doubleSided: true),
                layer: 2, isTrigger: true, shadow: ShadowCastingMode.Off, sinkY: -0.05f,
                colliderScale: Vector3.one * 0.90f, swayImpulse: 3.5f, lodCull: 0.005f);

            SaveProxyPrefab(worldObjectsFolder, "InfinigenProxy_BroadleafHerb",
                SaveMesh("ProxyBroadleafHerbMesh", BuildBroadleafHerbMesh),
                EnsureLitMat("ProxyBroadleafHerbMat", new Color(0.39f, 0.68f, 0.22f, 1f), 0.12f, doubleSided: true),
                layer: 2, isTrigger: true, shadow: ShadowCastingMode.Off, sinkY: -0.04f,
                colliderScale: Vector3.one * 0.90f, swayImpulse: 3.5f, lodCull: 0.006f);

            SaveProxyPrefab(worldObjectsFolder, "InfinigenProxy_Pinecone",
                SaveMesh("ProxyPineconeMesh", BuildPineconeMesh),
                EnsureLitMat("ProxyPineconeMat", new Color(0.55f, 0.31f, 0.17f, 1f), 0.10f),
                layer: 2, isTrigger: true, shadow: ShadowCastingMode.Off, sinkY: -0.02f,
                colliderScale: Vector3.one * 0.90f, swayImpulse: 0f, lodCull: 0.008f);
        }

        private static void SaveProxyPrefab(
            string folder, string name, Mesh mesh, Material mat, int layer, bool isTrigger,
            ShadowCastingMode shadow, float sinkY, Vector3 colliderScale, float swayImpulse, float lodCull)
        {
            var root = new GameObject(name);
            try
            {
                root.layer = layer;
                var art = new GameObject("Presentation").transform;
                art.SetParent(root.transform, false);
                art.localPosition = new Vector3(0f, sinkY, 0f);

                var vis = new GameObject("ProxyMesh");
                vis.layer = layer;
                vis.transform.SetParent(art, false);
                vis.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = vis.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = shadow;

                Bounds b = mesh.bounds;
                var box = root.AddComponent<BoxCollider>();
                box.isTrigger = isTrigger;
                box.size = Vector3.Scale(b.size, colliderScale);
                box.center = b.center + Vector3.up * sinkY;

                if (swayImpulse > 0f)
                {
                    var sway = root.AddComponent<ImpulseSway>();
                    var swaySo = new SerializedObject(sway);
                    swaySo.FindProperty("visual").objectReferenceValue = art;
                    swaySo.FindProperty("impulsePerDegree").floatValue = swayImpulse;
                    swaySo.ApplyModifiedPropertiesWithoutUndo();
                }

                var lod = root.AddComponent<LODGroup>();
                lod.fadeMode = LODFadeMode.None;
                lod.animateCrossFading = false;
                lod.SetLODs(new[] { new LOD(lodCull, new Renderer[] { mr }) });
                lod.RecalculateBounds();

                var ident = root.AddComponent<WorldObjectIdentity>();
                var identSo = new SerializedObject(ident);
                identSo.FindProperty("instanceGuid").stringValue = PlacementGuid("prefab/" + name);
                identSo.ApplyModifiedPropertiesWithoutUndo();

                string prefabPath = folder + "/" + name + ".prefab";
                if (!PrefabUtility.SaveAsPrefabAsset(root, prefabPath))
                    throw new IOException("Could not save placeholder prefab: " + prefabPath);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static string PlacementGuid(string key)
        {
            using var alg = SHA256.Create();
            byte[] hash = alg.ComputeHash(Encoding.UTF8.GetBytes("TheBlue-v004/world-object/" + key));
            return new Guid(hash.AsSpan(0, 16)).ToString("N");
        }

        private static void EnsureMeshFolder()
        {
            if (!AssetDatabase.IsValidFolder(MeshDir))
                AssetDatabase.CreateFolder("Assets/ThirdParty/InfinigenDistribution", "Meshes");
        }

        private static void EnsureMatFolder()
        {
            if (!AssetDatabase.IsValidFolder(MatDir))
                AssetDatabase.CreateFolder("Assets/ThirdParty/InfinigenDistribution", "Materials");
        }

        private static Material EnsureLitMat(string name, Color color, float smoothness, bool doubleSided = false)
        {
            EnsureMatFolder();
            string path = MatDir + "/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader = Shader.Find("Universal Render Pipeline/Lit")
                         ?? throw new InvalidOperationException("Missing URP/Lit shader.");
            if (!mat)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Cull", doubleSided ? 0f : 2f);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Mesh SaveMesh(string name, Func<Mesh> builder)
        {
            EnsureMeshFolder();
            string path = MeshDir + "/" + name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            var built = builder();
            built.name = name;
            if (existing)
            {
                EditorUtility.CopySerialized(built, existing);
                Object.DestroyImmediate(built);
                EditorUtility.SetDirty(existing);
                return existing;
            }
            AssetDatabase.CreateAsset(built, path);
            return built;
        }

        private static Mesh BuildPebbleMesh()
        {
            // Faceted octahedron pebble (~0.18m wide, slightly flattened)
            Vector3[] rawV =
            {
                new Vector3(0f, 0.09f, 0f),
                new Vector3(0.11f, 0.01f, 0f),
                new Vector3(0.02f, 0.02f, 0.09f),
                new Vector3(-0.10f, 0.01f, 0.01f),
                new Vector3(-0.01f, 0.02f, -0.09f),
                new Vector3(0f, -0.04f, 0f)
            };
            int[] rawT =
            {
                0, 2, 1,  0, 3, 2,  0, 4, 3,  0, 1, 4,
                5, 1, 2,  5, 2, 3,  5, 3, 4,  5, 4, 1
            };
            return SplitFacetMesh(rawV, rawT);
        }

        private static Mesh BuildGroundLeafMesh()
        {
            // Flat 6-vert diamond/hex leaf litter pad (~0.26m)
            var verts = new Vector3[]
            {
                new Vector3(0f, 0.015f, 0f),
                new Vector3(0f, 0.025f, 0.14f),
                new Vector3(0.09f, 0.018f, 0.05f),
                new Vector3(0.06f, 0.010f, -0.09f),
                new Vector3(-0.06f, 0.012f, -0.08f),
                new Vector3(-0.09f, 0.020f, 0.04f)
            };
            var tris = new[]
            {
                0, 1, 2,  0, 2, 3,  0, 3, 4,  0, 4, 5,  0, 5, 1,
                0, 2, 1,  0, 3, 2,  0, 4, 3,  0, 5, 4,  0, 1, 5
            };
            var mesh = new Mesh { vertices = verts, triangles = tris };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildGroundTwigMesh()
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();
            AddPrismBar(verts, tris, new Vector3(-0.20f, 0.02f, -0.04f), new Vector3(0.20f, 0.03f, 0.05f), 0.018f);
            AddPrismBar(verts, tris, new Vector3(-0.04f, 0.025f, 0.10f), new Vector3(0.11f, 0.045f, -0.06f), 0.013f);
            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildPineNeedleMesh()
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (int i = 0; i < 3; i++)
            {
                float a = i * (Mathf.PI * 2f / 3f) + 0.25f;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 side = new Vector3(-dir.z, 0f, dir.x) * 0.018f;
                int b = verts.Count;
                verts.Add(dir * -0.14f - side + Vector3.up * 0.015f);
                verts.Add(dir * -0.14f + side + Vector3.up * 0.015f);
                verts.Add(dir * 0.15f + side * 0.35f + Vector3.up * 0.022f);
                verts.Add(dir * 0.15f - side * 0.35f + Vector3.up * 0.022f);
                tris.Add(b); tris.Add(b + 2); tris.Add(b + 1);
                tris.Add(b); tris.Add(b + 3); tris.Add(b + 2);
                tris.Add(b); tris.Add(b + 1); tris.Add(b + 2);
                tris.Add(b); tris.Add(b + 2); tris.Add(b + 3);
            }
            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildCliffLedgeMesh()
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();
            // Stepped stratified cliff slab (~3.4m x 2.3m x 2.1m)
            AddTaperedBlock(verts, tris, Vector3.zero, 3.4f, 1.4f, 2.2f, 0.84f);
            AddTaperedBlock(verts, tris, new Vector3(-0.35f, 1.30f, 0.12f), 2.3f, 1.05f, 1.5f, 0.72f);
            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildMonocotMesh()
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (int i = 0; i < 5; i++)
            {
                float a = i * (Mathf.PI * 2f / 5f);
                Vector3 baseOff = new Vector3(Mathf.Cos(a) * 0.08f, 0f, Mathf.Sin(a) * 0.08f);
                Vector3 side = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)) * 0.045f;
                Vector3 lean = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (0.20f + (i % 2) * 0.10f);
                float h = 0.90f + (i % 3) * 0.16f;
                int b = verts.Count;
                verts.Add(baseOff - side);
                verts.Add(baseOff + side);
                verts.Add(baseOff + lean * 0.45f - side * 0.65f + Vector3.up * (h * 0.55f));
                verts.Add(baseOff + lean * 0.45f + side * 0.65f + Vector3.up * (h * 0.55f));
                verts.Add(baseOff + lean + Vector3.up * h);
                tris.Add(b); tris.Add(b + 1); tris.Add(b + 3);
                tris.Add(b); tris.Add(b + 3); tris.Add(b + 2);
                tris.Add(b + 2); tris.Add(b + 3); tris.Add(b + 4);
            }
            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildBroadleafHerbMesh()
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (int i = 0; i < 6; i++)
            {
                float a = i * (Mathf.PI / 3f);
                Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 side = new Vector3(-dir.z, 0f, dir.x);
                float len = 0.28f + (i % 2) * 0.08f;
                float yBase = 0.04f + (i % 2) * 0.04f;
                int b = verts.Count;
                verts.Add(Vector3.up * yBase);
                verts.Add(dir * (len * 0.45f) - side * 0.09f + Vector3.up * (yBase + 0.10f));
                verts.Add(dir * (len * 0.45f) + side * 0.09f + Vector3.up * (yBase + 0.10f));
                verts.Add(dir * len + Vector3.up * (yBase + 0.06f));
                tris.Add(b); tris.Add(b + 1); tris.Add(b + 3);
                tris.Add(b); tris.Add(b + 3); tris.Add(b + 2);
            }
            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildPineconeMesh()
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();
            const int sides = 6;
            Vector3[] lo = new Vector3[sides];
            Vector3[] hi = new Vector3[sides];
            for (int k = 0; k < sides; k++)
            {
                float a = k * (Mathf.PI * 2f / sides);
                lo[k] = new Vector3(Mathf.Cos(a) * 0.085f, 0.02f, Mathf.Sin(a) * 0.085f);
                hi[k] = new Vector3(Mathf.Cos(a) * 0.055f, 0.16f, Mathf.Sin(a) * 0.055f);
            }
            Vector3 top = new Vector3(0f, 0.24f, 0f);
            Vector3 bot = new Vector3(0f, 0f, 0f);
            for (int k = 0; k < sides; k++)
            {
                int next = (k + 1) % sides;
                AddOutwardTri(verts, tris, lo[k], hi[k], hi[next], (lo[k] + lo[next]).normalized);
                AddOutwardTri(verts, tris, lo[k], hi[next], lo[next], (lo[k] + lo[next]).normalized);
                AddOutwardTri(verts, tris, hi[k], top, hi[next], ((hi[k] + hi[next]).normalized + Vector3.up).normalized);
                AddOutwardTri(verts, tris, lo[next], bot, lo[k], Vector3.down);
            }
            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh SplitFacetMesh(Vector3[] v, int[] t)
        {
            var verts = new Vector3[t.Length];
            var tris = new int[t.Length];
            for (int i = 0; i < t.Length; i++)
            {
                verts[i] = v[t[i]];
                tris[i] = i;
            }
            var mesh = new Mesh { vertices = verts, triangles = tris };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void AddPrismBar(List<Vector3> verts, List<int> tris, Vector3 a, Vector3 b, float halfThick)
        {
            Vector3 dir = (b - a).normalized;
            Vector3 side = Vector3.Cross(dir, Vector3.up).normalized * halfThick;
            Vector3 up = Vector3.up * halfThick;
            Vector3[] c =
            {
                a - side - up, a + side - up, a + side + up, a - side + up,
                b - side - up, b + side - up, b + side + up, b - side + up
            };
            int[,] faces = { { 0, 4, 5, 1 }, { 1, 5, 6, 2 }, { 2, 6, 7, 3 }, { 3, 7, 4, 0 }, { 0, 1, 2, 3 }, { 7, 6, 5, 4 } };
            Vector3 mid = (a + b) * 0.5f;
            for (int f = 0; f < 6; f++)
            {
                Vector3 fc = (c[faces[f, 0]] + c[faces[f, 1]] + c[faces[f, 2]] + c[faces[f, 3]]) * 0.25f;
                Vector3 hint = (fc - mid).normalized;
                AddOutwardTri(verts, tris, c[faces[f, 0]], c[faces[f, 1]], c[faces[f, 2]], hint);
                AddOutwardTri(verts, tris, c[faces[f, 0]], c[faces[f, 2]], c[faces[f, 3]], hint);
            }
        }

        private static void AddTaperedBlock(List<Vector3> verts, List<int> tris, Vector3 baseCenter,
            float width, float height, float depth, float topRatio)
        {
            float hx = width * 0.5f, hz = depth * 0.5f;
            float thx = hx * topRatio, thz = hz * topRatio;
            Vector3[] c =
            {
                baseCenter + new Vector3(-hx, 0f, -hz),
                baseCenter + new Vector3(hx, 0f, -hz),
                baseCenter + new Vector3(hx * 0.92f, 0f, hz),
                baseCenter + new Vector3(-hx * 0.95f, 0f, hz * 0.94f),
                baseCenter + new Vector3(-thx * 0.90f, height, -thz),
                baseCenter + new Vector3(thx, height, -thz * 0.92f),
                baseCenter + new Vector3(thx * 0.88f, height * 0.95f, thz),
                baseCenter + new Vector3(-thx, height * 1.04f, thz * 0.90f)
            };
            int[,] faces = { { 0, 4, 5, 1 }, { 1, 5, 6, 2 }, { 2, 6, 7, 3 }, { 3, 7, 4, 0 }, { 4, 7, 6, 5 }, { 0, 1, 2, 3 } };
            Vector3 mid = baseCenter + Vector3.up * (height * 0.5f);
            for (int f = 0; f < 6; f++)
            {
                Vector3 fc = (c[faces[f, 0]] + c[faces[f, 1]] + c[faces[f, 2]] + c[faces[f, 3]]) * 0.25f;
                Vector3 hint = (fc - mid).normalized;
                AddOutwardTri(verts, tris, c[faces[f, 0]], c[faces[f, 1]], c[faces[f, 2]], hint);
                AddOutwardTri(verts, tris, c[faces[f, 0]], c[faces[f, 2]], c[faces[f, 3]], hint);
            }
        }

        private static void AddOutwardTri(List<Vector3> verts, List<int> tris, Vector3 a, Vector3 b, Vector3 c, Vector3 hint)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), hint) < 0f)
                (b, c) = (c, b);
            int idx = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c);
            tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 2);
        }
    }
}
