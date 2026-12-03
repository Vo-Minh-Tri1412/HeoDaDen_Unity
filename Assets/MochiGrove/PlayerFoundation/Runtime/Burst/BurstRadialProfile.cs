using MochiGrove.Gameplay.Runtime.Timing;
using UnityEngine;

namespace MochiGrove.PlayerFoundation.Runtime.Burst
{
    [CreateAssetMenu(menuName = "MochiGrove/Magic/Burst/Radial")]
    public sealed class BurstRadialProfile : BurstOutcomeProfile
    {
        // TODO(author): provisional playtest values.
        [SerializeField] private float falloffExponent = 1;
        [SerializeField] private float exposureSeconds = 0.1f;

        public float FalloffExponent => falloffExponent;
        public override bool IsPureMana => false;
        public override int DurationTicks => Mathf.RoundToInt(exposureSeconds * SimulationClock.TicksPerSecond);
        public override bool IsValid(CastMethod method) => falloffExponent is >= 0.25f and <= 4 &&
            exposureSeconds >= (float)SimulationClock.StepSeconds && exposureSeconds <= 1 && base.IsValid(method);
    }
}
