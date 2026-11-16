using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Profiling;
namespace MochiGrove.Training.Runtime
{
    [Serializable]
    public sealed class TrainingVerificationReport
    {
        [SerializeField] private string status = "running";
        [SerializeField] private string error;
        [SerializeField] private string unity = Application.unityVersion;
        [SerializeField] private string device = SystemInfo.graphicsDeviceName;
        [SerializeField] private string context = "Windows Player, batch offscreen render requests";
        [SerializeField] private int width = 1920, height = 1080;
        [SerializeField] private int completedRounds;
        [SerializeField] private int frameSamples, gpuSamples;
        [SerializeField] private double frameMedianMs, frameP95Ms, gpuMeanMs;
        [SerializeField] private long peakUnityAllocatedBytes, peakGraphicsDriverBytes, peakProcessWorkingSet;
        [SerializeField] private long[] warmAllocatedBytes;
        [SerializeField] private int sourceMeleeHits, sourceSpellHits;
        private readonly List<double> frames = new List<double>();
        private readonly List<double> gpu = new List<double>();
        private readonly List<long> warm = new List<long>();
        public void Frame(double milliseconds, double gpuMilliseconds)
        {
            if (milliseconds > 0 && double.IsFinite(milliseconds)) frames.Add(milliseconds);
            if (gpuMilliseconds > 0 && double.IsFinite(gpuMilliseconds)) gpu.Add(gpuMilliseconds);
        }
        public void Round()
        {
            ++completedRounds;
            long allocated = Profiler.GetTotalAllocatedMemoryLong(); warm.Add(allocated);
            peakUnityAllocatedBytes = Math.Max(peakUnityAllocatedBytes, allocated);
            peakGraphicsDriverBytes = Math.Max(peakGraphicsDriverBytes, Profiler.GetAllocatedMemoryForGraphicsDriver());
            using (var process = System.Diagnostics.Process.GetCurrentProcess()) peakProcessWorkingSet = Math.Max(peakProcessWorkingSet, process.WorkingSet64);
        }
        public void Hits(int melee, int spells) { sourceMeleeHits = melee; sourceSpellHits = spells; }
        public void Finish(string failure)
        {
            error = failure; status = failure == null ? "passed" : "failed";
            frames.Sort(); frameSamples = frames.Count; gpuSamples = gpu.Count;
            if (frames.Count > 0) { frameMedianMs = frames[frames.Count / 2]; frameP95Ms = frames[Math.Min(frames.Count - 1, (int)(frames.Count * 0.95))]; }
            if (gpu.Count > 0) { foreach (double sample in gpu) gpuMeanMs += sample; gpuMeanMs /= gpu.Count; }
            warmAllocatedBytes = warm.ToArray();
        }
    }
}
