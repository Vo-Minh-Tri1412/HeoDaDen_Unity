using System;
using MochiGrove.Gameplay.Runtime.Timing;
using UnityEngine;

namespace MochiGrove.PlayerFoundation.Runtime.Burst
{
    [Serializable]
    public sealed class BurstMethodSettings
    {
        // TODO(author): provisional playtest values.
        [SerializeField] private float manaCap = 32;
        [SerializeField] private float minimumRadius = 1;
        [SerializeField] private float maximumRadius = 6;
        [SerializeField] private float radiusStep = 0.25f;
        [SerializeField] private float windUpSeconds;
        [SerializeField] private float recoverySeconds = 0.25f;
        [SerializeField] private int chordMilliseconds = 100;
        [SerializeField] private string bindingActionId;
        [SerializeField] private BurstRadialProfile radial;

        public float MaximumRadius => maximumRadius;
        public int WindUpTicks => Mathf.RoundToInt(windUpSeconds * SimulationClock.TicksPerSecond);
        public int RecoveryTicks => Mathf.RoundToInt(recoverySeconds * SimulationClock.TicksPerSecond);
        public int ChordMilliseconds => chordMilliseconds;
        public string BindingActionId => bindingActionId;
        public BurstRadialProfile Radial => radial;

        public bool IsValid(float baseMana, float manaPerMetre)
        {
            if (!IsQuantized(baseMana) || !IsQuantized(manaPerMetre) || manaPerMetre <= 0 ||
                !IsQuantized(manaCap) || !IsQuantized(radiusStep) || radiusStep <= 0 ||
                !(minimumRadius >= 0.25f && maximumRadius >= minimumRadius && maximumRadius <= 20) ||
                !(windUpSeconds is >= 0 and <= 1) || !(recoverySeconds is >= 0 and <= 2) ||
                chordMilliseconds is < 0 or > 200 || !Guid.TryParse(bindingActionId, out var bindingId) ||
                bindingId == Guid.Empty || !radial || !radial.IsValid(null))
                return false;
            decimal quantum = (decimal)radiusStep;
            return (decimal)minimumRadius % quantum == 0 && (decimal)maximumRadius % quantum == 0 &&
                (decimal)manaCap >= (decimal)baseMana + (decimal)manaPerMetre * (decimal)minimumRadius;
        }

        /// <summary>All authored pricing arithmetic is decimal; charge the same float the budget verifies.</summary>
        public bool TryPrice(float available, float baseMana, float manaPerMetre, out float radius, out float cost)
        {
            radius = cost = 0;
            if (!float.IsFinite(available) || available < 0) return false;
            decimal step = (decimal)radiusStep;
            decimal fee = (decimal)baseMana;
            decimal coefficient = (decimal)manaPerMetre;
            // Float mana can sit a representable step below a price the decimal conversion rounds up to.
            decimal funds = (decimal)Math.Min(available, manaCap);
            decimal steps = Math.Min(decimal.Floor((funds - fee) / (coefficient * step)),
                (decimal)maximumRadius / step);
            decimal extent = steps * step;
            decimal price = fee + coefficient * extent;
            if ((float)price > available || (float)price > manaCap)
            {
                extent -= step;
                price = fee + coefficient * extent;
            }
            if (extent < (decimal)minimumRadius) return false;
            radius = (float)extent;
            cost = (float)price;
            return true;
        }

        private static bool IsQuantized(float value) => value is >= 0 and <= 1_000_000 &&
            decimal.Round((decimal)value, 4) == (decimal)value;
    }
}
