using System;
using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Timing;

namespace MochiGrove.Gameplay.Runtime.Abilities
{
    // Actor-owned resources. This class never occupies an action slot or modifies authored assets.
    public sealed class AbilityBudget
    {
        private readonly Dictionary<string, long> readyAt = new Dictionary<string, long>(StringComparer.Ordinal);
        private float maximum;
        private readonly float regenerationPerTick;
        private readonly int delayTicks;
        private long lastStep;
        private long lastSpend;
        public float Mana { get; private set; }
        public float MaximumMana => maximum;

        public void SetMaximum(float value)
        {
            if (!float.IsFinite(value) || value <= 0) throw new ArgumentOutOfRangeException(nameof(value));
            maximum = value;
            Mana = Math.Min(Mana, maximum);
        }

        public void RestoreMana(float value)
        {
            if (!float.IsFinite(value) || value < 0) throw new ArgumentOutOfRangeException(nameof(value));
            Mana = Math.Min(value, maximum);
        }

        public long RemainingCooldown(string id, long tick) =>
            id != null && readyAt.TryGetValue(id, out long ready) ? Math.Max(0, ready - tick) : 0;

        /// <summary>AbilityBudget appends live cooldown deadlines in ordinal skill order for checkpoint capture.</summary>
        public void CollectCooldowns(long tick, List<(string SkillId, long ReadyTick)> destination)
        {
            if (tick < 0) throw new ArgumentOutOfRangeException(nameof(tick));
            if (destination == null) throw new ArgumentNullException(nameof(destination));

            int start = destination.Count;
            foreach (var cooldown in readyAt)
            {
                if (cooldown.Value > tick)
                    destination.Add((cooldown.Key, cooldown.Value));
            }

            destination.Sort(start, destination.Count - start,
                Comparer<(string SkillId, long ReadyTick)>.Create((left, right) =>
                    StringComparer.Ordinal.Compare(left.SkillId, right.SkillId)));
        }

        public void RestoreCooldown(string id, long remaining, long tick)
        {
            if (string.IsNullOrWhiteSpace(id) || remaining < 0 || tick < 0 || tick > long.MaxValue - remaining)
                throw new ArgumentException("Invalid restored ability cooldown.");
            if (remaining > 0) readyAt[id] = tick + remaining;
        }

        public AbilityBudget(float maximumMana, float regenerationPerSecond, int regenerationDelayTicks)
        {
            if (!float.IsFinite(maximumMana) || maximumMana <= 0 || !float.IsFinite(regenerationPerSecond) ||
                regenerationPerSecond < 0 || regenerationDelayTicks < 0) throw new ArgumentException("Invalid mana configuration.");
            maximum = maximumMana; regenerationPerTick = regenerationPerSecond / SimulationClock.TicksPerSecond;
            delayTicks = regenerationDelayTicks;
            Reset(0);
        }

        public AbilityFailure Check(string id, float cost, long tick)
        {
            if (string.IsNullOrWhiteSpace(id) || !float.IsFinite(cost) || cost < 0 || tick < lastStep)
                return AbilityFailure.InvalidRequest;
            if (readyAt.TryGetValue(id, out long ready) && tick < ready) return AbilityFailure.Cooldown;
            return Mana >= cost ? AbilityFailure.None : AbilityFailure.InsufficientMana;
        }

        public AbilityFailure TryCommit(string id, float cost, int cooldownTicks, long tick)
        {
            var result = Check(id, cost, tick);
            if (result != AbilityFailure.None) return result;
            if (cooldownTicks < 0 || tick > long.MaxValue - cooldownTicks) return AbilityFailure.InvalidRequest;
            Mana -= cost;
            lastSpend = tick;
            readyAt[id] = tick + cooldownTicks;
            return AbilityFailure.None;
        }

        public void Step(long tick)
        {
            if (tick < lastStep) throw new ArgumentOutOfRangeException(nameof(tick), "Reset explicitly before rewinding gameplay time.");
            long regenerationStart = Math.Max(lastStep, lastSpend + delayTicks);
            if (tick > regenerationStart) Mana = Math.Min(maximum, Mana + (tick - regenerationStart) * regenerationPerTick);
            lastStep = tick;
        }

        public void Reset(long tick)
        {
            if (tick < 0) throw new ArgumentOutOfRangeException(nameof(tick));
            Mana = maximum; lastStep = tick; lastSpend = tick - delayTicks;
            readyAt.Clear();
        }
    }
}
