using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using MochiGrove.Environment.Runtime;

namespace MochiGrove.Environment.Editor.Validation
{
    public static class EnvironmentCoreBenchmark
    {
        public static void Run(string externalOutput)
        {
            if (!Path.IsPathRooted(externalOutput) || Directory.Exists(externalOutput)) throw new ArgumentException("New external output required.");
            Directory.CreateDirectory(externalOutput);
            var settings = new ThermalSimulationSettings(8, 20000, 16384);
            using (var world = new ThermalWorld(settings))
            {
                var region = new EnvironmentRegion(0, 0); world.AttachRegion(region);
                var material = new ThermalMixture(new ThermalMaterial("benchmark-calibration", 1, 10000, 1));
                for (int z = 0; z < 128; ++z) for (int x = 0; x < 128; ++x) world.Register(EnvironmentKey.Surface(x, z), region, material, 1, 20);
                for (int z = 0; z < 128; ++z) for (int x = 0; x < 128; ++x)
                {
                    var key = EnvironmentKey.Surface(x, z);
                    if (x < 127) world.SetContact(key, EnvironmentKey.Surface(x + 1, z), 1);
                    if (z < 127) world.SetContact(key, EnvironmentKey.Surface(x, z + 1), 1);
                }
                var sources = new ThermalSourceLease[8];
                for (int i = 0; i < 8; ++i) world.TryOpenSource(new SourceIdentity(new Guid(i + 1, 0, 0, new byte[8]), 1), out sources[i]);
                for (int tick = 1; tick <= 120; ++tick)
                { for (int i = 0; i < 8; ++i) world.Deposit(sources[i], EnvironmentKey.Surface(i * 8, i * 8), (i & 1) == 0 ? 100 : -100, tick); world.Step(tick); }
                var samples = new double[1200];
                long allocationBefore = GC.GetAllocatedBytesForCurrentThread();
                for (int i = 0; i < samples.Length; ++i)
                {
                    long started = Stopwatch.GetTimestamp(); int tick = i + 121;
                    for (int source = 0; source < 8; ++source) world.Deposit(sources[source], EnvironmentKey.Surface(source * 8, source * 8), (source & 1) == 0 ? 100 : -100, tick);
                    world.Step(tick); samples[i] = (Stopwatch.GetTimestamp() - started) * 1000.0 / Stopwatch.Frequency;
                }
                long allocated = GC.GetAllocatedBytesForCurrentThread() - allocationBefore;
                using (var csv = new StreamWriter(Path.Combine(externalOutput, "core-frame-ms.csv")))
                { csv.WriteLine("frame,ms"); for (int i = 0; i < samples.Length; ++i) csv.WriteLine(i + "," + samples[i].ToString("R", CultureInfo.InvariantCulture)); }
                Array.Sort(samples);
                string report = "{\"context\":\"Editor pure thermal core; excludes Unity geometry and presentation\",\"nodes\":" + world.NodeCount +
                    ",\"sources\":8,\"frames\":1200,\"medianMs\":" + samples[600].ToString("R", CultureInfo.InvariantCulture) + ",\"p95Ms\":" +
                    samples[1140].ToString("R", CultureInfo.InvariantCulture) + ",\"allocatedBytes\":" + allocated + ",\"estimatedStateBytes\":" + world.EstimatedStateBytes + "}";
                File.WriteAllText(Path.Combine(externalOutput, "summary.json"), report); UnityEngine.Debug.Log("[EnvironmentCoreBenchmark] " + report);
            }
        }
    }
}
