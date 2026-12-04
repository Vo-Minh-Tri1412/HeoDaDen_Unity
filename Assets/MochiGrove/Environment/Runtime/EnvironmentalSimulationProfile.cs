using UnityEngine;

namespace MochiGrove.Environment.Runtime
{
    [CreateAssetMenu(menuName = "MochiGrove/Environment/Simulation Profile")]
    public sealed class EnvironmentalSimulationProfile : ScriptableObject
    {
        [SerializeField, Range(1, 64)] private int maximumSources = 8;
        [SerializeField, Min(1)] private int maximumActiveNodes = 16384;
        [SerializeField, Min(1)] private int maximumStoredNodes = 131072;
        [SerializeField, Range(1, 60)] private int solveEveryTicks = 6;
        [SerializeField, Range(1, 128)] private int maximumSubsteps = 16;
        [SerializeField, Min(0.1f)] private float sampleSpacing = 16000f / 4032 / 2;
        [SerializeField] private float ambientCelsius = 20;
        [SerializeField, Min(0.001f)] private float surfaceThicknessMetres = 0.1f;
        [SerializeField, Min(0)] private float activationTemperatureDifference = 0.01f;
        [SerializeField, Range(0, 5)] private int volumeRefinement = 3;
        [SerializeField] private bool useLocalHeat;
        public bool UseLocalHeat => useLocalHeat;
        public float Spacing => sampleSpacing;
        public float AmbientCelsius => ambientCelsius;
        public float SurfaceThickness => surfaceThicknessMetres;
        public float ActivationDifference => activationTemperatureDifference;
        public int VolumeRefinement => volumeRefinement;
        public ThermalSimulationSettings Snapshot()
        {
            if (!float.IsFinite(sampleSpacing) || sampleSpacing < 0.1f || !float.IsFinite(ambientCelsius) || ambientCelsius < ThermalMaterial.AbsoluteZeroC ||
                !float.IsFinite(surfaceThicknessMetres) || surfaceThicknessMetres <= 0 || !float.IsFinite(activationTemperatureDifference) || activationTemperatureDifference < 0)
                throw new System.InvalidOperationException("Invalid environment spatial/ambient data.");
            return new ThermalSimulationSettings(maximumSources, maximumStoredNodes, maximumActiveNodes, solveEveryTicks, maximumSubsteps);
        }
    }
}
