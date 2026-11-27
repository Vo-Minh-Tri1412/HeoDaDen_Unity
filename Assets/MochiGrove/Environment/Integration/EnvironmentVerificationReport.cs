using System;
using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    [Serializable]
    public sealed class EnvironmentVerificationReport
    {
        [SerializeField] private string status = "running", error;
        [SerializeField] private string stage = "startup";
        [SerializeField] private string unity = Application.unityVersion, gpu = SystemInfo.graphicsDeviceName;
        [SerializeField] private string context = "Windows Development Player; native physics, input and windowed frame loop";
        [SerializeField] private int trainingRounds, streamingRounds, measuredFrames, registeredBodies, activeSamples;
        [SerializeField] private bool realDrawnImpact, waterPhase, terrainAndAir, scopeCleanup;
        [SerializeField] private double environmentP50Ms, environmentP95Ms, frameP95Ms;
        [SerializeField] private long maximumUnityBytes, graphicsDriverBytes;
        [SerializeField] private bool performanceTargetMet;
        [SerializeField] private EnvironmentStageProfile[] stages;
        [SerializeField] private long maximumEnvironmentFrameAllocation;
        [SerializeField] private int requestedFramesPerSecond;
        public void FrameRate(int fps) => requestedFramesPerSecond = fps;
        public void Stages(EnvironmentStageProfile[] profiles) => stages = profiles;
        public void Allocation(long bytes) => maximumEnvironmentFrameAllocation = Math.Max(maximumEnvironmentFrameAllocation, bytes);
        [SerializeField] private double[] frameMilliseconds, environmentMilliseconds;
        private readonly List<double> frames = new List<double>(2400), costs = new List<double>(2400);
        public void RoundTraining() => ++trainingRounds;
        public void Stage(string value) => stage = value;
        public void RoundStreaming() => ++streamingRounds;
        public void Functional(bool impact, bool phase, bool fields) { realDrawnImpact = impact; waterPhase = phase; terrainAndAir = fields; }
        public void Frame(double frameMs, double environmentMs)
        {
            frames.Add(frameMs); costs.Add(environmentMs); ++measuredFrames;
            maximumUnityBytes = Math.Max(maximumUnityBytes, UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong());
            graphicsDriverBytes = Math.Max(graphicsDriverBytes, UnityEngine.Profiling.Profiler.GetAllocatedMemoryForGraphicsDriver());
        }
        public void Load(int bodies, int nodes) { registeredBodies = bodies; activeSamples = nodes; }
        public void Finish(string failure, bool cleaned)
        {
            if (stages != null) foreach (var profile in stages) profile.Finish();
            status = failure == null ? "passed" : "failed"; error = failure; scopeCleanup = cleaned;
            frameMilliseconds = frames.ToArray(); environmentMilliseconds = costs.ToArray(); frames.Sort(); costs.Sort();
            if (frames.Count > 0) frameP95Ms = frames[Math.Min(frames.Count - 1, (int)(frames.Count * 0.95))];
            if (costs.Count > 0) { environmentP50Ms = costs[costs.Count / 2]; environmentP95Ms = costs[Math.Min(costs.Count - 1, (int)(costs.Count * 0.95))]; }
            performanceTargetMet = measuredFrames >= 600 && registeredBodies >= 512 && activeSamples >= 16384 && environmentP95Ms <= 2 && maximumEnvironmentFrameAllocation == 0;
        }
    }
}
