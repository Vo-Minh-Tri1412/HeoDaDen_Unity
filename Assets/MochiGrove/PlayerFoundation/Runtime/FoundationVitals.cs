using System;
using MochiGrove.PlayerFoundation.Contracts;
using UnityEngine;

namespace MochiGrove.PlayerFoundation.Runtime
{
    public sealed class FoundationVitals
    {
        private readonly FoundationCatalog tuning;
        private const float CriticalNeed = 15;
        private const float MinimumWarningSeconds = 2;
        private float survivalWarningSeconds;
        public string LethalSurvivalCause { get; private set; }
        public string LethalHitId { get; private set; }
        public float Hunger { get; private set; }
        public float Thirst { get; private set; }
        public float Warmth { get; private set; }
        public float Rest { get; private set; }
        public float Health { get; private set; }
        public double Seconds { get; private set; }

        public FoundationVitals(FoundationCatalog catalog, FoundationSnapshot saved)
        {
            tuning = catalog;
            Hunger = saved?.hunger ?? 68;
            Thirst = saved?.thirst ?? 62;
            Warmth = saved?.warmth ?? 82;
            Rest = saved?.rest ?? 58;
            Health = saved?.health ?? catalog.MaxHealth * .88f;
            Seconds = saved?.seconds ?? 0;
        }

        public void Tick(float seconds, bool sheltered, float exposure, bool sleeping, PlayerStats stats) =>
            Tick(seconds, sheltered ? 1 : 0, exposure, sleeping, stats);

        public void Tick(float seconds, float warmthStrength, float exposure, bool sleeping, PlayerStats stats)
        {
            bool alreadyCritical = Mathf.Min(Warmth, Mathf.Min(Thirst, Hunger)) < CriticalNeed;
            Seconds += seconds;
            Hunger = Mathf.Clamp(Hunger - seconds * tuning.HungerPerSecond, 0, 100);
            Thirst = Mathf.Clamp(Thirst - seconds * tuning.ThirstPerSecond, 0, 100);
            float coldLoss = tuning.ColdLossPerSecond * exposure / 100 / (1 + stats.Insulation * .08f);
            Warmth = Mathf.Clamp(Warmth + seconds * (warmthStrength > 0 ? tuning.ShelteredGainPerSecond * warmthStrength : -coldLoss), 0, 100);
            Rest = Mathf.Clamp(Rest + seconds * (sleeping ? 9 : -tuning.FatiguePerSecond), 0, 100);

            // Track time during which the warning is already visible, including when loading an
            // old checkpoint with a depleted need. Only a lethal survival tick needs a grace period.
            if (alreadyCritical && Mathf.Min(Warmth, Mathf.Min(Thirst, Hunger)) < CriticalNeed) survivalWarningSeconds += seconds;
            else survivalWarningSeconds = 0;
            if (sleeping) ChangeHealth(seconds * 2, stats.MaxHealth);
            else if (Health > 0 && (Warmth <= 0 || Thirst <= 0 || Hunger <= 0))
            {
                float remaining = Health - seconds * tuning.StarvationDamagePerSecond;
                if (remaining <= 0 && survivalWarningSeconds < MinimumWarningSeconds) return;
                Health = Mathf.Max(0, remaining);
                if (Health == 0)
                    LethalSurvivalCause = Warmth <= 0 ? "cold" : Thirst <= 0 ? "dehydration" : "starvation";
            }
        }

        public void Consume(FoundationItem item, PlayerStats stats)
        {
            Hunger = Mathf.Min(100, Hunger + item.Hunger);
            Thirst = Mathf.Min(100, Thirst + item.Thirst);
            Warmth = Mathf.Min(100, Warmth + item.Warmth);
            ChangeHealth(item.Health, stats.MaxHealth);
        }

        /// <summary>After death: wake up at a fraction of health, exhausted, hungrier and thirstier by the skipped time.</summary>
        public void Revive(float healthFraction, float rest, float skippedSeconds, float maxHealth)
        {
            LethalSurvivalCause = LethalHitId = null;
            survivalWarningSeconds = 0;
            Health = Mathf.Clamp(maxHealth * Mathf.Clamp01(healthFraction), 1, maxHealth);
            Rest = Mathf.Clamp(rest, 0, 100);
            Hunger = Mathf.Clamp(Hunger - skippedSeconds * tuning.HungerPerSecond, 5, 100);
            Thirst = Mathf.Clamp(Thirst - skippedSeconds * tuning.ThirstPerSecond, 5, 100);
            Warmth = Mathf.Max(Warmth, 30);
        }

        public void ClampHealth(float maximum) => ChangeHealth(0, maximum);
        public void ChangeHealth(float value, float maximum)
        {
            if (!float.IsFinite(value)) throw new ArgumentOutOfRangeException(nameof(value));
            Health = Mathf.Clamp(Health + value, 0, maximum);
        }

        internal void ApplyHit(float damage, float maximum, string abilityId)
        {
            bool wasAlive = Health > 0;
            ChangeHealth(-damage, maximum);
            if (wasAlive && Health <= 0) LethalHitId = abilityId;
        }

        public void CaptureInto(FoundationSnapshot snapshot)
        {
            snapshot.health = Health;
            snapshot.hunger = Hunger;
            snapshot.thirst = Thirst;
            snapshot.warmth = Warmth;
            snapshot.rest = Rest;
            snapshot.seconds = Seconds;
        }
    }
}
