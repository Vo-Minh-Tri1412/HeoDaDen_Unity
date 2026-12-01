using UnityEditor;
using UnityEditor.SceneManagement;

namespace MochiGrove.World.Editor.EnvironmentCorridor
{
    public static partial class CorridorBaker
    {
        public static void ProveFromEnvironment()
        {
            EditorSceneManager.OpenScene(Preview);
            EditorApplication.EnterPlaymode();
        }
    }
}