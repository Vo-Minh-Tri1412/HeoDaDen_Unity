using System;
using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.PlayerFoundation.Contracts
{
    public sealed class PlayerViewState
    {
        public float Health { get; }
        public float MaxHealth { get; }
        public float Mana { get; }
        public float MaxMana { get; }
        public float Hunger { get; }
        public float Thirst { get; }
        public float Warmth { get; }
        public float Rest { get; }
        public double WorldSeconds { get; }
        public Vector3 Position { get; }
        public float HeadingDegrees { get; }
        public PlayerPanel Panel { get; }
        public int SelectedHotbar { get; }
        public bool Sheltered { get; }
        public bool Sleeping { get; }
        public string Feedback { get; }
        public PlayerStats Stats { get; }
        public IReadOnlyList<ItemView> Inventory { get; }
        public IReadOnlyList<EquipmentView> Equipment { get; }
        public IReadOnlyList<SpellView> Spells { get; }
        public IReadOnlyList<HotbarView> Hotbar { get; }
        public float ColdExposure { get; }
        public Vector3? Waypoint { get; }
        public IReadOnlyList<PlayerMapObservation> Observations { get; }
        public bool EquipmentAvailable { get; }
        /// <summary>Grid containers the player can see now. First is always the body pockets.</summary>
        public IReadOnlyList<ContainerView> Containers { get; }
        public bool BackpackWorn { get; }
        /// <summary>Respawn recovery in progress: world is fast-forwarding, input is limited.</summary>
        public bool Recovering { get; }
        public float RecoveryProgress { get; }
        public IReadOnlyList<PlayerObjectiveView> Objectives { get; }
        public OutcomeRecord Outcome { get; }

        public PlayerViewState(float health, float maxHealth, float mana, float maxMana, float hunger, float thirst, float warmth, float rest, double worldSeconds, Vector3 position, float headingDegrees, PlayerPanel panel, int selectedHotbar, bool sheltered, bool sleeping, string feedback, PlayerStats stats, IReadOnlyList<ItemView> inventory, IReadOnlyList<EquipmentView> equipment, IReadOnlyList<SpellView> spells, IReadOnlyList<HotbarView> hotbar, float coldExposure = 0, Vector3? waypoint = null,
            IReadOnlyList<PlayerMapObservation> observations = null, bool equipmentAvailable = true,
            IReadOnlyList<ContainerView> containers = null, bool backpackWorn = true, bool recovering = false,
            float recoveryProgress = 0, IReadOnlyList<PlayerObjectiveView> objectives = null, OutcomeRecord outcome = null)
        {
            Health = health;
            MaxHealth = maxHealth;
            Mana = mana;
            MaxMana = maxMana;
            Hunger = hunger;
            Thirst = thirst;
            Warmth = warmth;
            Rest = rest;
            WorldSeconds = worldSeconds;
            Position = position;
            HeadingDegrees = headingDegrees;
            Panel = panel;
            SelectedHotbar = selectedHotbar;
            Sheltered = sheltered;
            Sleeping = sleeping;
            Feedback = feedback;
            Stats = stats;
            Inventory = inventory;
            Equipment = equipment;
            Spells = spells;
            Hotbar = hotbar;
            ColdExposure = coldExposure;
            Waypoint = waypoint;
            Observations = observations ?? Array.Empty<PlayerMapObservation>();
            EquipmentAvailable = equipmentAvailable;
            Containers = containers ?? Array.Empty<ContainerView>();
            BackpackWorn = backpackWorn;
            Recovering = recovering;
            RecoveryProgress = recoveryProgress;
            Objectives = objectives ?? Array.Empty<PlayerObjectiveView>();
            Outcome = outcome;
        }
    }
}
