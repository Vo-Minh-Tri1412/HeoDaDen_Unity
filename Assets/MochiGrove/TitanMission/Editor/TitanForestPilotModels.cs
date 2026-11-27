using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace MochiGrove.TitanMission.Editor
{
    public static partial class TitanMissionAuthoring
    {
        private static GameObject ForestModel(string name, string source, float height, float cull,
            bool snow = false, bool singlePiece = false, Material curatedMaterial = null)
        {
            var original = Required<GameObject>(source);
            var holder = new GameObject(name);
            try
            {
                if (singlePiece)
                {
                    var piece = original.GetComponentsInChildren<MeshFilter>(true).Where(item => item.sharedMesh)
                        .OrderByDescending(item => item.sharedMesh.bounds.size.sqrMagnitude).FirstOrDefault();
                    if (!piece) throw new InvalidDataException("Layered Cliffs contains no mesh.");
                    var rock = new GameObject(piece.name);
                    rock.transform.SetParent(holder.transform, false);
                    rock.AddComponent<MeshFilter>().sharedMesh = piece.sharedMesh;
                    rock.AddComponent<MeshRenderer>().sharedMaterial = LitForestMaterial("LayeredCliffs",
                        Cliff + "SimplePolygon_MultiColorPalette.png", new Color(.85f,.90f,1), false);
                }
                else
                {
                    var model = (GameObject)PrefabUtility.InstantiatePrefab(original, holder.transform);
                    foreach (var collider in model.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collider);
                    foreach (var lod in model.GetComponentsInChildren<LODGroup>(true)) Object.DestroyImmediate(lod);
                    foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
                    {
                        if (curatedMaterial && (!renderer.TryGetComponent<MeshFilter>(out var filter) || !filter.sharedMesh ||
                            !(renderer.name.EndsWith("_LOD0", StringComparison.OrdinalIgnoreCase) ||
                              filter.sharedMesh.name.EndsWith("_LOD0", StringComparison.OrdinalIgnoreCase))))
                        {
                            renderer.enabled = false;
                            continue;
                        }

                        var materials = renderer.sharedMaterials;
                        for (int i = 0; i < materials.Length; i++)
                            materials[i] = curatedMaterial ? curatedMaterial : ResolveForestMaterial(name, materials[i], snow);
                        renderer.sharedMaterials = materials;
                    }
                }
                var renderers = holder.GetComponentsInChildren<Renderer>().Where(renderer => renderer.enabled).ToArray();
                if (renderers.Length == 0) throw new InvalidDataException("No renderers in " + source);
                var bounds = BoundsOf(renderers);
                if (!float.IsFinite(bounds.size.y) || bounds.size.y < .03f)
                    throw new InvalidDataException("Bad source geometry " + source);
                var visual = holder.transform.GetChild(0);
                visual.localScale *= height / bounds.size.y;
                bounds = BoundsOf(renderers);
                bool gnarled = name.StartsWith("Gnarled", StringComparison.Ordinal);
                // Gnarled models already have a site pivot under their trunk. Preserve the canopy offset.
                visual.localPosition -= new Vector3(gnarled ? 0 : bounds.center.x, bounds.min.y,
                    gnarled ? 0 : bounds.center.z);
                var group = holder.AddComponent<LODGroup>();
                bool tallTree = snow || gnarled || name.StartsWith("Broadleaf", StringComparison.Ordinal) ||
                    name.StartsWith("Young roundleaf", StringComparison.Ordinal);
                if (tallTree)
                {
                    var shaped = BoundsOf(renderers);
                    var farCrown = ForestFarCrown(holder.transform, name, height,
                        Mathf.Max(shaped.extents.x, shaped.extents.z), snow, new Vector2(shaped.center.x, shaped.center.z));
                    float transition = snow ? .084f : .135f;
                    group.SetLODs(new[] { new LOD(transition, renderers), new LOD(cull, farCrown) });
                }
                else group.SetLODs(new[] { new LOD(cull, renderers) });
                group.RecalculateBounds();
                if (height < 1.4f)
                    foreach (var renderer in renderers) renderer.shadowCastingMode = ShadowCastingMode.Off;
                string path = ForestArt + "/" + name + ".prefab";
                var asset = PrefabUtility.SaveAsPrefabAsset(holder, path);
                if (!asset) throw new IOException("Failed to bake visual prototype: " + name);
                return asset;
            }
            finally { Object.DestroyImmediate(holder); }
        }

        private static Bounds BoundsOf(Renderer[] renderers)
        {
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            return bounds;
        }

        private static Material ResolveForestMaterial(string model, Material source, bool snow)
        {
            string name = source ? source.name : "";
            if (model == "Log" || model == "Stump")
                return LitForestMaterial("Blox Wood", Blox + "Wood_Atlas.png", new Color(.78f,.66f,.55f), false);
            if (name.Contains("Bark", StringComparison.OrdinalIgnoreCase))
                return ForestBark(model);
            if (name.Contains("Flowers", StringComparison.OrdinalIgnoreCase))
                return LitForestMaterial("Understory blossoms", MegaKit + "Flowers.png", new Color(.96f,.9f,.80f), true);
            if (name.Contains("Pine", StringComparison.OrdinalIgnoreCase))
                return LitForestMaterial(snow ? "Snowy needles" : "Pine needles", MegaKit + "Leaf_Pine_C.png",
                    snow ? new Color(.91f,.98f,1) : new Color(.67f,.79f,.76f), true, snow);
            if (name.Contains("Leaves", StringComparison.OrdinalIgnoreCase))
                return ForestDeciduousLeaf(model);
            if (model.Contains("grass", StringComparison.OrdinalIgnoreCase))
                return LitForestMaterial(model, MegaKit + "Grass.png",
                    model.StartsWith("Dry", StringComparison.Ordinal) ? new Color(.78f,.69f,.46f) : new Color(.71f,.82f,.49f), true);
            return LitForestMaterial("Forest stone", MegaKit + "Rocks_Diffuse.png", new Color(.82f,.85f,.89f), false);
        }

        private static Material ForestBark(string model)
        {
            bool rough = model.StartsWith("Gnarled", StringComparison.Ordinal);
            return LitForestMaterial(rough ? "Gnarled bark" : "Bark",
                MegaKit + (rough ? "Bark_TwistedTree.png" : "Bark_NormalTree.png"),
                rough ? new Color(.84f,.78f,.64f) : new Color(.72f,.66f,.59f), false);
        }

        private static Material ForestDeciduousLeaf(string model)
        {
            string texture = model switch
            {
                "Broadleaf A" => "Round leaf glade",
                "Broadleaf B" => "Round leaf olive",
                "Gnarled elder" => "Lobed leaf old growth",
                "Gnarled spreading tree" => "Lobed leaf young",
                "Understory" => "Lobed leaf young",
                _ => "Round leaf young"
            };
            return LitForestMaterial(texture, ForestRoot + "/Canopy/" + texture + ".png", Color.white, true);
        }

        private static Material LitForestMaterial(string name, string texture, Color tint, bool cutout, bool snow = false)
        {
            string path = ForestArt + "/Leaf " + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = snow ? Required<Shader>(ForestRoot + "/SnowNeedles.shader") : Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) throw new InvalidOperationException("The URP foliage shader is missing.");
            if (!material)
            {
                material = new Material(shader) { name = name, enableInstancing = true };
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            material.SetTexture("_BaseMap", Required<Texture2D>(texture));
            material.SetColor("_BaseColor", tint);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", .14f);
            if (material.HasProperty("_Cull")) material.SetFloat("_Cull", cutout ? 0 : 2);
            if (material.HasProperty("_Cutoff")) material.SetFloat("_Cutoff", .43f);
            if (material.HasProperty("_AlphaClip")) material.SetFloat("_AlphaClip", cutout ? 1 : 0);
            if (cutout)
            {
                material.EnableKeyword("_ALPHATEST_ON");
                material.SetOverrideTag("RenderType", "TransparentCutout");
                material.renderQueue = (int)RenderQueue.AlphaTest;
            }
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
