using System;
using System.IO;
using System.Linq;
using MochiGrove.World.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MochiGrove.World.Editor
{
    public static class TerrainCellBaker
    {
        public static string CellName(Vector2Int cell) => $"Cell_{cell.x:D2}_{cell.y:D2}";
        public static string ScenePath(WorldImportSettings settings, Vector2Int cell) =>
            settings.GeneratedDirectory + "/Cells/" + CellName(cell) + ".unity";

        public static WorldCellEntry Bake(WorldImportSettings settings, SourceRasterSet source,
            IslandDefinition definition, TerrainSurfacePalette palette, Vector2Int coordinate)
        {
            string name = CellName(coordinate);
            string scenePath = ScenePath(settings, coordinate);
            string dataPath = settings.GeneratedDirectory + "/Terrain/" + name + ".asset";
            if (File.Exists(scenePath) && File.Exists(dataPath))
                return Entry(definition, coordinate, scenePath);
            if (File.Exists(scenePath) || File.Exists(dataPath))
                throw new InvalidOperationException("Partial cell output retained for inspection: " + name);

            var used = source.UsedSurfaces(coordinate);
            string[] ids = used.Select(index => source.Surfaces[index]).ToArray();
            var layers = new TerrainLayer[used.Count];
            var origin = definition.CellOrigin(coordinate);
            for (int i = 0; i < layers.Length; i++)
                layers[i] = TerrainSurfaceAuthoring.CellLayer(palette.GetSurface(ids[i]), origin,
                    settings.GeneratedDirectory + "/Layers/" + name);

            var data = new TerrainData
            {
                name = name, heightmapResolution = source.CellResolution,
                alphamapResolution = settings.AlphamapResolution, baseMapResolution = 512,
                size = new Vector3((float)definition.CellSize, source.HeightRange, (float)definition.CellSize)
            };
            WorldAssetFiles.EnsureFolder(Path.GetDirectoryName(dataPath));
            // Save first so Unity persists generated alphamap textures as TerrainData sub-assets.
            AssetDatabase.CreateAsset(data, dataPath);
            data.SetHeights(0, 0, source.CellHeights(coordinate));
            data.terrainLayers = layers;
            data.SetAlphamaps(0, 0, source.CellAlphamaps(coordinate, settings.AlphamapResolution, used));
            WorldAssetFiles.Save(data);

            Scene previous = SceneManager.GetActiveScene();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);
                var root = new GameObject(name);
                root.transform.position = origin;
                var ground = Terrain.CreateTerrainGameObject(data);
                ground.name = "Terrain";
                ground.transform.SetParent(root.transform, false);
                var terrain = ground.GetComponent<Terrain>();
                terrain.drawInstanced = true;
                terrain.allowAutoConnect = false;
                terrain.heightmapPixelError = 4;
                terrain.basemapDistance = 1500;
                terrain.detailObjectDistance = 0;
                terrain.treeDistance = 0;
                terrain.materialTemplate = palette.TerrainMaterial;
                var cell = root.AddComponent<WorldCell>();
                cell.Configure(coordinate, terrain, ground.GetComponent<TerrainCollider>(), ids);
                // Authoring root for future scene-owned content; unloads with its cell.
                new GameObject("Content").transform.SetParent(root.transform, false);
                WorldAssetFiles.EnsureFolder(Path.GetDirectoryName(scenePath));
                if (!EditorSceneManager.SaveScene(scene, scenePath))
                    throw new IOException("Unity could not save cell scene: " + scenePath);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
                if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
            }
            return Entry(definition, coordinate, scenePath);
        }

        private static WorldCellEntry Entry(IslandDefinition definition, Vector2Int coordinate, string path) =>
            new WorldCellEntry(definition.IslandId + "/" + CellName(coordinate), coordinate,
                definition.CellBounds(coordinate), AssetDatabase.AssetPathToGUID(path));
    }
}
