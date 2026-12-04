using UnityEngine;

namespace MochiGrove.Environment.Runtime
{
    [CreateAssetMenu(menuName = "MochiGrove/Environment/Thermal Source")]
    public sealed class ThermalSourceProfile : ScriptableObject
    {
        [SerializeField] private double wattsPerCubicMetre = -100000;
        [SerializeField, Range(0.25f, 25)] private float influenceRadius = 1.5f;
        [SerializeField, Range(0, 8)] private float falloffExponent = 1;
        [SerializeField, Range(0.1f, 600)] private double maximumSeconds = 10;
        [SerializeField, Tooltip("Peak signed temperature offset for local heat. Zero derives it from the legacy source power.")]
        private double peakDeltaCelsius;
        [SerializeField, Range(0, 2.8f), Tooltip("Visual intensity for a flame sustained by this source. Zero is heat only.")]
        private float fireIntensity;
        public ThermalSourceSnapshot Snapshot() => new ThermalSourceSnapshot(wattsPerCubicMetre,
            influenceRadius, falloffExponent, maximumSeconds, peakDeltaCelsius).WithFire(fireIntensity);
    }
}
