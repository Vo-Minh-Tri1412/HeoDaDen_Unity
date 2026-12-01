using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using MochiGrove.World.Runtime;
using MochiGrove.World.Runtime.EnvironmentCorridor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace MochiGrove.World.Editor.EnvironmentCorridor
{
    public static partial class CorridorBaker
    {
        private const string ExpansionPreviews = Folder + "/Expansion/Previews";
        private const string DressingName = "Generated dressing";

        [MenuItem("MochiGrove/World Island/Import corridor expansion candidate")]
        private static void SelectExpansionCandidate()
        {
            var path = EditorUtility.OpenFolderPanel("Choose the generated region folder", "", "");
            if (!string.IsNullOrEmpty(path) && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                ImportExpansionCandidate(path);
        }

        public static void ImportExpansionFromEnvironment()
        {
            var root = System.Environment.GetEnvironmentVariable("MOCHI_EXPANSION_CANDIDATES");
            if (string.IsNullOrWhiteSpace(root)) throw new InvalidOperationException("Set MOCHI_EXPANSION_CANDIDATES.");
            var regions = Directory.GetDirectories(root).Where(path => File.Exists(Path.Combine(path, "review.json")))
                .OrderBy(path => path, StringComparer.Ordinal).ToArray();
            if (regions.Length == 0) throw new InvalidDataException("No expansion candidates in " + root);
            foreach (string region in regions) ImportExpansionCandidate(region);
        }

        private static void ImportExpansionCandidate(string source)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Import a corridor candidate while Play Mode is stopped.");

            string id = Path.GetFileName(source.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            if (string.IsNullOrEmpty(id) || !id.All(character => char.IsLetterOrDigit(character) && character < 128))
                throw new InvalidDataException("Use the region ID as the generated folder name.");
            string folder = $"{ExpansionPreviews}/{id}";
            string prefabPath = $"{folder}/{DressingName}.prefab";
            string scenePath = folder + "/Preview.unity";
            string packPath = folder + "/Dressing meshes.asset";
            string scopePath = Path.Combine(source, "replacement.bin");
            if (!File.Exists(scopePath)) throw new InvalidDataException("Missing candidate replacement footprint.");
            var layout = JsonUtility.FromJson<TimberlineLayout>(File.ReadAllText(Path.Combine(source, "layout.json")));
            var palette = JsonUtility.FromJson<TimberlinePalette>(File.ReadAllText(Folder + "/Authoring/Timberline composition.json"));
            var view = File.ReadLines(Path.Combine(source, "views.csv")).First().Split(',');
            var spawn = new Vector2(float.Parse(view[2], CultureInfo.InvariantCulture), float.Parse(view[3], CultureInfo.InvariantCulture));

            if (layout?.items == null || layout.items.Length == 0)
                throw new InvalidDataException("Candidate has no placed prefabs.");
            var prefabs = new Dictionary<int, (GameObject Prefab, Bounds Bounds)>();
            foreach (var idInPalette in layout.items.Select(item => item.id).Distinct())
            {
                if (idInPalette < 0 || idInPalette >= palette.assets.Length)
                    throw new InvalidDataException("Unknown palette entry " + idInPalette);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(palette.assets[idInPalette]);
                if (!prefab) throw new InvalidDataException("Missing palette prefab " + palette.assets[idInPalette]);
                var lod = prefab.GetComponent<LODGroup>();
                var renderers = lod && lod.lodCount > 0 ? lod.GetLODs()[0].renderers : prefab.GetComponentsInChildren<Renderer>();
                if (renderers.Length == 0) throw new InvalidDataException("Empty palette prefab " + prefab.name);
                var bounds = renderers[0].bounds;
                foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
                if (bounds.size.y < .01f) throw new InvalidDataException("Invalid prefab height for " + prefab.name);
                prefabs.Add(idInPalette, (prefab, bounds));
            }

            WorldAssetFiles.EnsureFolder(folder);
            var scene = EditorSceneManager.OpenScene(File.Exists(scenePath) ? scenePath : Preview);
            bool newScene = scene.path != scenePath;
            var world = scene.GetRootGameObjects().Select(root => root.GetComponent<WorldStreamer>()).Single(streamer => streamer);
            if (layout.items.Any(item => !float.IsFinite(item.x) || !float.IsFinite(item.y) || !float.IsFinite(item.z) ||
                !float.IsFinite(item.yaw) || !(item.height > 0 && item.height <= 30) || !(item.breadth > 0 && item.breadth <= 4) ||
                !world.Definition.TryGetCell(new Vector3(item.x, item.y, item.z), out _)))
                throw new InvalidDataException("A candidate placement is out of range.");

            var root = new GameObject(DressingName);
            try
            {
                ImportExpansionMeshes(Path.Combine(source, "land.bin"), root.transform, packPath);
                foreach (var item in layout.items)
                {
                    var (prefab, bounds) = prefabs[item.id];
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform);
                    float scale = item.height / bounds.size.y;
                    float pivotToBase = prefab.transform.position.y - bounds.min.y;
                    instance.transform.SetPositionAndRotation(new Vector3(item.x, item.y + pivotToBase * scale, item.z),
                        Quaternion.Euler(0, item.yaw, 0));
                    instance.transform.localScale = Vector3.Scale(prefab.transform.localScale,
                        new Vector3(scale * item.breadth, scale, scale * item.breadth));
                }
                if (!PrefabUtility.SaveAsPrefabAsset(root, prefabPath)) throw new IOException("Could not save " + prefabPath);
            }
            finally { Object.DestroyImmediate(root); }

            if (newScene)
            {
                var bootstrap = world.GetComponent<WorldBootstrap>();
                var fields = new SerializedObject(world);
                var sourceCatalog = (WorldCellCatalog)fields.FindProperty("catalog").objectReferenceValue;
                var distantView = (WorldDistantView)fields.FindProperty("distantView").objectReferenceValue;
                var definition = WorldAssetFiles.CreateOnce(folder + "/Preview definition.asset", () => Object.Instantiate(world.Definition));
                var definitionFields = new SerializedObject(definition);
                definitionFields.FindProperty("spawnXZ").vector2Value = spawn;
                definitionFields.ApplyModifiedPropertiesWithoutUndo();
                var catalog = WorldAssetFiles.CreateOnce(folder + "/Preview catalog.asset", ScriptableObject.CreateInstance<WorldCellCatalog>);
                catalog.Configure(definition, sourceCatalog.Cells.ToList());
                catalog.Validate();
                EditorUtility.SetDirty(catalog);
                world.Configure(catalog, bootstrap.Explorer.transform, distantView);
                var towards = new Vector3(float.Parse(view[4], CultureInfo.InvariantCulture) - spawn.x, 0,
                    float.Parse(view[5], CultureInfo.InvariantCulture) - spawn.y);
                bootstrap.Explorer.transform.rotation = Quaternion.LookRotation(towards);
            }
            var dressing = scene.GetRootGameObjects().SingleOrDefault(node => PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(node) == prefabPath);
            if (!dressing) dressing = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath), scene);
            var mask = dressing.GetComponent<CorridorDressingPreview>() ?? dressing.AddComponent<CorridorDressingPreview>();
            var cropped = BakeCroppedDressing(scopePath, folder);
            mask.Configure(world.GetComponent<CorridorPresentation>(), cropped);
            EditorUtility.SetDirty(mask);
            if (!EditorSceneManager.SaveScene(scene, scenePath, newScene)) throw new IOException("Could not save " + scenePath);
            if (newScene) EditorSceneManager.OpenScene(scenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"CORRIDOR EXPANSION {id}: {layout.items.Length} placements and {cropped.Length} preview meshes staged in {scenePath}");
        }

        private static void ImportExpansionMeshes(string path, Transform parent, string packPath)
        {
            var floor = AssetDatabase.LoadAssetAtPath<Material>(Trial + "/Forest to snow.mat");
            var grass = AssetDatabase.LoadAssetAtPath<Material>(Trial + "/Short grass.mat");
            var horizonShader = AssetDatabase.LoadAssetAtPath<Shader>(Folder + "/Expansion/VisibleLandscape.shader");
            if (!horizonShader) throw new InvalidDataException("Missing expansion landscape shader.");
            var horizon = WorldAssetFiles.CreateOnce(ExpansionPreviews + "/Visible landscape.mat", () => new Material(horizonShader));
            var materials = new Dictionary<int, Material>
            {
                [0] = floor, [1] = LoadMaterial("Rock"), [4] = LoadMaterial("Ground cover"), [5] = horizon, [6] = grass,
                [7] = AssetDatabase.LoadAssetAtPath<Material>("Assets/MochiGrove/World/BiomeCover/Meadow/Soil and fields.mat")
            };
            string[] profiles = { "Alder canopy 1", "Alder canopy 2", "Rime spruce 1", "Rime spruce 2", "Rime spruce 3" };
            for (int profile = 0; profile < profiles.Length; profile++)
                materials.Add(20 + profile, AssetDatabase.LoadAssetAtPath<Material>($"{Trial}/Palette/{profiles[profile]}.mat"));
            if (materials.Values.Any(material => !material))
                throw new InvalidDataException("The expansion requires the baked corridor and Timberline materials.");
            var pack = WorldAssetFiles.CreateOnce(packPath, ScriptableObject.CreateInstance<TimberlineMeshPack>);
            var existing = AssetDatabase.LoadAllAssetsAtPath(packPath).OfType<Mesh>().ToDictionary(mesh => mesh.name);
            using var reader = new BinaryReader(File.OpenRead(path));
            int count = reader.ReadInt32();
            if (count is < 1 or > 4096) throw new InvalidDataException("Invalid corridor expansion mesh count.");
            var names = new HashSet<string>();
            for (int i = 0; i < count; i++)
            {
                reader.ReadInt32();
                reader.ReadInt32();
                int surface = reader.ReadInt32();
                int nameLength = reader.ReadInt32();
                if (!materials.TryGetValue(surface, out var material) || nameLength is < 1 or > 128)
                    throw new InvalidDataException("Invalid expansion mesh header.");
                string label = Encoding.UTF8.GetString(reader.ReadBytes(nameLength));
                int vertices = reader.ReadInt32();
                int indices = reader.ReadInt32();
                if (!names.Add(label) || vertices is < 1 or > 500000 || indices is < 3 or > 1500000 || indices % 3 != 0 ||
                    ((surface == 6 || surface >= 20) && vertices % 4 != 0)) throw new InvalidDataException("Invalid expansion mesh " + label);
                var xyz = new Vector3[vertices];
                var colors = new Color32[vertices];
                for (int v = 0; v < vertices; v++)
                {
                    xyz[v] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                    colors[v] = new Color32(reader.ReadByte(), reader.ReadByte(), reader.ReadByte(), reader.ReadByte());
                }
                var faces = new int[indices];
                for (int v = 0; v < indices; v++) faces[v] = reader.ReadInt32();
                var pivot = xyz[0];
                for (int v = 0; v < vertices; v++) xyz[v] -= pivot;
                if (!existing.TryGetValue(label, out var mesh))
                {
                    mesh = new Mesh { name = label };
                    AssetDatabase.AddObjectToAsset(mesh, pack);
                }
                mesh.Clear();
                mesh.indexFormat = vertices > ushort.MaxValue ? IndexFormat.UInt32 : IndexFormat.UInt16;
                mesh.vertices = xyz;
                mesh.colors32 = colors;
                mesh.triangles = faces;
                if (surface == 6 || surface >= 20)
                {
                    var uv = new Vector2[vertices];
                    for (int v = 0; v < vertices; v += 4)
                    {
                        float left = surface == 6 ? (v / 4 % 4) * .25f + .001f : 0;
                        float right = surface == 6 ? left + .248f : 1;
                        uv[v] = new Vector2(left, 0);
                        uv[v + 1] = new Vector2(right, 0);
                        uv[v + 2] = new Vector2(right, 1);
                        uv[v + 3] = new Vector2(left, 1);
                    }
                    mesh.uv = uv;
                }
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                EditorUtility.SetDirty(mesh);
                var group = new GameObject(label);
                group.transform.SetParent(parent, false);
                group.transform.position = pivot;
                group.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = group.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                if (surface != 1) renderer.shadowCastingMode = ShadowCastingMode.Off;
                if (surface == 6)
                {
                    var lod = group.AddComponent<LODGroup>();
                    lod.SetLODs(new[] { new LOD(.23f, new Renderer[] { renderer }) });
                    lod.RecalculateBounds();
                }
            }
            if (reader.BaseStream.Position != reader.BaseStream.Length) throw new InvalidDataException("Trailing expansion mesh data.");
        }
    }
}
