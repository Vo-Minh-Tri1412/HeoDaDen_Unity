using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MochiGrove.Environment.Integration;
using MochiGrove.World.Runtime.Ecosystem;
using UnityEditor;
using UnityEngine;

namespace MochiGrove.World.Editor.Ecosystem
{
    internal sealed class EcosystemReactiveBake
    {
        private const string Profiles = "Assets/MochiGrove/Environment/Authoring/Reactive/";
        internal const string TerrainShader = "MochiGrove/Terrain/Lit";
        private readonly Dictionary<string, ReactiveMaterialProfile> defaults = new();

        internal static string SlotSignature(EcosystemSpecies species)
        {
            if (species.ReactiveSlots == null || species.ReactiveSlots.Count == 0) return "";
            return string.Join("|", species.ReactiveSlots.Where(slot => slot?.Profile).Select(slot =>
                $"{AssetId(slot.SourceMaterial)}:{slot.MaterialSlot}:{AssetId(slot.Profile)}"));
        }

        private static string AssetId(UnityEngine.Object asset)
        {
            if (!asset) return "";
            if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(asset, out string guid, out long id))
                throw new InvalidDataException("Reactive slot references an unsaved object: " + asset.name);
            return $"{guid}:{id}";
        }

        internal static void ValidateSlots(EcosystemSpecies species)
        {
            if (species.ReactiveSlots == null) return;
            foreach (var slot in species.ReactiveSlots)
                if (slot?.Profile && (slot.Profile is not ReactiveMaterialProfile || slot.MaterialSlot < -1))
                    throw new InvalidDataException("Invalid reactive material slot on " + species.model.name);
        }

        internal ReactiveMaterialProfile Resolve(EcosystemSpecies species, Material source, Material converted,
            int slotIndex, bool canopy, bool detail)
        {
            if (!source || !converted) return null;
            EcosystemReactiveSlot best = null;
            int bestScore = -1;
            if (species.ReactiveSlots != null)
            {
                foreach (var slot in species.ReactiveSlots)
                {
                    if (slot == null || !slot.Profile ||
                        (slot.SourceMaterial && slot.SourceMaterial != source) ||
                        (slot.MaterialSlot >= 0 && slot.MaterialSlot != slotIndex)) continue;
                    int score = (slot.SourceMaterial ? 2 : 0) + (slot.MaterialSlot >= 0 ? 1 : 0);
                    if (score <= bestScore) continue;
                    best = slot;
                    bestScore = score;
                }
            }
            if (best != null) return (ReactiveMaterialProfile)best.Profile;

            string shader = converted.shader ? converted.shader.name : "";
            if (shader == "MochiGrove/Ice") return Default("Ice");
            string description = (source.name + " " + source.shader?.name).ToLowerInvariant();
            if (shader == "MochiGrove/Foliage" || detail)
                return Default(description.Contains("drygrass") || description.Contains("dry_grass") ||
                    description.Contains("dry grass") ? "DryGrass" : "LiveFoliage");
            if (description.Contains("bark") || description.Contains("trunk") || description.Contains("wood") || canopy)
                return Default("Wood");
            return Default("Rock");
        }

        internal void LabelVariant(GameObject root, ReactiveRendererSlots[] slots, bool solid, string prefabPath)
        {
            var wood = Default("Wood");
            var rock = Default("Rock");
            var ice = Default("Ice");
            var labels = slots.SelectMany(entry => entry.Profiles).Where(profile => profile).ToArray();
            var primary = labels.FirstOrDefault(profile => profile == wood) ??
                labels.FirstOrDefault(profile => profile == rock || profile == ice) ?? labels.FirstOrDefault();
            if (!primary) return;
            var map = root.AddComponent<ReactiveMaterialMap>();
            map.Configure(primary, slots);

            Collider collider = null;
            if (solid && (primary == wood || primary == rock || primary == ice))
            {
                var group = root.GetComponent<LODGroup>();
                var renderers = group ? group.GetLODs()[0].renderers : slots.Select(entry => entry.Renderer);
                var solidSlots = slots.Where(entry => renderers.Contains(entry.Renderer) && entry.Profiles.Contains(primary)).ToArray();
                if (TrySolidBounds(root.transform, solidSlots, primary, out var bounds))
                    collider = primary == wood ? BakeTrunk(root, bounds) : BakeConvex(root, bounds, prefabPath);
            }
            root.AddComponent<ReactiveMatter>().Configure(primary, collider, root.transform, root.transform);
        }

        private ReactiveMaterialProfile Default(string name)
        {
            if (defaults.TryGetValue(name, out var profile)) return profile;
            profile = AssetDatabase.LoadAssetAtPath<ReactiveMaterialProfile>(Profiles + name + ".asset");
            if (!profile) throw new FileNotFoundException("Missing reactive label " + name, Profiles + name + ".asset");
            defaults.Add(name, profile);
            return profile;
        }

        private static bool TrySolidBounds(Transform root, ReactiveRendererSlots[] slots, ReactiveMaterialProfile profile, out Bounds bounds)
        {
            bounds = default;
            bool found = false;
            foreach (var entry in slots)
            {
                var renderer = entry.Renderer;
                var toRoot = root.worldToLocalMatrix * renderer.localToWorldMatrix;
                if (renderer.TryGetComponent<MeshFilter>(out var filter) && filter.sharedMesh && filter.sharedMesh.isReadable)
                {
                    var mesh = filter.sharedMesh;
                    for (int i = 0; i < Mathf.Min(entry.Profiles.Length, mesh.subMeshCount); i++)
                        if (entry.Profiles[i] == profile)
                            Encapsulate(ref bounds, ref found, mesh.GetSubMesh(i).bounds, toRoot);
                }
                else Encapsulate(ref bounds, ref found, renderer.localBounds, toRoot);
            }
            return found;
        }

        private static void Encapsulate(ref Bounds bounds, ref bool found, Bounds local, Matrix4x4 toRoot)
        {
            for (int i = 0; i < 8; i++)
            {
                var point = toRoot.MultiplyPoint3x4(new Vector3(
                    (i & 1) == 0 ? local.min.x : local.max.x,
                    (i & 2) == 0 ? local.min.y : local.max.y,
                    (i & 4) == 0 ? local.min.z : local.max.z));
                if (found) bounds.Encapsulate(point);
                else bounds = new Bounds(point, Vector3.zero);
                found = true;
            }
        }

        private static CapsuleCollider BakeTrunk(GameObject root, Bounds bounds)
        {
            var size = bounds.size;
            var capsule = root.AddComponent<CapsuleCollider>();
            capsule.direction = size.x > size.y * 1.5f && size.x >= size.z ? 0 : size.z > size.y * 1.5f ? 2 : 1;
            float length = size[capsule.direction];
            float narrow = Mathf.Min(size[(capsule.direction + 1) % 3], size[(capsule.direction + 2) % 3]);
            capsule.radius = Mathf.Clamp(narrow * 0.5f, 0.025f, Mathf.Max(0.025f, length * 0.12f));
            capsule.height = Mathf.Max(capsule.radius * 2, length);
            capsule.center = bounds.center;
            return capsule;
        }

        private static MeshCollider BakeConvex(GameObject root, Bounds bounds, string prefabPath)
        {
            // A bounded 28-triangle convex proxy avoids cooking a high-poly scan.
            string path = prefabPath.Replace(".prefab", "_convex.asset");
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!mesh)
            {
                const int sides = 8;
                var vertices = new Vector3[sides * 2];
                var triangles = new List<int>(84);
                var extents = Vector3.Max(bounds.extents, Vector3.one * 0.025f);
                for (int i = 0; i < sides; i++)
                {
                    float angle = (i + 0.5f) * (2 * Mathf.PI / sides);
                    var offset = new Vector3(Mathf.Cos(angle) * extents.x, 0, Mathf.Sin(angle) * extents.z);
                    vertices[i] = bounds.center + offset - Vector3.up * extents.y;
                    vertices[i + sides] = bounds.center + offset * 0.8f + Vector3.up * extents.y;
                    int next = (i + 1) % sides;
                    triangles.AddRange(new[] { i, i + sides, next, next, i + sides, next + sides });
                    if (i > 0 && i < sides - 1)
                        triangles.AddRange(new[] { 0, i, i + 1, sides, i + sides + 1, i + sides });
                }
                mesh = new Mesh { name = Path.GetFileNameWithoutExtension(path), vertices = vertices, triangles = triangles.ToArray() };
                mesh.RecalculateBounds();
                AssetDatabase.CreateAsset(mesh, path);
            }
            var collider = root.AddComponent<MeshCollider>();
            collider.convex = true;
            collider.sharedMesh = mesh;
            return collider;
        }

        internal static void LabelTerrain(Terrain terrain)
        {
            var data = terrain.terrainData;
            var map = terrain.GetComponent<ReactiveTerrainPrototypeMap>();
            if (!map) map = terrain.gameObject.AddComponent<ReactiveTerrainPrototypeMap>();
            map.Configure(data,
                data.treePrototypes.Select(entry => entry.prefab ? entry.prefab.GetComponentInChildren<ReactiveMaterialMap>(true) : null).ToArray(),
                data.detailPrototypes.Select(entry => entry.prototype ? entry.prototype.GetComponent<ReactiveMaterialMap>() : null).ToArray());
        }

        internal static Material TerrainMaterial(Material source, string folder)
        {
            if (!source) throw new ArgumentNullException(nameof(source));
            var shader = Shader.Find(TerrainShader) ?? throw new InvalidDataException("Missing " + TerrainShader);
            if (source.shader == shader) return source;
            if (source.shader.name != "Universal Render Pipeline/Terrain/Lit")
                throw new InvalidDataException("Reactive terrain bake requires a URP Terrain/Lit material.");
            string path = folder + "/ReactiveTerrain.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(source) { shader = shader };
                AssetDatabase.CreateAsset(material, path);
            }
            else material.CopyPropertiesFromMaterial(source);
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
