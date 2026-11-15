using System;
using System.Diagnostics;
using System.IO;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace MochiGrove.World.Editor
{
    public static class WorldSourcePreparation
    {
        public static SourceRasterSet Load(WorldImportSettings settings)
        {
            settings.Validate();
            var processSettings = new ProcessStartInfo
            {
                FileName = settings.PythonExecutable,
                Arguments = "\"" + Path.GetFullPath("Tools/WorldIsland/prepare_source.py") +
                    "\" --source \"" + Path.GetFullPath(settings.SourceDirectory) +
                    "\" --output \"" + Path.GetFullPath(settings.CacheDirectory) + "\"",
                UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardOutput = true, RedirectStandardError = true
            };
            using var process = Process.Start(processSettings);
            if (process == null) throw new InvalidOperationException("Python converter could not start.");
            var outputTask = process.StandardOutput.ReadToEndAsync();
            var errorTask = process.StandardError.ReadToEndAsync();
            if (!process.WaitForExit(60000))
            {
                process.Kill();
                throw new TimeoutException("Source conversion exceeded 60 seconds; no terrain was generated.");
            }
            string output = outputTask.GetAwaiter().GetResult();
            string errors = errorTask.GetAwaiter().GetResult();
            if (process.ExitCode != 0)
                throw new InvalidDataException("Source conversion failed. Install/verify Python, NumPy and Pillow. " + errors);
            var result = JObject.Parse(output);
            if (!(bool)result["originalSamplesPreserved"] || (int)result["sharedEdgeMismatchCount"] != 0)
                throw new InvalidDataException("Source preservation checks failed.");
            var rasters = new SourceRasterSet(settings.CacheDirectory);
            UnityEngine.Debug.Log("[WorldIsland] Verified source " + rasters.Digest);
            return rasters;
        }
    }
}
