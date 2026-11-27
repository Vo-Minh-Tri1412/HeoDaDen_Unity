using System;
using MochiGrove.Environment.Integration;
using MochiGrove.Gameplay.Runtime.Damage;
using MochiGrove.World.Runtime;
using UnityEditor;
using UnityEngine;

namespace MochiGrove.Environment.Editor
{
    public static class EnvironmentFixtureBuilder
    {
        public static EnvironmentFixtureSet Build(EnvironmentWorldHost host, Vector2 site)
        {
            var root = new GameObject("EnvironmentalCalibrationContent"); root.transform.SetParent(host.transform, false);
            var fixtures = new EnvironmentFixtureSet { Root = root.transform };
            fixtures.Water = Box(root.transform, "WaterPhaseVolume", site + new Vector2(-3, 12), new Vector3(1.5f, 0.4f, 1.5f), "TestWater", 1, true, host);
            Box(root.transform, "WoodResponse", site + new Vector2(4, 15), Vector3.one, "TestWood", 20, false, host);
            Box(root.transform, "MetalResponse", site + new Vector2(7, 15), Vector3.one, "TestMetal", 20, false, host);
            Box(root.transform, "RockResponse", site + new Vector2(10, 15), Vector3.one, "TestRock", 20, false, host);
            Box(root.transform, "HotContactBody", site + new Vector2(-6, 16), Vector3.one, "TestMetal", 100, false, host);
            Box(root.transform, "CoolContactBody", site + new Vector2(-5, 16), Vector3.one, "TestRock", 20, false, host);
            Box(root.transform, "ThermalOccluder", site + new Vector2(5, 21), new Vector3(3, 3, 0.2f), "TestWood", 20, false, host);
            Box(root.transform, "OccludedReceiver", site + new Vector2(5, 24), Vector3.one, "TestMetal", 20, false, host);
            fixtures.Heat = Emitter(root.transform, "NonMagicHeatSource", site + new Vector2(4, 15), host, "HeatDevice", 200000);
            fixtures.Cold = Emitter(root.transform, "NonMagicColdSource", site + new Vector2(-3, 12), host, "ColdDevice", -1000000);
            var receiver = fixtures.Water.gameObject.AddComponent<HealthReceiver>();
            fixtures.Damage = fixtures.Water.gameObject.AddComponent<EnvironmentDamagePolicy>();
            EnvironmentAssetFiles.Reference(fixtures.Damage, "host", host); EnvironmentAssetFiles.Reference(fixtures.Damage, "body", fixtures.Water);
            EnvironmentAssetFiles.Reference(fixtures.Damage, "receiver", receiver);
            return fixtures;
        }
        private static EnvironmentBody Box(Transform parent, string name, Vector2 xz, Vector3 size, string material, double initialCelsius, bool trigger, EnvironmentWorldHost host)
        {
            var value = GameObject.CreatePrimitive(PrimitiveType.Cube); value.name = name; value.transform.SetParent(parent, false);
            value.transform.position = new Vector3(xz.x, Height(xz) + size.y * 0.5f + 0.05f, xz.y); value.transform.localScale = size;
            var collider = value.GetComponent<BoxCollider>(); collider.isTrigger = trigger;
            value.GetComponent<Renderer>().sharedMaterial = Visual("CalibrationSolid");
            var body = EnvironmentPrefabBuilder.Body(value, collider, EnvironmentCalibrationAssets.LoadMaterial(material), true, initialCelsius);
            var presentation = value.AddComponent<EnvironmentBodyPresenter>(); EnvironmentAssetFiles.Reference(presentation, "host", host); EnvironmentAssetFiles.Reference(presentation, "body", body);
            EnvironmentAssetFiles.Edit(presentation, s => { var items = s.FindProperty("renderers"); items.arraySize = 1; items.GetArrayElementAtIndex(0).objectReferenceValue = value.GetComponent<Renderer>(); });
            return body;
        }
        private static EnvironmentThermalEmitter Emitter(Transform parent, string name, Vector2 xz, EnvironmentWorldHost host, string sourceName, double power)
        {
            var value = GameObject.CreatePrimitive(PrimitiveType.Sphere); value.name = name; value.transform.SetParent(parent, false);
            value.transform.position = new Vector3(xz.x, Height(xz) + 1.1f, xz.y); value.transform.localScale = Vector3.one * 0.15f;
            UnityEngine.Object.DestroyImmediate(value.GetComponent<Collider>()); value.GetComponent<Renderer>().sharedMaterial = Visual(power < 0 ? "ColdIndicator" : "HeatIndicator");
            var exclusion = value.AddComponent<EnvironmentExclusion>(); EnvironmentAssetFiles.Edit(exclusion, s => s.FindProperty("reason").stringValue = "Debug source indicator only; no material volume implied.");
            var emitter = value.AddComponent<EnvironmentThermalEmitter>(); EnvironmentAssetFiles.Reference(emitter, "host", host);
            EnvironmentAssetFiles.Reference(emitter, "profile", EnvironmentCalibrationAssets.Source(sourceName, power, 600));
            EnvironmentAssetFiles.Edit(emitter, s => { s.FindProperty("sourceGuid").stringValue = Guid.NewGuid().ToString("D"); s.FindProperty("emitting").boolValue = false; });
            return emitter;
        }
        public static float Height(Vector2 point)
        {
            var catalog = AssetDatabase.LoadAssetAtPath<WorldCellCatalog>("Assets/MochiGrove/World/Generated/v004/CellCatalog.asset");
            if (catalog == null || !catalog.Definition.TryGetCell(new Vector3(point.x, 0, point.y), out var cell)) throw new InvalidOperationException("Fixture point outside island.");
            var island = catalog.Definition; var origin = island.CellOrigin(cell);
            var terrain = AssetDatabase.LoadAssetAtPath<TerrainData>($"Assets/MochiGrove/World/Generated/v004/Terrain/Cell_{cell.x:D2}_{cell.y:D2}.asset");
            if (terrain == null) throw new InvalidOperationException("Fixture terrain is missing.");
            return origin.y + terrain.GetInterpolatedHeight((point.x - origin.x) / (float)island.CellSize, (point.y - origin.z) / (float)island.CellSize);
        }
        private static Material Visual(string name)
        {
            return EnvironmentAssetFiles.CreateOnce(EnvironmentAssetFiles.Authoring + "/Visuals/" + name + ".mat", () =>
            {
                var shader = Shader.Find("Universal Render Pipeline/Unlit"); if (shader == null) throw new InvalidOperationException("URP Unlit missing.");
                var value = new Material(shader) { name = name }; value.SetColor("_BaseColor", name == "ColdIndicator" ? Color.cyan : name == "HeatIndicator" ? new Color(1, 0.25f, 0) : Color.gray); return value;
            });
        }
    }
}
