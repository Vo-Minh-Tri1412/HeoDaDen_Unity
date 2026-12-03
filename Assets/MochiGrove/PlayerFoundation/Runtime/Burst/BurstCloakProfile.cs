using MochiGrove.Gameplay.Runtime.Timing;
using UnityEngine;

namespace MochiGrove.PlayerFoundation.Runtime.Burst
{
    [CreateAssetMenu(menuName = "MochiGrove/Magic/Burst/Conceal Body")]
    public sealed class BurstCloakProfile : BurstOutcomeProfile
    {
        // TODO(author): provisional playtest values.
        [SerializeField] private float mana = 16;
        [SerializeField] private float seconds = 5;
        [SerializeField] private float cooldownSeconds = 8;

        public override bool IsPureMana => true;
        public override float? FixedMana => mana;
        public override int DurationTicks => Mathf.RoundToInt(seconds * SimulationClock.TicksPerSecond);
        public int CooldownTicks => Mathf.RoundToInt(cooldownSeconds * SimulationClock.TicksPerSecond);
        public override bool IsValid(CastMethod method) => seconds is >= 1 and <= 15 &&
            cooldownSeconds is >= 0 and <= 600 && base.IsValid(method);
    }
}
