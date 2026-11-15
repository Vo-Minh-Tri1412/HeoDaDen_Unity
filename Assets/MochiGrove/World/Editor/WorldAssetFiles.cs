using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MochiGrove.World.Editor
{
    public static class WorldAssetFiles
    {
        public const string AuthoringRoot = "Assets/MochiGrove/World/Authoring/v004";
        public const string DefaultSettingsPath = AuthoringRoot + "/ImportSettings.asset";

        public static void EnsureFolder(string path)
        {
            path = path.Replace('\\', '/');
            if (AssetDatabase.IsValidFolder(path)) return;
            if (!path.StartsWith("Assets/MochiGrove/World/", StringComparison.Ordinal))
                throw new InvalidOperationException("Refusing an asset folder outside this subsystem: " + path);
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        public static T CreateOnce<T>(string path, Func<T> factory) where T : UnityEngine.Object
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;
            if (File.Exists(path)) throw new InvalidOperationException("Asset exists with unexpected type: " + path);
            EnsureFolder(Path.GetDirectoryName(path));
            var value = factory();
            AssetDatabase.CreateAsset(value, path);
            return value;
        }

        public static void Save(UnityEngine.Object asset)
        {
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssetIfDirty(asset);
        }

        public static WorldImportSettings Settings()
        {
            if (Selection.activeObject is WorldImportSettings selected) return selected;
            return CreateOnce(DefaultSettingsPath, ScriptableObject.CreateInstance<WorldImportSettings>);
        }
    }
}
