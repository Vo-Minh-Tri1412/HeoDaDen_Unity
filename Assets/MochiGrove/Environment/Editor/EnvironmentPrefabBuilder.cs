using System;
using System.IO;
using MochiGrove.Environment.Integration;
using MochiGrove.Environment.Runtime;
using MochiGrove.Gameplay.Runtime.Actor;
using MochiGrove.Training.Runtime;
using UnityEditor;
using UnityEngine;

namespace MochiGrove.Environment.Editor
{
    public static class EnvironmentPrefabBuilder
    {
        public static GameplayActor Player(GameplayActor source) => Copy(source.gameObject, "Player", root =>
            Body(root, root.GetComponent<CharacterController>(), EnvironmentCalibrationAssets.LoadMaterial("TestBody"), false)).GetComponent<GameplayActor>();
        public static TrainingDummy Dummy(TrainingDummy source) => Copy(source.gameObject, "Dummy", root =>
            Body(root, root.GetComponentInChildren<Collider>(true), EnvironmentCalibrationAssets.LoadMaterial("TestWood"), false)).GetComponent<TrainingDummy>();
        public static TrainingAreaView Area(TrainingAreaView source) => Copy(source.gameObject, "Area", root =>
        {
            foreach (var collider in root.GetComponentsInChildren<Collider>(true))
                Body(collider.gameObject, collider, EnvironmentCalibrationAssets.LoadMaterial("TestGround"), false);
        }).GetComponent<TrainingAreaView>();
        public static EnvironmentBody Body(GameObject target, Collider geometry, EnvironmentalMaterialDefinition material, bool persistent, double initialCelsius = 20)
        {
            if (geometry == null || material == null) throw new InvalidOperationException("Authoring requires explicit thermal proxy/material.");
            var body = target.GetComponent<EnvironmentBody>(); if (body == null) body = target.AddComponent<EnvironmentBody>();
            EnvironmentAssetFiles.Edit(body, s =>
            {
                s.FindProperty("localBodyGuid").stringValue = Guid.NewGuid().ToString("D"); s.FindProperty("material").objectReferenceValue = material;
                s.FindProperty("geometry").objectReferenceValue = geometry; s.FindProperty("persistentSceneInstance").boolValue = persistent;
                s.FindProperty("initialCelsius").doubleValue = initialCelsius;
            });
            body.MaterialSnapshot(); body.CaptureVolume(); return body;
        }
        private static GameObject Copy(GameObject source, string name, Action<GameObject> author)
        {
            string destination = EnvironmentAssetFiles.Root + "/Prefabs/" + name + ".prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(destination); if (existing != null) return existing;
            if (File.Exists(destination)) throw new IOException("Preserve incompatible prefab: " + destination);
            EnvironmentAssetFiles.Folder(Path.GetDirectoryName(destination));
            string original = AssetDatabase.GetAssetPath(source);
            if (string.IsNullOrEmpty(original)) throw new InvalidOperationException("A saved source prefab is required.");
            var root = PrefabUtility.LoadPrefabContents(original);
            try { author(root); return PrefabUtility.SaveAsPrefabAsset(root, destination) ?? throw new IOException("Native prefab save failed."); }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
    }
}
