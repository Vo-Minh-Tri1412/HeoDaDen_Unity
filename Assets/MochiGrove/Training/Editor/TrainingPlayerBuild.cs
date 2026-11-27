using System;
using System.IO;
using MochiGrove.World.Editor;
using UnityEditor;
namespace MochiGrove.Training.Editor
{
    public static class TrainingPlayerBuild
    {
        [MenuItem("MochiGrove/Training/Build Windows Player")]
        public static void BuildFromEnvironment()
        {
            string output = System.Environment.GetEnvironmentVariable("MOCHI_TRAINING_PLAYER_OUTPUT");
            if (string.IsNullOrEmpty(output) || !Path.IsPathRooted(output))
                throw new InvalidOperationException("External MOCHI_TRAINING_PLAYER_OUTPUT path required.");
            Build(output);
        }
        public static void Build(string output) => WorldPlayerBuild.BuildScene(output, TrainingAssetFiles.ScenePath, "MeadowTraining.exe");
    }
}
