using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace MochiGrove.World.Editor.BiomeCover
{
    public static partial class IslandBiomeBaker
    {
        private const string Ultimate = "Assets/ThirdParty/InnerverseInteractive/UltimateNatureStarter/";
        private const string GrassFolder = Baked + "/Grass";

        private static TreePrototype[] CreateTrees(out Dictionary<int,int> indices)
        {
            string profilePath = "Assets/MochiGrove/World/BlueCorridor/Authoring/Timberline composition.json";
            string[] assets = Regex.Matches(File.ReadAllText(profilePath), @"""(Assets/[^""]+\.(?:prefab|glb|gltf))""")
                .Select(match => match.Groups[1].Value).ToArray();
            int[] ids = {0,1,2,3,4,5,6,7,8,9,10,11,12,15,16,17,20,21,22};
            indices = new Dictionary<int,int>();
            var trees = new TreePrototype[ids.Length];
            for (int i = 0; i < ids.Length; i++)
            {
                int id = ids[i];
                var source = AssetDatabase.LoadAssetAtPath<GameObject>(assets[id]);
                if (!source) throw new FileNotFoundException("Missing island vegetation.", assets[id]);
                var prototype = source;
                // Terrain needs an explicit LODGroup for imported high-detail sculpted spruces.
                if (id is >=20 and <=22)
                {
                    var root = new GameObject($"Snow-covered spruce {id - 19}");
                    var visual = (GameObject)PrefabUtility.InstantiatePrefab(source, root.transform);
                    var renderers = visual.GetComponentsInChildren<Renderer>();
                    var lod = root.AddComponent<LODGroup>();
                    lod.SetLODs(new[] {new LOD(.18f, renderers), new LOD(.047f, renderers)});
                    lod.RecalculateBounds();
                    string path = $"{Baked}/Tree {id}.prefab";
                    prototype = PrefabUtility.SaveAsPrefabAsset(root, path);
                    Object.DestroyImmediate(root);
                }
                indices.Add(id, i);
                trees[i] = new TreePrototype { prefab = prototype, bendFactor = 0 };
            }
            return trees;
        }

        private static DetailPrototype[] CreateGrass()
        {
            WorldAssetFiles.EnsureFolder(GrassFolder);
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(Ultimate + "UNS_Grass.fbx");
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Ultimate + "UNS_Grass.png");
            if (!source || !texture) throw new FileNotFoundException("The Ultimate grass mesh and alpha texture are required.");
            var parts = source.GetComponentsInChildren<MeshFilter>(true);
            if (parts.Length == 0) throw new InvalidDataException("Ultimate grass has no mesh.");
            // Normalize the original vendor mesh once. Heights in the detail profiles are in metres.
            using var build = new GrassGeometryScope();
            build.Set(parts, source.transform);
            var mesh = WorldAssetFiles.CreateOnce(GrassFolder + "/Ultimate grass.asset", () => new Mesh());
            mesh.Clear();
            mesh.vertices = build.Vertices;
            mesh.uv = build.Uv;
            mesh.triangles = build.Triangles;
            mesh.normals = Enumerable.Repeat(Vector3.up, mesh.vertexCount).ToArray();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            var carpet = WorldAssetFiles.CreateOnce(GrassFolder + "/Ultimate grass cards.asset", () => new Mesh());
            carpet.Clear();
            var cardVertices = new List<Vector3>();
            var cardUv = new List<Vector2>();
            var cardFaces = new List<int>();
            for (int card = 0; card < 3; card++)
            {
                float angle = card * Mathf.PI / 3;
                var right = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * .58f;
                int first = cardVertices.Count;
                cardVertices.Add(-right);
                cardVertices.Add(right);
                cardVertices.Add(right + Vector3.up);
                cardVertices.Add(-right + Vector3.up);
                cardUv.Add(Vector2.zero); cardUv.Add(Vector2.right);
                cardUv.Add(Vector2.one); cardUv.Add(Vector2.up);
                cardFaces.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
            }
            carpet.SetVertices(cardVertices);
            carpet.SetUVs(0, cardUv);
            carpet.SetTriangles(cardFaces, 0);
            carpet.normals = Enumerable.Repeat(Vector3.up, carpet.vertexCount).ToArray();
            carpet.RecalculateBounds();
            EditorUtility.SetDirty(carpet);
            Color[] colors =
            {
                new Color(.45f,.65f,.265f),
                new Color(.57f,.70f,.31f),
                new Color(.62f,.72f,.68f)
            };
            string[] labels = { "Short forest grass", "Forest grass clumps", "Frosted grass" };
            var details = new DetailPrototype[labels.Length];
            for (int i = 0; i < labels.Length; i++)
            {
                var material = WorldAssetFiles.CreateOnce($"{GrassFolder}/{labels[i]}.mat", () =>
                    new Material(Shader.Find("Universal Render Pipeline/Lit")));
                material.SetTexture("_BaseMap", texture);
                material.SetColor("_BaseColor", colors[i]);
                material.SetFloat("_AlphaClip", 1);
                material.SetFloat("_Cutoff", .42f);
                material.SetFloat("_Cull", 0);
                material.SetFloat("_Smoothness", 0);
                material.EnableKeyword("_ALPHATEST_ON");
                material.SetOverrideTag("RenderType", "TransparentCutout");
                material.renderQueue = (int)RenderQueue.AlphaTest;
                material.enableInstancing = true;
                EditorUtility.SetDirty(material);
                var node = new GameObject(labels[i]);
                node.AddComponent<MeshFilter>().sharedMesh = i == 1 ? mesh : carpet;
                var renderer = node.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                var prefab = PrefabUtility.SaveAsPrefabAsset(node, $"{GrassFolder}/{labels[i]}.prefab");
                Object.DestroyImmediate(node);
                details[i] = new DetailPrototype
                {
                    prototype = prefab,
                    renderMode = DetailRenderMode.VertexLit,
                    usePrototypeMesh = true,
                    useInstancing = true,
                    minWidth = i == 1 ? .24f : .42f,
                    maxWidth = i == 1 ? .49f : .74f,
                    minHeight = i == 1 ? .13f : .045f,
                    maxHeight = i == 1 ? .24f : .093f,
                    noiseSpread = .65f,
                    positionJitter = 1,
                    alignToGround = .76f,
                    healthyColor = Color.white,
                    dryColor = Color.white,
                    useDensityScaling = true
                };
                if (!details[i].Validate(out var reason)) throw new InvalidDataException($"{labels[i]}: {reason}");
            }
            Debug.Log($"ULTIMATE GRASS {mesh.vertexCount} vertices and {mesh.triangles.Length / 3} faces.");
            return details;
        }
    }
}
