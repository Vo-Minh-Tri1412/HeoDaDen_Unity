using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Profiling;

namespace MochiGrove.World.Runtime
{
    public sealed class WorldBenchmark : MonoBehaviour
    {
        [SerializeField] private WorldBootstrap bootstrap;
        [SerializeField] private Vector2[] regionPoints = { new Vector2(300, 500), new Vector2(0, 5200), new Vector2(-5000, 1000), new Vector2(3500, 2500) };
        [SerializeField, Min(1)] private int framesPerStop = 60;
        public bool Running { get; private set; }
        public WorldBenchmarkReport Report { get; private set; }

        public void Configure(WorldBootstrap world) => bootstrap = world;

        private IEnumerator Start()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            if (!args.Contains("-worldBenchmark")) yield break;
            int index = Array.IndexOf(args, "-worldEvidence");
            string output = index >= 0 && index + 1 < args.Length ? args[index + 1] : Path.Combine(Application.persistentDataPath, "WorldIslandBenchmark");
            yield return Run(output, 20);
            Application.Quit(Report.status == "passed" ? 0 : 2);
        }

        public IEnumerator Run(string outputDirectory, int rounds)
        {
            if (Running || rounds < 1 || bootstrap == null) throw new InvalidOperationException("Invalid or overlapping benchmark.");
            Running = true;
            Directory.CreateDirectory(outputDirectory);
            Report = new WorldBenchmarkReport
            {
                status = "running", unityVersion = Application.unityVersion, graphicsDevice = SystemInfo.graphicsDeviceName,
                graphicsApi = SystemInfo.graphicsDeviceVersion, systemMemoryMB = SystemInfo.systemMemorySize,
                graphicsMemoryMB = SystemInfo.graphicsMemorySize, context = Application.isEditor ? "Editor" : "Player",
                width = Screen.width, height = Screen.height
            };
            var frameTimes = new List<double>(rounds * regionPoints.Length * framesPerStop);
            var timing = new FrameTiming[1];
            double cpuTotal = 0, gpuTotal = 0;
            int cpuCount = 0;
            using var process = Process.GetCurrentProcess();
            using var csv = new StreamWriter(Path.Combine(outputDirectory, "streaming.csv"));
            csv.WriteLine("round,point,x,z,loadSeconds,resident,loads,releases,allocatedBytes,graphicsDriverBytes,processWorkingSetBytes");
            float deadline = Time.realtimeSinceStartup + 120;
            while (!bootstrap.Ready)
            {
                if (Time.realtimeSinceStartup > deadline || bootstrap.Streamer.LastError != null)
                { Finish(outputDirectory, "Initial spawn failed.", frameTimes, cpuTotal, cpuCount, gpuTotal); yield break; }
                yield return null;
            }
            bootstrap.Explorer.ControlsEnabled = false;
            var streamer = bootstrap.Streamer;
            for (int round = 0; round < rounds; round++)
            {
                for (int point = 0; point < regionPoints.Length; point++)
                {
                    var destination = regionPoints[point];
                    float started = Time.realtimeSinceStartup;
                    bool arrived = false;
                    yield return streamer.Teleport(bootstrap.Explorer.transform, new Vector3(destination.x, 0, destination.y), ok => arrived = ok);
                    deadline = Time.realtimeSinceStartup + 120;
                    while (!streamer.IsSettled && streamer.LastError == null && Time.realtimeSinceStartup < deadline) yield return null;
                    if (!arrived || !streamer.IsSettled || streamer.LastError != null ||
                        streamer.ActiveCellCount > streamer.Definition.MaximumResidentCells ||
                        streamer.LoadsStarted - streamer.LoadsReleased != streamer.ActiveCellCount ||
                        !streamer.TryGetGround(bootstrap.Explorer.transform.position, out var ground) ||
                        bootstrap.Explorer.transform.position.y < ground.point.y)
                    { Finish(outputDirectory, "Streaming/collision/handle invariant failed: " + streamer.LastError, frameTimes, cpuTotal, cpuCount, gpuTotal); yield break; }
                    float loadSeconds = Time.realtimeSinceStartup - started;
                    for (int frame = 0; frame < framesPerStop; frame++)
                    {
                        FrameTimingManager.CaptureFrameTimings();
                        yield return null;
                        frameTimes.Add(Time.unscaledDeltaTime * 1000.0);
                        if (FrameTimingManager.GetLatestTimings(1, timing) > 0)
                        {
                            if (timing[0].cpuFrameTime > 0) { cpuTotal += timing[0].cpuFrameTime; cpuCount++; }
                            if (timing[0].gpuFrameTime > 0) { gpuTotal += timing[0].gpuFrameTime; Report.gpuTimingSamples++; }
                        }
                        Report.peakAllocatedBytes = Math.Max(Report.peakAllocatedBytes, Profiler.GetTotalAllocatedMemoryLong());
                        Report.peakGraphicsDriverBytes = Math.Max(Report.peakGraphicsDriverBytes, Profiler.GetAllocatedMemoryForGraphicsDriver());
                    }
                    process.Refresh();
                    long memory = Profiler.GetTotalAllocatedMemoryLong(), graphics = Profiler.GetAllocatedMemoryForGraphicsDriver();
                    Report.peakProcessWorkingSetBytes = Math.Max(Report.peakProcessWorkingSetBytes, process.WorkingSet64);
                    Report.maximumResidentCells = Math.Max(Report.maximumResidentCells, streamer.ActiveCellCount);
                    Report.completedTeleports++;
                    if (round == 2 && point == regionPoints.Length - 1) Report.firstWarmAllocatedBytes = memory;
                    Report.finalWarmAllocatedBytes = memory;
                    csv.WriteLine(FormattableString.Invariant($"{round},{point},{destination.x},{destination.y},{loadSeconds},{streamer.ActiveCellCount},{streamer.LoadsStarted},{streamer.LoadsReleased},{memory},{graphics},{process.WorkingSet64}"));
                    csv.Flush();
                    if (round == 0) ScreenCapture.CaptureScreenshot(Path.Combine(outputDirectory, "region-" + point + ".png"));
                }
                Report.completedRounds = round + 1;
                File.WriteAllText(Path.Combine(outputDirectory, "progress.json"), JsonUtility.ToJson(Report, true));
            }
            Report.outstandingOperations = streamer.OutstandingOperations;
            Report.loadHandleBalance = streamer.LoadsStarted - streamer.LoadsReleased - streamer.ActiveCellCount;
            Finish(outputDirectory, null, frameTimes, cpuTotal, cpuCount, gpuTotal);
            bootstrap.Explorer.ControlsEnabled = true;
        }

        private void Finish(string output, string error, List<double> frames, double cpuTotal, int cpuCount, double gpuTotal)
        {
            frames.Sort();
            Report.frameSamples = frames.Count;
            if (frames.Count > 0)
            {
                Report.frameMedianMs = frames[frames.Count / 2];
                Report.frameP95Ms = frames[Math.Min(frames.Count - 1, (int)(frames.Count * 0.95))];
            }
            Report.cpuMeanMs = cpuCount > 0 ? cpuTotal / cpuCount : -1;
            Report.gpuMeanMs = Report.gpuTimingSamples > 0 ? gpuTotal / Report.gpuTimingSamples : -1;
            Report.error = error;
            Report.status = error == null ? "passed" : "failed";
            File.WriteAllText(Path.Combine(output, "summary.json"), JsonUtility.ToJson(Report, true));
            Running = false;
            if (error != null) UnityEngine.Debug.LogError("[WorldIsland benchmark] " + error);
        }
    }
}
