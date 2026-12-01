using System;
using MochiGrove.PlayerFoundation.Contracts;
using UnityEngine;

namespace MochiGrove.PlayerFoundation.Runtime
{
    public sealed class FoundationVitals
    {
        private readonly FoundationCatalog tuning;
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

        public void Tick(float seconds, bool sheltered, float exposure, bool sleeping, PlayerStats stats)
        {
            Seconds += seconds;
            Hunger = Mathf.Clamp(Hunger - seconds * tuning.HungerPerSecond, 0, 100);
            Thirst = Mathf.Clamp(Thirst - seconds * tuning.ThirstPerSecond, 0, 100);
            float coldLoss = tuning.ColdLossPerSecond * exposure / 100 / (1 + stats.Defense * .08f);
            Warmth = Mathf.Clamp(Warmth + seconds * (sheltered ? tuning.ShelteredGainPerSecond : -coldLoss), 0, 100);
            Rest = Mathf.Clamp(Rest + seconds * (sleeping ? 9 : -tuning.FatiguePerSecond), 0, 100);
            if (sleeping) ChangeHealth(seconds * 2, stats.MaxHealth);
            else if (Warmth <= 0 || Thirst <= 0 || Hunger <= 0)
                Health = Mathf.Max(Mathf.Min(Health, 1), Health - seconds / (1 + stats.Defense * .08f));
        }

        public void Consume(FoundationItem item, PlayerStats stats)
        {
            Hunger = Mathf.Min(100, Hunger + item.Hunger);
            Thirst = Mathf.Min(100, Thirst + item.Thirst);
            Warmth = Mathf.Min(100, Warmth + item.Warmth);
            ChangeHealth(item.Health, stats.MaxHealth);
        }

        public void ClampHealth(float maximum) => ChangeHealth(0, maximum);
        public void ChangeHealth(float value, float maximum)
        {
            if (!float.IsFinite(value)) throw new ArgumentOutOfRangeException(nameof(value));
            Health = Mathf.Clamp(Health + value, 0, maximum);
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
