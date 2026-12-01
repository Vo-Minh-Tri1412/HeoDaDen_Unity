using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace MochiGrove.TitanMission.Runtime
{
    internal sealed class ExpeditionRules
    {
        private readonly ExpeditionTuning tuning;
        private readonly Dictionary<string, WildlifeSpawn> species = new Dictionary<string, WildlifeSpawn>(StringComparer.Ordinal);
        private readonly Dictionary<string, WildlifeRecord> animals = new Dictionary<string, WildlifeRecord>(StringComparer.Ordinal);
        internal ExpeditionState State { get; }
        internal bool WearingBackpack => State.backpack == BackpackLocation.Worn;
        internal float Scent => Mathf.Lerp(tuning.chilledScent, 1, TemperatureFactor) * State.eggFreshness;
        internal float Attraction => Scent * Mathf.Lerp(.55f, 1.25f, State.titanHunger / 100);
        private float TemperatureFactor => Mathf.InverseLerp(tuning.coldEggC, tuning.ambientEggC, State.eggC);

        internal ExpeditionRules(ExpeditionTuning profile, ExpeditionState restored = null, bool usesThermalWorld = false)
        {
            tuning = profile;
            if (!tuning || tuning.wildlife == null || tuning.mountUnits < 1 || tuning.mountUnits > 100 ||
                !Finite(tuning.mountOrigin) || !Positive(tuning.mountSpeed) || !Positive(tuning.mountAlarmRange) ||
                !Positive(tuning.mountAlarmSeconds) || !Positive(tuning.staminaDrain) || !Positive(tuning.staminaRecovery) ||
                !float.IsFinite(tuning.ambientEggC) || !float.IsFinite(tuning.coldEggC) || tuning.coldEggC >= tuning.ambientEggC ||
                !Positive(tuning.eggTemperatureRate) || !Positive(tuning.warmSpoilSeconds) ||
                !Fraction(tuning.chilledScent) || !Fraction(tuning.chilledSpoil) || !Positive(tuning.titanRestSeconds) ||
                !Positive(tuning.titanMealSatiety) || !Positive(tuning.titanHungerRate) || !Positive(tuning.titanMoveFatigue) ||
                !Percent(tuning.titanRestThreshold) || !Positive(tuning.darkSeconds) || !Fraction(tuning.darkVisionRangeFactor))
                throw new InvalidOperationException("Invalid expedition tuning.");
            var initial = new WildlifeRecord[tuning.wildlife.Length];
            for (int i = 0; i < initial.Length; i++)
            {
                var spawn = tuning.wildlife[i];
                if (spawn == null || string.IsNullOrWhiteSpace(spawn.id) || !Finite(spawn.origin) ||
                    !spawn.species || !Positive(spawn.species.health) || !Positive(spawn.species.foodSense) ||
                    !Positive(spawn.species.fearRange) || !Positive(spawn.species.speed) || !Positive(spawn.species.forageRadius) ||
                    spawn.species.loot == null || spawn.species.loot.Length == 0 || !ValidStacks(spawn.species.loot) ||
                    !species.TryAdd(spawn.id, spawn)) throw new InvalidOperationException("Invalid wildlife spawning or loot.");
                initial[i] = new WildlifeRecord { id = spawn.id, position = spawn.origin, health = spawn.species.health };
            }

            State = restored ?? new ExpeditionState { wildlife = initial, mount = tuning.mountOrigin, eggC = tuning.ambientEggC };
            ValidateState(usesThermalWorld);
        }

        private void ValidateState(bool usesThermalWorld)
        {
            if (State.wildlife == null || State.wildlife.Length != species.Count ||
                !Enum.IsDefined(typeof(BackpackLocation), State.backpack) || !Finite(State.mount) ||
                !Percent(State.mountStamina) || !TimeValue(State.mountAlarmUntil) || !TimeValue(State.titanRestUntil) ||
                !TimeValue(State.darkUntil) || !Finite(State.darkPosition) ||
                !Percent(State.titanHunger) || !Percent(State.titanFatigue) || !Fraction(State.eggFreshness) ||
                !float.IsFinite(State.eggC) || (usesThermalWorld ? State.eggC < -273.15f :
                    State.eggC < tuning.coldEggC || State.eggC > tuning.ambientEggC) ||
                State.eggsEatenByTitan < 0 || State.eggsEatenByWildlife < 0 ||
                State.cargo == null || !ValidStacks(State.cargo) || Units(State.cargo) > tuning.mountUnits)
                throw new InvalidDataException("Invalid expedition save.");
            foreach (var record in State.wildlife)
            {
                if (record == null || record.id == null || !species.TryGetValue(record.id, out var spawn) ||
                    !animals.TryAdd(record.id, record) || !Finite(record.position) || !float.IsFinite(record.health) ||
                    record.health < 0 || record.health > spawn.species.health ||
                    (record.health == 0) != (record.diedAt >= 0) || (record.diedAt != -1 && !TimeValue(record.diedAt)) ||
                    record.remaining == null || !ValidStacks(record.remaining) ||
                    (record.health > 0 && record.remaining.Length > 0))
                    throw new InvalidDataException("Invalid expedition wildlife record.");
                foreach (var remaining in record.remaining)
                    if (!Array.Exists(spawn.species.loot, row => row.id == remaining.id && row.quantity >= remaining.quantity))
                        throw new InvalidDataException("Corpse contents exceed its loot table.");
            }
        }

        internal WildlifeRecord Animal(string id) => animals.TryGetValue(id, out var value) ? value : null;
        internal WildlifeSpawn Spawn(string id) => species[id];

        internal float Hit(string id, float damage, double now)
        {
            var record = Animal(id);
            if (record == null || record.health <= 0 || !Positive(damage)) return 0;
            float applied = Mathf.Min(record.health, damage);
            record.health -= applied;
            if (record.health > 0) return applied;
            record.diedAt = now;
            record.remaining = (SupplyStack[])species[id].species.loot.Clone();
            return applied;
        }

        internal bool TransferLoot(WildlifeRecord record, Func<SupplyStack[], bool> insert)
        {
            if (record == null || record.health > 0 || record.remaining.Length == 0 ||
                !insert((SupplyStack[])record.remaining.Clone())) return false;
            record.remaining = Array.Empty<SupplyStack>();
            return true;
        }

        internal void ResetEgg()
        {
            State.eggC = tuning.ambientEggC;
            State.eggFreshness = 1;
        }

        internal void ChillEgg() => State.eggC = tuning.coldEggC;

        internal void Tick(float dt, bool hasEgg)
        {
            if (hasEgg)
            {
                State.eggFreshness = Mathf.Max(0, State.eggFreshness -
                    dt * Mathf.Lerp(tuning.chilledSpoil, 1, TemperatureFactor) / tuning.warmSpoilSeconds);
                State.eggC = Mathf.MoveTowards(State.eggC, tuning.ambientEggC, dt * tuning.eggTemperatureRate);
            }
            State.titanHunger = Mathf.Min(100, State.titanHunger + tuning.titanHungerRate * dt);
        }

        internal void TitanMoved(float dt, double now)
        {
            State.titanFatigue = Mathf.Min(100, State.titanFatigue + dt * tuning.titanMoveFatigue);
            if (State.titanFatigue >= tuning.titanRestThreshold)
                State.titanRestUntil = now + tuning.titanRestSeconds;
        }

        internal void TitanRested(float dt) =>
            State.titanFatigue = Mathf.Max(0, State.titanFatigue - dt * 100 / tuning.titanRestSeconds);

        internal void EatEgg(bool titan, double now)
        {
            if (!titan) { State.eggsEatenByWildlife++; return; }
            State.eggsEatenByTitan++;
            State.titanHunger = Mathf.Max(0, State.titanHunger - tuning.titanMealSatiety);
            if (State.titanHunger < 26)
                State.titanRestUntil = now + tuning.titanRestSeconds;
        }

        internal int CargoUnits => (int)Units(State.cargo);
        internal int CargoCapacity => tuning.mountUnits;
        private static long Units(SupplyStack[] rows)
        {
            long count = 0;
            foreach (var row in rows) count += row.quantity;
            return count;
        }

        private static bool ValidStacks(SupplyStack[] rows)
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var row in rows)
                if (string.IsNullOrWhiteSpace(row.id) || row.quantity < 1 || !ids.Add(row.id)) return false;
            return true;
        }

        private static bool TimeValue(double value) => double.IsFinite(value) && value >= 0;
        private static bool Positive(float value) => float.IsFinite(value) && value > 0;
        private static bool Percent(float value) => float.IsFinite(value) && value >= 0 && value <= 100;
        private static bool Fraction(float value) => float.IsFinite(value) && value >= 0 && value <= 1;
        private static bool Finite(Vector3 p) => float.IsFinite(p.x) && float.IsFinite(p.y) && float.IsFinite(p.z);
    }
}
