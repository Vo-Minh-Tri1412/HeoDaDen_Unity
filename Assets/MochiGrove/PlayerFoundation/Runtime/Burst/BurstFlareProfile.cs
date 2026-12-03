using MochiGrove.Gameplay.Runtime.Timing;
using UnityEngine;

namespace MochiGrove.PlayerFoundation.Runtime.Burst
{
    [CreateAssetMenu(menuName = "MochiGrove/Magic/Burst/Rising Light")]
    public sealed class BurstFlareProfile : BurstOutcomeProfile
    {
        // TODO(author): provisional playtest values.
        [SerializeField] private float mana = 20;
        [SerializeField] private float height = 45;
        [SerializeField] private float speed = 30;
        [SerializeField] private float seconds = 6;
        [SerializeField] private float cooldownSeconds = 6;
        [SerializeField] private string traceKindId;
        [SerializeField] private float range = 350;
        [SerializeField] private float intensity = 1;

        public override bool IsPureMana => true;
        public override float? FixedMana => mana;
        public override int DurationTicks => Mathf.RoundToInt(seconds * SimulationClock.TicksPerSecond);
        public int CooldownTicks => Mathf.RoundToInt(cooldownSeconds * SimulationClock.TicksPerSecond);
        public float Height => height;
        public float Speed => speed;
        public string TraceKindId => traceKindId;
        public float Range => range;
        public float Intensity => intensity;
        public override bool IsValid(CastMethod method) => height is >= 10 and <= 120 &&
            speed is >= 5 and <= 80 && seconds is >= 2 and <= 20 && cooldownSeconds is >= 0 and <= 600 &&
            DurationTicks * SimulationClock.StepSeconds > height / speed &&
            range is >= 50 and <= 1000 && intensity is > 0 and <= 1 &&
            !string.IsNullOrWhiteSpace(traceKindId) && base.IsValid(method);
    }
}
