using System;
using System.IO;
using System.Linq;
using MochiGrove.Environment.Integration;
using MochiGrove.Training.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MochiGrove.Environment.Editor
{
    public static class EnvironmentVerificationAuthoring
    {
        public static void Attach()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlaying || scene.path != EnvironmentAssetFiles.Scene) throw new InvalidOperationException("Open owned calibration scene in Edit Mode.");
            var entry = scene.GetRootGameObjects().Select(root => root.GetComponent<TrainingEntry>()).Single(item => item != null);
            var verification = entry.GetComponent<EnvironmentPlayerVerification>(); if (verification == null) verification = entry.gameObject.AddComponent<EnvironmentPlayerVerification>();
            EnvironmentAssetFiles.Reference(verification, "entry", entry);
            var bodies = entry.GetComponentsInChildren<EnvironmentBody>(true);
            EnvironmentAssetFiles.Reference(verification, "water", bodies.Single(body => body.name == "WaterPhaseVolume"));
            EnvironmentAssetFiles.Reference(verification, "coldDevice", entry.GetComponentsInChildren<EnvironmentThermalEmitter>(true).Single(source => source.name == "NonMagicColdSource"));
            EnvironmentAssetFiles.Reference(verification, "benchmarkBodyPrefab", BenchmarkPrefab());
            EnvironmentAssetFiles.Reference(verification, "benchmarkSource", EnvironmentCalibrationAssets.Source("BenchmarkCold", -100, 600));
            // Capacity includes contact halos; the nominal load still records actual nodes >=16,384.
            EnvironmentAssetFiles.Edit(EnvironmentCalibrationAssets.Simulation(), s => s.FindProperty("maximumActiveNodes").intValue = 32768);
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
        }
        private static GameObject BenchmarkPrefab()
        {
            string path = EnvironmentAssetFiles.Root + "/Prefabs/BenchmarkBody.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path); if (existing != null) return existing;
            if (File.Exists(path)) throw new IOException("Preserve incompatible benchmark prefab.");
            EnvironmentAssetFiles.Folder(Path.GetDirectoryName(path)); var root = GameObject.CreatePrimitive(PrimitiveType.Cube); root.name = "BenchmarkBody"; root.transform.localScale = Vector3.one * 0.2f;
            try
            {
                EnvironmentPrefabBuilder.Body(root, root.GetComponent<Collider>(), EnvironmentCalibrationAssets.LoadMaterial("TestBody"), false);
                return PrefabUtility.SaveAsPrefabAsset(root, path) ?? throw new IOException("Native benchmark prefab save failed.");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }
    }
}
