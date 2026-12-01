using System;
using System.IO;
using UnityEditor;

namespace MochiGrove.World.Editor.EnvironmentCorridor
{
    public static partial class CorridorBaker
    {
        public static void BuildComparisonPlayer()
        {
            string folder=System.Environment.GetEnvironmentVariable("TIMBERLINE_PLAYER");
            if(string.IsNullOrWhiteSpace(folder) || !Path.IsPathRooted(folder))
                throw new InvalidOperationException("Set TIMBERLINE_PLAYER to a new absolute build destination.");
            string scene=System.Environment.GetEnvironmentVariable("TIMBERLINE_TAKE")=="before" ? Preview : TrialScene;
            WorldPlayerBuild.BuildScene(folder,scene,"Timberline.exe");
            EditorApplication.Exit(0);
        }
    }
}