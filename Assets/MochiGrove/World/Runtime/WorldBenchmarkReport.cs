using System;

namespace MochiGrove.World.Runtime
{
    [Serializable]
    public sealed class WorldBenchmarkReport
    {
        public int schemaVersion = 1;
        public string status;
        public string error;
        public string unityVersion;
        public string graphicsDevice;
        public string graphicsApi;
        public string context;
        public int width;
        public int height;
        public int systemMemoryMB;
        public int graphicsMemoryMB;
        public int completedRounds;
        public int completedTeleports;
        public int frameSamples;
        public int gpuTimingSamples;
        public double frameMedianMs;
        public double frameP95Ms;
        public double cpuMeanMs;
        public double gpuMeanMs;
        public long peakAllocatedBytes;
        public long peakGraphicsDriverBytes;
        public long peakProcessWorkingSetBytes;
        public long firstWarmAllocatedBytes;
        public long finalWarmAllocatedBytes;
        public int maximumResidentCells;
        public int outstandingOperations;
        public int loadHandleBalance;
    }
}
