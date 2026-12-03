using System;
using MochiGrove.Gameplay.Runtime.Timing;
using UnityEngine;

namespace MochiGrove.PlayerFoundation.Runtime.Burst
{
    [CreateAssetMenu(menuName = "MochiGrove/Magic/Burst/Material Ring")]
    public sealed class BurstRingProfile : BurstOutcomeProfile
    {
        // TODO(author): provisional playtest values. P2 uses generated material.
        [SerializeField] private string materialId;
        [SerializeField] private float height = 1.6f;
        [SerializeField] private float thickness = 0.4f;
        [SerializeField] private float maximumArcLength = 1.5f;
        [SerializeField] private float maximumSlope = 30;
        [SerializeField] private float cubicMetresPerMana = 1.1f;
        [SerializeField] private float constructionSeconds = 0.1f;

        public override bool IsPureMana => false;
        public override int DurationTicks => Mathf.RoundToInt(constructionSeconds * SimulationClock.TicksPerSecond);
        public string MaterialId => materialId;
        public float Height => height;
        public float Thickness => thickness;
        public float MaximumArcLength => maximumArcLength;
        public float MaximumSlope => maximumSlope;
        public float CubicMetresPerMana => cubicMetresPerMana;
        public override bool IsValid(CastMethod method) => method && method.BurstSettings != null &&
            !string.IsNullOrWhiteSpace(materialId) && height is >= 0.3f and <= 4 &&
            thickness is >= 0.15f and <= 1 && maximumArcLength is >= 0.5f and <= 3 &&
            maximumSlope is >= 0 and <= 60 && cubicMetresPerMana > 0 && float.IsFinite(cubicMetresPerMana) &&
            constructionSeconds >= (float)SimulationClock.StepSeconds && constructionSeconds <= 1 &&
            Math.Ceiling(2 * Math.PI * method.BurstSettings.MaximumRadius / maximumArcLength) <= 32 &&
            (double)method.ManaPerMetre * cubicMetresPerMana >= 2 * Math.PI * thickness * height &&
            base.IsValid(method);
    }
}
