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
        public string DeathCause { get; }
        public IReadOnlyList<PlayerObjectiveView> Objectives { get; }
        public OutcomeRecord Outcome { get; }
        public string SidePrompt { get; }
        public float WorldHour { get; }
        public bool IsFoggy { get; }
        public bool IsChilled { get; }
        public bool IsBurning { get; }
        public bool IsWet { get; }
        public bool IsExhausted { get; }
        public float CarryPace { get; }
        public float CarriedMass { get; }
        public float MaxCarryMass { get; }
        public InteractPromptView? InteractPrompt { get; }
        public TitanHudView? Titan { get; }
        public MountHudView? Mount { get; }
        public ScoutOrbHudView? ScoutOrb { get; }
        public ActiveCastHudView CastHints { get; }
        public PlayerToastView? LatestToast { get; }
        public bool IsPaused { get; }
        public IReadOnlyList<string> CompletedObjectiveIds { get; }

        public PlayerViewState(float health, float maxHealth, float mana, float maxMana, float hunger, float thirst, float warmth, float rest, double worldSeconds, Vector3 position, float headingDegrees, PlayerPanel panel, int selectedHotbar, bool sheltered, bool sleeping, string feedback, PlayerStats stats, IReadOnlyList<ItemView> inventory, IReadOnlyList<EquipmentView> equipment, IReadOnlyList<SpellView> spells, IReadOnlyList<HotbarView> hotbar, float coldExposure = 0, Vector3? waypoint = null,
            IReadOnlyList<PlayerMapObservation> observations = null, bool equipmentAvailable = true,
            IReadOnlyList<ContainerView> containers = null, bool backpackWorn = true, bool recovering = false,
            float recoveryProgress = 0, IReadOnlyList<PlayerObjectiveView> objectives = null, OutcomeRecord outcome = null,
            string sidePrompt = null, float worldHour = 0, bool isFoggy = false, bool isChilled = false,
            bool isBurning = false, bool isWet = false, bool isExhausted = false, float carryPace = 1,
            float carriedMass = 0, float maxCarryMass = 0, InteractPromptView? interactPrompt = null,
            TitanHudView? titan = null, MountHudView? mount = null, ScoutOrbHudView? scoutOrb = null,
            ActiveCastHudView castHints = default, PlayerToastView? latestToast = null, bool isPaused = false,
            IReadOnlyList<string> completedObjectiveIds = null, string deathCause = null)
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
            DeathCause = deathCause;
            Objectives = objectives ?? Array.Empty<PlayerObjectiveView>();
            Outcome = outcome;
            SidePrompt = sidePrompt;
            WorldHour = worldHour;
            IsFoggy = isFoggy;
            IsChilled = isChilled;
            IsBurning = isBurning;
            IsWet = isWet;
            IsExhausted = isExhausted;
            CarryPace = carryPace;
            CarriedMass = carriedMass;
            MaxCarryMass = maxCarryMass;
            InteractPrompt = interactPrompt;
            Titan = titan;
            Mount = mount;
            ScoutOrb = scoutOrb;
            CastHints = castHints;
            LatestToast = latestToast;
            IsPaused = isPaused;
            CompletedObjectiveIds = completedObjectiveIds ?? Array.Empty<string>();
        }
    }
}
