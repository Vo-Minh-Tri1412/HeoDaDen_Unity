using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MochiGrove.Environment.Editor
{
    public static class EnvironmentAssetFiles
    {
        public const string Root = "Assets/MochiGrove/Environment";
        public const string Authoring = Root + "/Authoring";
        public const string Scene = Root + "/Scenes/EnvironmentValidation.unity";
        public static void Folder(string path)
        {
            path = path.Replace('\\', '/'); if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/'); Folder(parent); AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
        public static T CreateOnce<T>(string path, Func<T> create) where T : UnityEngine.Object
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path); if (existing != null) return existing;
            if (File.Exists(path)) throw new IOException("Preserve incompatible authored asset: " + path);
            Folder(Path.GetDirectoryName(path)); var asset = create(); AssetDatabase.CreateAsset(asset, path); EditorUtility.SetDirty(asset); return asset;
        }
        public static void Edit(UnityEngine.Object target, Action<SerializedObject> edit)
        { var value = new SerializedObject(target); edit(value); value.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(target); }
        public static void Reference(UnityEngine.Object target, string field, UnityEngine.Object value) => Edit(target, s => s.FindProperty(field).objectReferenceValue = value);
        public static string Evidence()
        {
            string path = System.Environment.GetEnvironmentVariable("MOCHI_EVIDENCE_DIR");
            if (string.IsNullOrEmpty(path) || !Path.IsPathRooted(path)) throw new InvalidOperationException("Set an external MOCHI_EVIDENCE_DIR for authoring evidence.");
            Directory.CreateDirectory(path); return path;
        }
    }
}
