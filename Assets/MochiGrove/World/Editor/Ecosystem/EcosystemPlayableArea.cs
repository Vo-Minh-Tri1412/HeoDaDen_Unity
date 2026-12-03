using System;
using System.IO;
using System.Linq;
using MochiGrove.World.Runtime;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MochiGrove.World.Editor.Ecosystem
{
    public static class EcosystemPlayableArea
    {
        public const string Output = "Assets/MochiGrove/World/Generated/Ecosystem/PlayableV005";
        private const string SettingsPath = "Assets/MochiGrove/World/Authoring/v005/ImportSettings.asset";
        // Source coordinates are retained for all relief, scatter and paint evaluations.
        private static readonly Vector2 SourceCentre = new Vector2(2746f, -556f);
        private const float Size = 1280f;
        private const int Resolution = 513;

        /// <summary>Bakes the approved crop into the active, empty authoring scene.</summary>
        public static (IslandDefinition Definition, WorldCell Cell) Bake(bool reset)
        {
            var settings = AssetDatabase.LoadAssetAtPath<WorldImportSettings>(SettingsPath)
                ?? throw new FileNotFoundException(SettingsPath);
            var source = WorldSourcePreparation.Load(settings);
            var material = AssetDatabase.LoadAssetAtPath<Material>(settings.AuthoringDirectory + "/Terrain.mat")
                ?? throw new InvalidDataException("Missing v005 terrain material.");

            WorldAssetFiles.EnsureFolder(Output);
            var definition = WorldAssetFiles.CreateOnce(Output + "/Island.asset", ScriptableObject.CreateInstance<IslandDefinition>);
            definition.Configure("island-v005-east-edge", 1, Resolution, Size / (Resolution - 1.0), source.HeightBase, source.HeightRange);
            WorldAssetFiles.Save(definition);
            var data = WorldAssetFiles.CreateOnce(Output + "/Terrain.asset", () => new TerrainData());
            data.heightmapResolution = Resolution;
            data.alphamapResolution = 256;
            data.baseMapResolution = 512;
            data.size = new Vector3(Size, source.HeightRange, Size);

            var ground = Terrain.CreateTerrainGameObject(data);
            ground.name = "v005 Eastern Forest edge";
            var origin = definition.CellOrigin(Vector2Int.zero);
            ground.transform.position = origin + new Vector3(SourceCentre.x, 0f, SourceCentre.y);
            var terrain = ground.GetComponent<Terrain>();
            terrain.drawInstanced = true;
            terrain.allowAutoConnect = false;
            terrain.heightmapPixelError = 6f;
            terrain.materialTemplate = material;

            var plan = ScriptableObject.CreateInstance<EcosystemWorldPlan>();
            try
            {
                // This crop crosses the Forest and Meadow source masks. The island plan uses all profiles.
                plan.profiles = EcosystemDefaults.EnsureProfiles(reset).Take(2).ToList();
                plan.detailCellMetres = 4f;
                plan.treeDistance = 380f;
                plan.detailDistance = 60f;
                var counts = EcosystemWorldBake.BakeCell(plan, terrain, source, Output + "/Layers");
                Debug.Log("[ENV3] Baked playable v005 forest edge. " +
                    string.Join(", ", counts.Select(entry => $"{entry.Key}={entry.Value}")));
            }
            finally
            {
                Object.DestroyImmediate(plan);
            }

            terrain.treeBillboardDistance = 180f;
            terrain.treeMaximumFullLODCount = 1500;
            terrain.detailObjectDensity = 0.6f;
            terrain.basemapDistance = 320f;
            WorldAssetFiles.Save(data);
            ground.transform.position = origin;
            var collider = ground.GetComponent<TerrainCollider>();
            var colliderData = new SerializedObject(collider);
            colliderData.FindProperty("m_EnableTreeColliders").boolValue = true;
            colliderData.ApplyModifiedPropertiesWithoutUndo();
            var cell = ground.AddComponent<WorldCell>();
            cell.Configure(Vector2Int.zero, terrain, collider, EcosystemGroundPainter.PhysicalSurfaces);
            return (definition, cell);
        }
    }
}
