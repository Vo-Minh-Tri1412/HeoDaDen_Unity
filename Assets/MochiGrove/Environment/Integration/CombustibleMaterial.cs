using System;
using MochiGrove.Environment.Runtime;
using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    [CreateAssetMenu(menuName = "MochiGrove/Environment/Combustible Material")]
    public sealed class CombustibleMaterial : ScriptableObject
    {
        [SerializeField] private double ignitionCelsius = 90;
        [SerializeField, Min(.1f)] private float burnSeconds = 10;
        [SerializeField] private bool consumed = true;
        [SerializeField] private Color charTint = new(.24f, .20f, .17f);
        [SerializeField] private ThermalSourceProfile heatWhileBurning;

        internal double IgnitionCelsius => ignitionCelsius;
        internal float BurnSeconds => burnSeconds;
        internal bool Consumed => consumed;
        internal Color CharTint => charTint;
        internal ThermalSourceProfile HeatWhileBurning => heatWhileBurning;

        internal void Validate()
        {
            if (!double.IsFinite(ignitionCelsius) || ignitionCelsius <= 20 ||
                !float.IsFinite(burnSeconds) || burnSeconds <= 0)
                throw new InvalidOperationException("Invalid ignition temperature or burn duration on " + name);
            if (heatWhileBurning && heatWhileBurning.Snapshot().PowerDensity <= 0)
                throw new InvalidOperationException("Burning material must emit positive heat: " + name);
        }
    }
}
