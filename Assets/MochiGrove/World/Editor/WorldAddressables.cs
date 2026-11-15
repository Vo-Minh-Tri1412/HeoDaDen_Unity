using System;
using MochiGrove.World.Runtime;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEngine;

namespace MochiGrove.World.Editor
{
    public static class WorldAddressables
    {
        public static AddressableAssetSettings Register(WorldImportSettings import, WorldCellCatalog catalog, TerrainSurfacePalette palette)
        {
            var settings = AddressableAssetSettingsDefaultObject.GetSettings(true);
            if (settings == null) throw new InvalidOperationException("Addressables settings could not be created.");
            var cells = Group(settings, "WorldIsland_" + import.Revision + "_Cells", BundledAssetGroupSchema.BundlePackingMode.PackSeparately);
            foreach (var cell in catalog.Cells)
            {
                string guid = cell.Scene.AssetGUID;
                var entry = settings.FindAssetEntry(guid);
                if (entry != null && entry.parentGroup != cells)
                    throw new InvalidOperationException("Cell is already owned by another Addressables group: " + cell.Id);
                entry = settings.CreateOrMoveEntry(guid, cells);
                entry.address = cell.Id;
            }
            var shared = Group(settings, "WorldIsland_" + import.Revision + "_Surfaces", BundledAssetGroupSchema.BundlePackingMode.PackTogetherByLabel);
            AddShared(settings, shared, palette.TerrainMaterial, "common");
            // Terrain implicitly references these even when no detail prototypes are authored.
            // Explicit shared entries prevent one copy in every separately packed cell scene.
            foreach (string shaderFile in new[] { "WavingGrassBillboard.shader", "WavingGrass.shader", "TerrainDetailLit.shader" })
            {
                var shader = AssetDatabase.LoadAssetAtPath<Shader>("Packages/com.unity.render-pipelines.universal/Shaders/Terrain/" + shaderFile);
                if (shader == null) throw new InvalidOperationException("Required native terrain detail shader is missing: " + shaderFile);
                AddShared(settings, shared, shader, "common");
            }
            foreach (var surface in palette.Surfaces)
            {
                AddShared(settings, shared, surface.Template, surface.Id);
                AddShared(settings, shared, surface.Template.diffuseTexture, surface.Id);
                AddShared(settings, shared, surface.Template.normalMapTexture, surface.Id);
                AddShared(settings, shared, surface.Template.maskMapTexture, surface.Id);
            }
            settings.BuildRemoteCatalog = false;
            WorldAssetFiles.Save(settings);
            foreach (var group in settings.groups)
                if (group != null && group.Name.StartsWith("WorldIsland_", StringComparison.Ordinal))
                {
                    WorldAssetFiles.Save(group);
                    foreach (var schema in group.Schemas) WorldAssetFiles.Save(schema);
                }
            return settings;
        }

        private static AddressableAssetGroup Group(AddressableAssetSettings settings, string name, BundledAssetGroupSchema.BundlePackingMode packing)
        {
            var group = settings.FindGroup(name) ?? settings.CreateGroup(name, false, false, false, null,
                typeof(BundledAssetGroupSchema), typeof(ContentUpdateGroupSchema));
            var schema = group.GetSchema<BundledAssetGroupSchema>();
            schema.BundleMode = packing;
            schema.BuildPath.SetVariableByName(settings, AddressableAssetSettings.kLocalBuildPath);
            schema.LoadPath.SetVariableByName(settings, AddressableAssetSettings.kLocalLoadPath);
            schema.IncludeInBuild = true;
            schema.UseAssetBundleCache = true;
            return group;
        }

        private static void AddShared(AddressableAssetSettings settings, AddressableAssetGroup group, UnityEngine.Object asset, string label)
        {
            if (asset == null) return; // Normal and mask maps are optional native TerrainLayer inputs.
            string path = AssetDatabase.GetAssetPath(asset);
            string guid = AssetDatabase.AssetPathToGUID(path);
            if (string.IsNullOrEmpty(guid)) throw new InvalidOperationException("Shared surface is not a persistent asset: " + asset.name);
            var entry = settings.FindAssetEntry(guid);
            if (entry != null && entry.parentGroup != group) return; // Preserve existing content ownership.
            entry = settings.CreateOrMoveEntry(guid, group);
            entry.address = "world-surface/" + guid;
            settings.AddLabel(label);
            entry.SetLabel(label, true);
        }
    }
}
