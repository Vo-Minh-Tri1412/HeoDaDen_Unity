using System;
using System.IO;
using System.Linq;
using MochiGrove.World.Runtime;
using UnityEditor;
using UnityEngine;

namespace MochiGrove.World.Editor
{
    public static class WorldSurfaceVariants
    {
        public static TerrainLayer Create(WorldImportSettings settings, TerrainSurfacePalette palette, string sourceId, string newId)
        {
            palette.Validate();
            if (string.IsNullOrWhiteSpace(newId) || newId.Any(character => !char.IsLetterOrDigit(character) && character != '_' && character != '-') ||
                palette.Surfaces.Any(surface => surface.Id == newId))
                throw new InvalidOperationException("Variant ID must be unique and contain only letters, digits, underscores or hyphens.");
            var source = palette.GetSurface(sourceId).Template;
            string path = settings.AuthoringDirectory + "/Surfaces/" + newId + ".terrainlayer";
            if (File.Exists(path)) throw new InvalidOperationException("Variant asset already exists: " + path);
            WorldAssetFiles.EnsureFolder(Path.GetDirectoryName(path));
            var layer = UnityEngine.Object.Instantiate(source);
            layer.name = newId;
            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Create world surface variant");
            int group = Undo.GetCurrentGroup();
            AssetDatabase.CreateAsset(layer, path);
            Undo.RegisterCreatedObjectUndo(layer, "Create world surface variant");
            Undo.RecordObject(palette, "Register world surface variant");
            var serialized = new SerializedObject(palette);
            var surfaces = serialized.FindProperty("surfaces");
            int index = surfaces.arraySize;
            surfaces.arraySize++;
            var entry = surfaces.GetArrayElementAtIndex(index);
            entry.FindPropertyRelative("id").stringValue = newId;
            entry.FindPropertyRelative("template").objectReferenceValue = layer;
            serialized.ApplyModifiedProperties();
            WorldAssetFiles.Save(palette);
            Undo.CollapseUndoOperations(group);
            return layer;
        }
    }
}
