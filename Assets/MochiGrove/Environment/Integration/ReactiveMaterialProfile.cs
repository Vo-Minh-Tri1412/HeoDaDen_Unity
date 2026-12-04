using System;
using MochiGrove.Environment.Runtime;
using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    /// <summary>Physical & visual profile governing how a material reacts to heat, cold, water, and fire.</summary>
    [CreateAssetMenu(menuName = "MochiGrove/Environment/Reactive Material Profile")]
    public sealed class ReactiveMaterialProfile : ScriptableObject
    {
        [SerializeField, TextArea] private string authoringNote;
        [SerializeField] private EnvironmentalMaterialDefinition thermalMaterial;
        [SerializeField, Range(0, 1)] private float windFooting = .60f;
        public float WindFooting => windFooting;
        [Header("Combustion")]
        [SerializeField] private bool canBurn;
        [SerializeField] private double ignitionCelsius = 78;
        [SerializeField, Min(0.1f)] private float burnSeconds = 12f;
        [SerializeField] private bool consumedOnBurn;
        [SerializeField] private ThermalSourceProfile heatWhileBurning;

        [Header("Freezing & Thawing")]
        [SerializeField] private bool canFreeze = true;
        [SerializeField] private double freezeBelowCelsius = -1.0;
        [SerializeField] private double thawAboveCelsius = 2.0;

        [Header("Melting")]
        [SerializeField] private bool canMelt;
        [SerializeField] private double meltAboveCelsius = 0.5;

        [Header("Moisture")]
        [SerializeField] private bool absorbsWater = true;
        [SerializeField, Min(0.5f)] private float wetDrySeconds = 24f;

        [Header("State Visuals")]
        [SerializeField] private StateVisual[] visuals = Array.Empty<StateVisual>();

        public string AuthoringNote => authoringNote;
        public EnvironmentalMaterialDefinition ThermalMaterial => thermalMaterial;
        public bool CanBurn => canBurn;
        public double IgnitionCelsius => ignitionCelsius;
        public float BurnSeconds => burnSeconds;
        public bool ConsumedOnBurn => consumedOnBurn;
        public ThermalSourceProfile HeatWhileBurning => heatWhileBurning;
        public bool CanFreeze => canFreeze;
        public double FreezeBelowCelsius => freezeBelowCelsius;
        public double ThawAboveCelsius => thawAboveCelsius;
        public bool CanMelt => canMelt;
        public double MeltAboveCelsius => meltAboveCelsius;
        public bool AbsorbsWater => absorbsWater;
        public float WetDrySeconds => wetDrySeconds;

        public bool TryGetVisual(MatterState state, out StateVisual visual)
        {
            if (visuals != null)
            {
                for (int i = 0; i < visuals.Length; i++)
                {
                    if (visuals[i].state == state)
                    {
                        visual = visuals[i];
                        return true;
                    }
                }
            }
            visual = default;
            return false;
        }

        public void ConfigureRuntimeDefaults(EnvironmentalMaterialDefinition material,
            bool burn, double ignitionC, float burnDuration, bool consumed, ThermalSourceProfile burnHeat,
            bool freeze, double freezeC, double thawC, bool melt, double meltC, StateVisual[] stateVisuals)
        {
            thermalMaterial = material;
            canBurn = burn;
            ignitionCelsius = ignitionC;
            burnSeconds = burnDuration;
            consumedOnBurn = consumed;
            heatWhileBurning = burnHeat;
            canFreeze = freeze;
            freezeBelowCelsius = freezeC;
            thawAboveCelsius = thawC;
            canMelt = melt;
            meltAboveCelsius = meltC;
            visuals = stateVisuals ?? Array.Empty<StateVisual>();
        }

        public void Validate()
        {
            if (thermalMaterial != null) thermalMaterial.Snapshot();
            if (canBurn && (!double.IsFinite(ignitionCelsius) || ignitionCelsius <= 20 || !float.IsFinite(burnSeconds) || burnSeconds <= 0))
                throw new InvalidOperationException("Invalid combustion parameters on " + name);
            if (canFreeze && thawAboveCelsius < freezeBelowCelsius)
                throw new InvalidOperationException("Thaw threshold must exceed freeze threshold on " + name);
        }
    }
}
