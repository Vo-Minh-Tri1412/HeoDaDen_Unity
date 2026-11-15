using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MochiGrove.World.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MochiGrove.World.Editor
{
    public static class TerrainPaletteUpdater
    {
        [MenuItem("MochiGrove/World Island/Apply palette and rebake distant terrain")]
        public static void ApplyPalette() => Update(true);

        [MenuItem("MochiGrove/World Island/Rebake distant terrain from authored cells")]
        public static void RebakeDistant() => Update(false);

        private static void Update(bool applyPalette)
        {
            var settings = WorldAssetFiles.Settings();
            var catalog = AssetDatabase.LoadAssetAtPath<WorldCellCatalog>(settings.GeneratedDirectory + "/CellCatalog.asset");
            if (catalog == null) throw new InvalidOperationException("Build the complete island before palette updates.");
            UpdateCells(settings, catalog.Cells.Select(cell => cell.Coordinate).ToArray(), applyPalette);
        }

        public static void UpdateCells(WorldImportSettings settings, IReadOnlyList<Vector2Int> coordinates, bool applyPalette)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode before authoring terrain.");
            if (coordinates == null || coordinates.Count == 0) throw new InvalidOperationException("Select at least one cell.");
            var source = WorldSourcePreparation.Load(settings);
            WorldIslandImporter.RequireMatchingRevision(settings, source);
            var palette = AssetDatabase.LoadAssetAtPath<TerrainSurfacePalette>(settings.AuthoringDirectory + "/SurfacePalette.asset");
            if (palette == null) throw new InvalidOperationException("Surface palette is missing.");
            palette.Validate();
            if (palette.TerrainMaterial.shader.name != "Universal Render Pipeline/Terrain/Lit")
                throw new InvalidOperationException("A custom shader requires a matching verified distant baker.");
            var catalog = AssetDatabase.LoadAssetAtPath<WorldCellCatalog>(settings.GeneratedDirectory + "/CellCatalog.asset");
            if (catalog == null) throw new InvalidOperationException("Build the complete island before palette updates.");
            var selected = coordinates.Distinct().OrderBy(cell => cell.y).ThenBy(cell => cell.x).ToArray();
            var known = new HashSet<Vector2Int>(catalog.Cells.Select(cell => cell.Coordinate));
            foreach (var coordinate in selected)
                if (!known.Contains(coordinate)) throw new InvalidOperationException("Cell is not in this catalog: " + coordinate);
            // All selected cells are checked before any layer, paint, proxy or scene is written.
            foreach (var coordinate in selected)
            {
                using var scope = new WorldCellSceneScope(settings, coordinate);
                ValidateCell(settings, palette, scope.Cell, applyPalette);
            }
            var updatedFiles = new HashSet<string>(StringComparer.Ordinal);
            try
            {
                for (int index = 0; index < selected.Length; index++)
                {
                    var coordinate = selected[index];
                    EditorUtility.DisplayProgressBar("World surfaces", TerrainCellBaker.CellName(coordinate), index / (float)selected.Length);
                    using var scope = new WorldCellSceneScope(settings, coordinate);
                    if (applyPalette) ApplyCell(settings, palette, scope.Cell);
                    TerrainProxyBaker.Bake(settings, scope.Cell);
                    if (applyPalette && !EditorSceneManager.SaveScene(scope.Scene, scope.Scene.path))
                        throw new IOException("Could not save " + scope.Scene.path);
                    CollectCellFiles(settings, scope.Cell, applyPalette, updatedFiles);
                }
                WorldAddressables.Register(settings, catalog, palette);
                GeneratedAssetLedger.RefreshFiles(settings.ReceiptPath, settings.GeneratedDirectory, updatedFiles);
                if (applyPalette) TerrainAuthoringState.MarkApplied(settings, palette, selected);
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        public static void ApplyCell(WorldImportSettings settings, TerrainSurfacePalette palette, WorldCell cell)
        {
            string[] ids = ResolveSurfaceIds(settings, palette, cell);
            var data = cell.Terrain.terrainData;
            var previous = data.terrainLayers;
            var replacements = new TerrainLayer[previous.Length];
            string directory = settings.GeneratedDirectory + "/Layers/" + TerrainCellBaker.CellName(cell.Coordinate);
            for (int i = 0; i < previous.Length; i++)
                replacements[i] = TerrainSurfaceAuthoring.CellLayer(palette.GetSurface(ids[i]), cell.Terrain.transform.position, directory);
            // Preserve order and every authored control weight; never reapply source masks here.
            Undo.RecordObject(data, "Apply world surface palette");
            data.terrainLayers = replacements;
            cell.Terrain.materialTemplate = palette.TerrainMaterial;
            cell.Configure(cell.Coordinate, cell.Terrain, cell.Collider, ids);
            WorldAssetFiles.Save(data);
            EditorSceneManager.MarkSceneDirty(cell.gameObject.scene);
        }

        public static void ValidateCell(WorldImportSettings settings, TerrainSurfacePalette palette, WorldCell cell, bool applyPalette)
        {
            palette.Validate();
            if (cell == null || !cell.CollisionReady) throw new InvalidOperationException("Cell terrain/collider is missing.");
            if ((applyPalette ? palette.TerrainMaterial : cell.Terrain.materialTemplate)?.shader?.name != "Universal Render Pipeline/Terrain/Lit")
                throw new InvalidOperationException("The distant baker requires native URP Terrain Lit.");
            ResolveSurfaceIds(settings, palette, cell);
        }

        public static string[] ResolveSurfaceIds(WorldImportSettings settings, TerrainSurfacePalette palette, WorldCell cell)
        {
            var previous = cell.Terrain.terrainData.terrainLayers;
            var ids = new string[previous.Length];
            var unique = new HashSet<string>(StringComparer.Ordinal);
            string directory = settings.GeneratedDirectory + "/Layers/" + TerrainCellBaker.CellName(cell.Coordinate);
            for (int i = 0; i < previous.Length; i++)
            {
                if (previous[i] == null) throw new InvalidOperationException("Cell contains a missing TerrainLayer.");
                string id = null;
                foreach (var surface in palette.Surfaces)
                    if (surface.Template == previous[i]) { id = surface.Id; break; }
                if (id == null)
                {
                    string layerPath = AssetDatabase.GetAssetPath(previous[i]);
                    if (!layerPath.StartsWith(directory + "/", StringComparison.Ordinal))
                        throw new InvalidOperationException("Add this layer to SurfacePalette before applying: " + layerPath);
                    id = Path.GetFileNameWithoutExtension(layerPath);
                }
                if (!unique.Add(id)) throw new InvalidOperationException("Duplicate surface in cell: " + id + ". Use a distinct variant ID.");
                palette.GetSurface(id);
                ids[i] = id;
            }
            return ids;
        }

        private static void CollectCellFiles(WorldImportSettings settings, WorldCell cell, bool applyPalette, ISet<string> files)
        {
            void Add(string path) { files.Add(path); if (File.Exists(path + ".meta")) files.Add(path + ".meta"); }
            foreach (string suffix in new[] { "_Mesh.asset", "_Albedo.asset", ".mat" }) Add(TerrainProxyBaker.AssetPath(settings, cell.Coordinate, suffix));
            if (!applyPalette) return;
            Add(cell.gameObject.scene.path);
            Add(AssetDatabase.GetAssetPath(cell.Terrain.terrainData));
            foreach (var layer in cell.Terrain.terrainData.terrainLayers) Add(AssetDatabase.GetAssetPath(layer));
        }

        [MenuItem("MochiGrove/World Island/Open selected cell for authoring")]
        public static void OpenSelectedCell()
        {
            string path = AssetDatabase.GetAssetPath(Selection.activeObject);
            var settings = WorldAssetFiles.Settings();
            if (!path.StartsWith(settings.GeneratedDirectory + "/Cells/", StringComparison.Ordinal) || !path.EndsWith(".unity", StringComparison.Ordinal))
                throw new InvalidOperationException("Select a cell scene under Generated/" + settings.Revision + "/Cells.");
            var scene = SceneManager.GetSceneByPath(path);
            if (!scene.isLoaded) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            var cell = WorldPilotValidation.GetCell(scene);
            for (int i = 0; i < SceneManager.sceneCount; i++)
                foreach (var root in SceneManager.GetSceneAt(i).GetRootGameObjects())
                    foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>())
                        if (renderer.name == TerrainCellBaker.CellName(cell.Coordinate))
                            SceneVisibilityManager.instance.Hide(renderer.gameObject, true);
            Selection.activeGameObject = cell.Terrain.gameObject;
            var bounds = cell.Terrain.terrainData.bounds;
            bounds.center += cell.Terrain.transform.position;
            SceneView.lastActiveSceneView?.Frame(bounds, true);
        }
    }
}
