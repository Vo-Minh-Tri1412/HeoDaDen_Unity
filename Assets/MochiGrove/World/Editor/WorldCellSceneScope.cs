using System;
using System.IO;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using MochiGrove.World.Runtime;

namespace MochiGrove.World.Editor
{
    public sealed class WorldCellSceneScope : IDisposable
    {
        private readonly bool opened;
        private readonly Scene previous;
        public Scene Scene { get; }
        public WorldCell Cell { get; }

        public WorldCellSceneScope(WorldImportSettings settings, Vector2Int coordinate)
        {
            string path = TerrainCellBaker.ScenePath(settings, coordinate);
            if (!File.Exists(path)) throw new FileNotFoundException("Cell scene is missing.", path);
            previous = SceneManager.GetActiveScene();
            Scene = SceneManager.GetSceneByPath(path);
            opened = !Scene.isLoaded;
            if (opened) Scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                if (Scene.isDirty) throw new InvalidOperationException("Save scene edits before updating surfaces: " + path);
                Cell = WorldPilotValidation.GetCell(Scene);
                if (Cell.Coordinate != coordinate || !Cell.CollisionReady)
                    throw new InvalidOperationException("Cell identity/collider is invalid: " + path);
            }
            catch { Dispose(); throw; }
        }

        public void Dispose()
        {
            if (opened && Scene.IsValid() && Scene.isLoaded) EditorSceneManager.CloseScene(Scene, true);
            if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
        }
    }
}
