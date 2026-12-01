using System;
using MochiGrove.World.Runtime.EnvironmentCorridor;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEngine;

namespace MochiGrove.World.Editor.EnvironmentCorridor
{
    public static partial class CorridorBaker
    {
        private const string GroupName = "WorldIsland_v004_Corridor";

        private static AddressableAssetGroup ContentGroup()
        {
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            if (!settings) throw new InvalidOperationException("Import the world's Addressables before baking the corridor.");
            var group = settings.FindGroup(GroupName) ?? settings.CreateGroup(GroupName, false, false, false, null,
                typeof(BundledAssetGroupSchema), typeof(ContentUpdateGroupSchema));
            var schema = group.GetSchema<BundledAssetGroupSchema>();
            if (!schema) throw new InvalidOperationException("The corridor needs its bundle group schema.");
            schema.BundleMode = BundledAssetGroupSchema.BundlePackingMode.PackSeparately;
            schema.BuildPath.SetVariableByName(settings, AddressableAssetSettings.kLocalBuildPath);
            schema.LoadPath.SetVariableByName(settings, AddressableAssetSettings.kLocalLoadPath);
            schema.IncludeInBuild = true;
            WorldAssetFiles.Save(schema);
            return group;
        }

        private static CorridorCellArt RegisterContent(AddressableAssetGroup group, Vector2Int cell, GameObject prefab)
        {
            string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(prefab));
            var prior = group.Settings.FindAssetEntry(guid);
            if (prior != null && prior.parentGroup != group)
                throw new InvalidOperationException($"Corridor cell {cell} already belongs to another Addressables group.");
            var entry = group.Settings.CreateOrMoveEntry(guid, group);
            entry.address = $"world-corridor/{cell.x}_{cell.y}";
            return new CorridorCellArt(cell, guid);
        }
    }
}