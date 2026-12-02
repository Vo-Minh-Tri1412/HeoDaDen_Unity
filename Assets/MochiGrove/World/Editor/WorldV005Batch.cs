using System;
using UnityEditor;
using UnityEngine;

namespace MochiGrove.World.Editor
{
    /// <summary>
    /// Batch entry points for the v005 island. The interactive menu commands resolve their import settings from the
    /// current Selection (falling back to v004), so batch runs must select the v005 settings explicitly first.
    /// </summary>
    public static class WorldV005Batch
    {
        private const string SettingsPath = "Assets/MochiGrove/World/Authoring/v005/ImportSettings.asset";
        private const string BootstrapScene = "Assets/MochiGrove/World/Generated/v004/WorldIsland.unity";

        /// <summary>-executeMethod MochiGrove.World.Editor.WorldV005Batch.ValidateAndBuildAll</summary>
        public static void ValidateAndBuildAll()
        {
            int code = 0;
            var previous = Selection.activeObject;
            try
            {
                var settings = AssetDatabase.LoadAssetAtPath<WorldImportSettings>(SettingsPath)
                               ?? throw new InvalidOperationException("Missing " + SettingsPath);
                if (settings.Revision != "v005") throw new InvalidOperationException("Expected v005 settings.");
                Selection.activeObject = settings;
                // Validation opens scenes additively, which Unity refuses while batch mode sits in an untitled scene.
                if (string.IsNullOrEmpty(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path))
                    UnityEditor.SceneManagement.EditorSceneManager.OpenScene(BootstrapScene);
                WorldPilotValidation.ValidatePilot();
                WorldIslandImporter.BuildAll();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                code = 1;
            }
            finally
            {
                Selection.activeObject = previous;
            }
            EditorApplication.Exit(code);
        }
    }
}
