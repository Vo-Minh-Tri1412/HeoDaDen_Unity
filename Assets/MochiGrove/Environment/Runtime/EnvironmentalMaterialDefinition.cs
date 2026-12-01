using UnityEngine;

namespace MochiGrove.Environment.Runtime
{
    [CreateAssetMenu(menuName = "MochiGrove/Environment/Material")]
    public sealed class EnvironmentalMaterialDefinition : ScriptableObject
    {
        [SerializeField] private string materialId = "test-ground";
        [SerializeField, Min(1)] private int revision = 1;
        [SerializeField, Min(0.001f)] private double volumetricHeatCapacity = 1000000;
        [SerializeField, Min(0)] private double conductivity = 0.5;
        [SerializeField] private bool phaseTransition;
        [SerializeField] private double transitionCelsius;
        [SerializeField, Min(0.001f)] private double latentEnergyPerCubicMetre = 100000;
        [SerializeField, Min(0.001f)] private double liquidHeatCapacity = 1000000;
        [SerializeField, TextArea] private string provenance = "Calibration data only; not approved physical worldbuilding.";
        public string Id => materialId;
        public int Revision => revision;
        public string Provenance => provenance;
        public ThermalMaterial Snapshot() => new ThermalMaterial(materialId, revision, volumetricHeatCapacity, conductivity,
            phaseTransition, transitionCelsius, latentEnergyPerCubicMetre, liquidHeatCapacity);
    }
}
