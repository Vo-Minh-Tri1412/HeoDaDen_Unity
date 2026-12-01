using System;
using MochiGrove.Environment.Integration;
using MochiGrove.Environment.Runtime;
using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.Training.Runtime;
using MochiGrove.World.Runtime;
using UnityEditor;
using UnityEngine;

namespace MochiGrove.Environment.Editor
{
    public static class EnvironmentCalibrationAssets
    {
        public static EnvironmentalMaterialDefinition Material(string id, double capacity, double conductivity, bool phase = false)
        {
            return EnvironmentAssetFiles.CreateOnce(EnvironmentAssetFiles.Authoring + "/Materials/" + id + ".asset", () =>
            {
                var value = ScriptableObject.CreateInstance<EnvironmentalMaterialDefinition>(); value.name = id;
                EnvironmentAssetFiles.Edit(value, s =>
                {
                    s.FindProperty("materialId").stringValue = id; s.FindProperty("volumetricHeatCapacity").doubleValue = capacity;
                    s.FindProperty("conductivity").doubleValue = conductivity; s.FindProperty("phaseTransition").boolValue = phase;
                    s.FindProperty("transitionCelsius").doubleValue = 0; s.FindProperty("latentEnergyPerCubicMetre").doubleValue = 10000;
                    s.FindProperty("liquidHeatCapacity").doubleValue = 4000;
                    s.FindProperty("provenance").stringValue = "Agent-authored calibration fixture. SI units; not canonical material/worldbuilding data.";
                }); value.Snapshot(); return value;
            });
        }
        public static ThermalSourceProfile Source(string name, double power, double seconds)
        {
            return EnvironmentAssetFiles.CreateOnce(EnvironmentAssetFiles.Authoring + "/Sources/" + name + ".asset", () =>
            {
                var value = ScriptableObject.CreateInstance<ThermalSourceProfile>(); value.name = name;
                EnvironmentAssetFiles.Edit(value, s => { s.FindProperty("wattsPerCubicMetre").doubleValue = power; s.FindProperty("influenceRadius").floatValue = 1.5f; s.FindProperty("maximumSeconds").doubleValue = seconds; });
                value.Snapshot(); return value;
            });
        }
        public static EnvironmentalSimulationProfile Simulation() => EnvironmentAssetFiles.CreateOnce(EnvironmentAssetFiles.Authoring + "/Simulation.asset", () => ScriptableObject.CreateInstance<EnvironmentalSimulationProfile>());
        public static EnvironmentalMaterialDefinition LoadMaterial(string id) => AssetDatabase.LoadAssetAtPath<EnvironmentalMaterialDefinition>(EnvironmentAssetFiles.Authoring + "/Materials/" + id + ".asset");
        public static void BuildMaterials()
        {
            Material("TestGround", 100000, 0.5); Material("TestRock", 10000, 2); Material("TestWood", 3000, 0.2);
            Material("TestMetal", 10000, 20); Material("TestWater", 2000, 0.6, true); Material("TestAir", 1200, 0.026); Material("TestBody", 8000, 0.4);
            Source("DrawnCold", -1000000, 10); Source("ColdDevice", -1000000, 600); Source("HeatDevice", 200000, 600); Simulation();
        }
        public static TerrainMaterialBinding Mapping()
        {
            var palette = AssetDatabase.LoadAssetAtPath<TerrainSurfacePalette>("Assets/MochiGrove/World/Authoring/v004/SurfacePalette.asset");
            if (palette == null) throw new InvalidOperationException("Existing world SurfacePalette asset missing.");
            return EnvironmentAssetFiles.CreateOnce(EnvironmentAssetFiles.Authoring + "/TerrainPhysicalMapping.asset", () =>
            {
                var value = ScriptableObject.CreateInstance<TerrainMaterialBinding>(); value.name = "TerrainPhysicalMapping";
                EnvironmentAssetFiles.Edit(value, s =>
                {
                    s.FindProperty("air").objectReferenceValue = LoadMaterial("TestAir"); s.FindProperty("calibrationDataOnly").boolValue = true;
                    var entries = s.FindProperty("surfaces"); entries.arraySize = palette.Surfaces.Count;
                    for (int i = 0; i < palette.Surfaces.Count; ++i)
                    {
                        var entry = entries.GetArrayElementAtIndex(i); entry.FindPropertyRelative("surfaceId").stringValue = palette.Surfaces[i].Id;
                        // Deliberately uniform test ground: visual biome labels do not imply physical chemistry.
                        entry.FindPropertyRelative("material").objectReferenceValue = LoadMaterial("TestGround");
                    }
                }); value.Validate(); return value;
            });
        }
        public static TrainingDefinition Definition()
        {
            var original = AssetDatabase.LoadAssetAtPath<TrainingDefinition>("Assets/MochiGrove/Training/Authoring/MeadowTraining.asset");
            if (original == null) throw new InvalidOperationException("Existing training definition missing.");
            return EnvironmentAssetFiles.CreateOnce(EnvironmentAssetFiles.Authoring + "/EnvironmentTraining.asset", () =>
            {
                var value = UnityEngine.Object.Instantiate(original); value.name = "EnvironmentTraining";
                EnvironmentAssetFiles.Edit(value, s => s.FindProperty("trainingId").stringValue = "environment-calibration-v1");
                EnvironmentAssetFiles.Reference(value, "playerPrefab", EnvironmentPrefabBuilder.Player(original.Player));
                EnvironmentAssetFiles.Reference(value, "dummyPrefab", EnvironmentPrefabBuilder.Dummy(original.Dummy));
                EnvironmentAssetFiles.Reference(value, "areaPrefab", EnvironmentPrefabBuilder.Area(original.Area));
                value.Validate(); return value;
            });
        }
        public static void ConfigureHost(EnvironmentWorldHost host)
        {
            EnvironmentAssetFiles.Reference(host, "simulationProfile", Simulation()); EnvironmentAssetFiles.Reference(host, "terrainMapping", Mapping());
            var ability = AssetDatabase.LoadAssetAtPath<ProjectileAbilityDefinition>("Assets/MochiGrove/Training/Authoring/IceAbility.asset");
            if (ability == null) throw new InvalidOperationException("Existing projectile definition missing.");
            EnvironmentAssetFiles.Edit(host, s =>
            {
                var entries = s.FindProperty("projectileInfluences"); entries.arraySize = 1;
                entries.GetArrayElementAtIndex(0).FindPropertyRelative("abilityId").stringValue = ability.Snapshot().Id;
                entries.GetArrayElementAtIndex(0).FindPropertyRelative("source").objectReferenceValue = Source("DrawnCold", -1000000, 10);
            });
        }
    }
}
