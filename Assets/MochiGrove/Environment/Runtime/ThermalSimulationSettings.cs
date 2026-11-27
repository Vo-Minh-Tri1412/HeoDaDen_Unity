using System;

namespace MochiGrove.Environment.Runtime
{
    public readonly struct ThermalSimulationSettings
    {
        public static ThermalSimulationSettings Default => new ThermalSimulationSettings(8, 131072, 16384, 6, 16, 1.0 / 60);
        public int MaximumSources { get; }
        public int MaximumStoredNodes { get; }
        public int MaximumActiveNodes { get; }
        public int SolveEveryTicks { get; }
        public int MaximumSubsteps { get; }
        public double StepSeconds { get; }
        public ThermalSimulationSettings(int sources = 8, int stored = 131072, int active = 16384,
            int solveEveryTicks = 6, int substeps = 16, double stepSeconds = 1.0 / 60)
        {
            if (sources < 1 || sources > 64 || active < 1 || stored < active || stored > 262144 ||
                solveEveryTicks < 1 || solveEveryTicks > 60 || substeps < 1 || substeps > 128 || !ThermalMaterial.Positive(stepSeconds))
                throw new ArgumentException("Invalid thermal simulation capacity/cadence.");
            MaximumSources = sources; MaximumStoredNodes = stored; MaximumActiveNodes = active;
            SolveEveryTicks = solveEveryTicks; MaximumSubsteps = substeps; StepSeconds = stepSeconds;
        }
    }
}
