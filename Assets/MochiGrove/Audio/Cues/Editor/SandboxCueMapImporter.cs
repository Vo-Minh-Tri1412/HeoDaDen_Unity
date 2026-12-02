using System;
using System.IO;
using System.Linq;
using MochiGrove.PlayerFoundation.Runtime;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace MochiGrove.Audio.Cues.Editor
{
    // A7 owns the source files and their import metadata. Bake only our cue table once Unity has imported the clips.
    internal sealed class SandboxCueMapImporter : AssetPostprocessor
    {
        private const string Root = "Assets/MochiGrove/Audio/";
        private const string Map = Root + "cue-map.json";
        private const string Table = Root + "Cues/SandboxCues.asset";

        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom,
            bool didDomainReload)
        {
            if (!didDomainReload && !imported.Concat(moved).Any(path => path == Map || path.StartsWith(Root + "Clips/", StringComparison.Ordinal))) return;
            EditorApplication.delayCall -= WireImportedClips;
            EditorApplication.delayCall += WireImportedClips;
        }

        [MenuItem("MochiGrove/Audio/Bind Sandbox Cue Map")]
        public static void WireImportedClips()
        {
            if (!File.Exists(Map)) return;
            var table = AssetDatabase.LoadAssetAtPath<FoundationAudioCueTable>(Table);
            if (!table) return;
            var map = JObject.Parse(File.ReadAllText(Map));
            if (map.Value<int>("schema_version") != 1 || map.Value<string>("path_base") != Root ||
                map["cues"] is not JObject entries)
            {
                Debug.LogError("Unsupported sandbox audio cue-map format.", table);
                return;
            }

            var authoring = new SerializedObject(table);
            var rows = authoring.FindProperty("cues");
            int unresolved = 0;
            for (int i = 0; i < rows.arraySize; i++)
            {
                var row = rows.GetArrayElementAtIndex(i);
                string id = row.FindPropertyRelative("id").stringValue;
                if (entries[id]?["clips"] is not JArray paths || paths.Count == 0) continue;
                var clips = paths.Values<string>()
                    .Where(path => path != null && path.StartsWith("Clips/", StringComparison.Ordinal) &&
                        !path.Contains("..", StringComparison.Ordinal) && !path.Contains('\\'))
                    .Select(path => AssetDatabase.LoadAssetAtPath<AudioClip>(Root + path))
                    .Where(clip => clip)
                    .ToArray();
                if (clips.Length != paths.Count) { unresolved++; continue; }
                var destination = row.FindPropertyRelative("clips");
                if (destination.arraySize != clips.Length) destination.arraySize = clips.Length;
                for (int j = 0; j < clips.Length; j++)
                    if (destination.GetArrayElementAtIndex(j).objectReferenceValue != clips[j])
                        destination.GetArrayElementAtIndex(j).objectReferenceValue = clips[j];
            }
            if (authoring.ApplyModifiedPropertiesWithoutUndo()) AssetDatabase.SaveAssetIfDirty(table);
            if (unresolved > 0)
                Debug.LogWarning($"Sandbox cue map has {unresolved} rows with audio that has not imported.", table);
        }
    }
}
