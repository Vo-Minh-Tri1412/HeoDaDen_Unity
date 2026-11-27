using System;
using System.IO;
using System.Linq;
using MochiGrove.Environment.Integration;
using MochiGrove.Training.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MochiGrove.Environment.Editor
{
    public static class EnvironmentReadabilityScene
    {
        [MenuItem("MochiGrove/Environment/Improve calibration readability")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode before editing calibration presentation.");
            string evidence = EnvironmentAssetFiles.Evidence();
            foreach (string path in new[] { EnvironmentAssetFiles.Scene, EnvironmentAssetFiles.Root + "/Prefabs/Player.prefab", EnvironmentAssetFiles.Root + "/Prefabs/Dummy.prefab", EnvironmentAssetFiles.Root + "/Prefabs/Area.prefab" })
            {
                string backup = Path.Combine(evidence, "BeforeNativeAuthoring", path); if (File.Exists(backup)) continue;
                Directory.CreateDirectory(Path.GetDirectoryName(backup)); File.Copy(path, backup); File.Copy(path + ".meta", backup + ".meta");
            }
            EnvironmentReadabilityAssets.Prepare(); EnvironmentReadabilityPrefabs.Apply();
            var scene = EditorSceneManager.OpenScene(EnvironmentAssetFiles.Scene);
            var entry = scene.GetRootGameObjects().Select(root => root.GetComponent<TrainingEntry>()).Single(value => value != null);
            var host = entry.Environment;
            var content = (Transform)new SerializedObject(host).FindProperty("sceneContent").objectReferenceValue;
            if (content == null || entry.View.Camera == null) throw new InvalidOperationException("Authored content/camera binding required.");
            var bodies = content.GetComponentsInChildren<EnvironmentBody>(true);
            foreach (var body in bodies)
            {
                string material, title;
                switch (body.name)
                {
                    case "WaterPhaseVolume": material = "LiquidWater"; title = "NƯỚC → BĂNG"; break;
                    case "WoodResponse": material = "Wood"; title = "GỖ"; break;
                    case "MetalResponse": material = "Metal"; title = "KIM LOẠI"; break;
                    case "RockResponse": material = "Rock"; title = "ĐÁ"; break;
                    case "HotContactBody": material = "Metal"; title = "NÓNG → LẠNH"; break;
                    case "CoolContactBody": material = "Rock"; title = null; break;
                    case "ThermalOccluder": material = "Wood"; title = "TƯỜNG CHẮN"; break;
                    case "OccludedReceiver": material = "Metal"; title = "VẬT SAU TƯỜNG"; break;
                    default: throw new InvalidOperationException("Review new calibration content before applying presentation: " + body.name);
                }
                var renderer = body.GetComponent<Renderer>(); if (renderer == null) throw new InvalidOperationException("Explicit fixture renderer required.");
                renderer.sharedMaterial = EnvironmentReadabilityAssets.Load(material);
                if (title != null) Label(body.transform, title, entry.View.Camera, renderer.bounds.max.y + 0.65f);
                if (body.name == "WaterPhaseVolume") Water(body, renderer, host);
            }
            EnvironmentCourtyardVisual.Apply(content, entry.Definition.SiteXZ); EnvironmentReadabilityUI.Apply(entry);
            EnvironmentCoverage.ValidateMatterHierarchy(content);
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
            File.WriteAllText(Path.Combine(evidence, "native-readability-authoring.txt"), "Updated calibration scene/prefabs via native Unity APIs. Original GUIDs retained. TerrainData/heightmaps/masks unchanged.4verified CC0 Patch colour textures; locally authored replaceable frost presentation.\n");
            Debug.Log("[Environment] Calibration readability updated: labelled/textured fixtures, visible frost flight/impact, drawing feedback and material credits.");
        }
        private static void Water(EnvironmentBody body, Renderer renderer, EnvironmentWorldHost host)
        {
            var phase = body.GetComponent<EnvironmentPhasePresentation>(); if (phase == null) phase = body.gameObject.AddComponent<EnvironmentPhasePresentation>();
            EnvironmentAssetFiles.Reference(phase, "host", host); EnvironmentAssetFiles.Reference(phase, "body", body); EnvironmentAssetFiles.Reference(phase, "surface", renderer);
            EnvironmentAssetFiles.Reference(phase, "liquidAppearance", EnvironmentReadabilityAssets.Load("LiquidWater"));
            EnvironmentAssetFiles.Reference(phase, "solidAppearance", EnvironmentReadabilityAssets.Load("FrozenWater"));
            var colour = body.GetComponent<EnvironmentBodyPresenter>();
            // Phase appearance owns this renderer; a temperature property block would override
            // both authored material colours and make liquid look frozen before its phase changes.
            colour.enabled = false;
        }
        private static void Label(Transform body, string title, Camera camera, float y)
        {
            var root = body.Find("MaterialLabel"); if (root == null) { root = new GameObject("MaterialLabel").transform; root.SetParent(body, false); }
            root.position = new Vector3(body.position.x + (body.name == "HotContactBody" ? 0.5f : 0), y, body.position.z);
            root.rotation = camera.transform.rotation;
            root.localScale = new Vector3(1 / body.lossyScale.x, 1 / body.lossyScale.y, 1 / body.lossyScale.z);
            var text = root.GetComponent<TextMesh>(); if (text == null) text = root.gameObject.AddComponent<TextMesh>();
            text.text = title; text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); text.fontSize = 64; text.characterSize = 0.065f; text.fontStyle = FontStyle.Bold;
            text.anchor = TextAnchor.MiddleCenter; text.alignment = TextAlignment.Center; text.color = Color.white;
            root.GetComponent<MeshRenderer>().sharedMaterial = text.font.material;
            var billboard = root.GetComponent<EnvironmentBillboardLabel>(); if (billboard == null) billboard = root.gameObject.AddComponent<EnvironmentBillboardLabel>();
            EnvironmentAssetFiles.Reference(billboard, "view", camera);
            var marker = root.GetComponent<EnvironmentExclusion>(); if (marker == null) marker = root.gameObject.AddComponent<EnvironmentExclusion>();
            EnvironmentAssetFiles.Edit(marker, fields => fields.FindProperty("reason").stringValue = "Presentation-only material label. No physical volume or heat source.");
        }
    }
}
