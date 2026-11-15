using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using Newtonsoft.Json.Linq;
using UnityEditor;

namespace MochiGrove.World.Editor
{
    public static class GeneratedAssetLedger
    {
        public static string Hash(string path)
        {
            using var stream = File.OpenRead(path);
            using var hash = SHA256.Create();
            return BitConverter.ToString(hash.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
        }

        public static void RequireUnchanged(string receiptPath)
        {
            if (!File.Exists(receiptPath))
                return;
            var receipt = JObject.Parse(File.ReadAllText(receiptPath));
            foreach (var record in (JArray)receipt["files"])
            {
                string path = (string)record["path"];
                if (!File.Exists(path) || Hash(path) != (string)record["sha256"])
                    throw new InvalidOperationException("Generated content was edited: " + path +
                        ". Preserve it and create a new source revision; it will not be overwritten.");
            }
        }

        public static void Save(string receiptPath, string generatedRoot, string sourceDigest, string phase)
        {
            foreach (string guid in AssetDatabase.FindAssets("", new[] { generatedRoot }))
                AssetDatabase.SaveAssetIfDirty(new UnityEngine.GUID(guid));
            var files = new JArray();
            foreach (string path in Directory.GetFiles(generatedRoot, "*", SearchOption.AllDirectories).OrderBy(p => p))
                files.Add(new JObject { ["path"] = path.Replace('\\', '/'), ["sha256"] = Hash(path) });
            var receipt = new JObject
            {
                ["schema"] = "mochigrove.generated.v1", ["sourceDigest"] = sourceDigest,
                ["phase"] = phase, ["editor"] = UnityEngine.Application.unityVersion, ["files"] = files
            };
            Directory.CreateDirectory(Path.GetDirectoryName(receiptPath));
            File.WriteAllText(receiptPath, receipt.ToString());
        }

        public static void RefreshFiles(string receiptPath, string generatedRoot, IEnumerable<string> updatedPaths)
        {
            if (!File.Exists(receiptPath)) throw new InvalidOperationException("Generated receipt is missing; build this revision first.");
            var receipt = JObject.Parse(File.ReadAllText(receiptPath));
            var files = ((JArray)receipt["files"]).ToDictionary(record => (string)record["path"], record => (JObject)record);
            string allowed = Path.GetFullPath(generatedRoot) + Path.DirectorySeparatorChar;
            foreach (string rawPath in updatedPaths.Distinct())
            {
                string path = rawPath.Replace('\\', '/');
                if (!Path.GetFullPath(path).StartsWith(allowed, StringComparison.OrdinalIgnoreCase) || !File.Exists(path))
                    throw new InvalidOperationException("Updated file is outside this generated revision or missing: " + path);
                files[path] = new JObject { ["path"] = path, ["sha256"] = Hash(path) };
            }
            receipt["files"] = new JArray(files.OrderBy(pair => pair.Key).Select(pair => pair.Value));
            File.WriteAllText(receiptPath, receipt.ToString());
        }
    }
}
