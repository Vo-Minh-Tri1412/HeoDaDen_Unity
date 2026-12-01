using System;
using System.IO;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;

namespace MochiGrove.Training.Editor
{
    public static class TrainingAssetFiles
    {
        public const string Root = "Assets/MochiGrove/Training";
        public const string ModelPath = Root + "/Art/Knight/knight.glb";
        public const string Authoring = Root + "/Authoring";
        public const string Prefabs = Root + "/Prefabs";
        public const string ScenePath = Root + "/Scenes/MeadowTraining.unity";

        public static void EnsureFolder(string path)
        {
            path = path.Replace('\\', '/');
            if (AssetDatabase.IsValidFolder(path)) return;
            int separator = path.LastIndexOf('/');
            if (separator < 0) throw new ArgumentException("Folder must be below Assets.");
            string parent = path.Substring(0, separator);
            EnsureFolder(parent);
            if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(parent, path.Substring(separator + 1))))
                throw new IOException("Could not create authoring folder: " + path);
        }

        public static T CreateOnce<T>(string path, Func<T> create) where T : UnityEngine.Object
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;
            if (File.Exists(path)) throw new IOException("An incompatible asset already occupies " + path);
            EnsureFolder(Path.GetDirectoryName(path));
            var asset = create();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        public static string Hash(string path)
        {
            using (var algorithm = SHA256.Create())
                return BitConverter.ToString(algorithm.ComputeHash(File.ReadAllBytes(path))).Replace("-", "").ToLowerInvariant();
        }

        public static void WriteEvidence(string name, string json)
        {
            string root = System.Environment.GetEnvironmentVariable("MOCHI_EVIDENCE_DIR");
            if (string.IsNullOrEmpty(root) || !Path.IsPathRooted(root)) throw new InvalidOperationException("External MOCHI_EVIDENCE_DIR required.");
            Directory.CreateDirectory(root);
            File.WriteAllText(Path.Combine(root, name), json);
        }
    }
}
