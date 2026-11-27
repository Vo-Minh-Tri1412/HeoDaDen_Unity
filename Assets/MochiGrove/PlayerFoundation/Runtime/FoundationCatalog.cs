using System;
using UnityEngine;

namespace MochiGrove.PlayerFoundation.Runtime
{
    [CreateAssetMenu(menuName = "MochiGrove/Player Foundation/Catalog")]
    public sealed class FoundationCatalog : ScriptableObject
    {
        [SerializeField] private FoundationItem[] items;
        [SerializeField] private FoundationSpell[] spells;
        [SerializeField] private FoundationStack[] starterInventory;
        [SerializeField] private FoundationBinding[] starterHotbar;
        [SerializeField] private string insightItemId = "skill.insight";
        [SerializeField, Range(1, 120)] private int capacity = 24;
        [SerializeField, Min(1)] private float maxHealth = 100, maxMana = 100;
        [SerializeField, Min(.1f)] private float foodSeconds = 1, drinkSeconds = .75f, restSeconds = 8;
        [SerializeField, Min(0)] private float hungerPerSecond = .15f, thirstPerSecond = .23f, fatiguePerSecond = .12f;
        [SerializeField, Min(0)] private float coldLossPerSecond = 3, shelteredGainPerSecond = 4;

        public FoundationItem[] Items => items;
        public FoundationSpell[] Spells => spells;
        public FoundationStack[] StarterInventory => starterInventory;
        public FoundationBinding[] StarterHotbar => starterHotbar;
        public string InsightItemId => insightItemId;
        public int Capacity => capacity;
        public float MaxHealth => maxHealth;
        public float MaxMana => maxMana;
        public float FoodSeconds => foodSeconds;
        public float DrinkSeconds => drinkSeconds;
        public float RestSeconds => restSeconds;
        public float HungerPerSecond => hungerPerSecond;
        public float ThirstPerSecond => thirstPerSecond;
        public float FatiguePerSecond => fatiguePerSecond;
        public float ColdLossPerSecond => coldLossPerSecond;
        public float ShelteredGainPerSecond => shelteredGainPerSecond;

        public void ValidateTiming()
        {
            if (items == null || items.Length == 0 || spells == null || spells.Length == 0 || capacity < 1 ||
                !Positive(maxHealth) || !Positive(maxMana) || !Positive(foodSeconds) || !Positive(drinkSeconds) ||
                !Positive(restSeconds) || !Nonnegative(hungerPerSecond) || !Nonnegative(thirstPerSecond) ||
                !Nonnegative(fatiguePerSecond) || !Nonnegative(coldLossPerSecond) || !Nonnegative(shelteredGainPerSecond))
                throw new InvalidOperationException("Foundation catalog has invalid inventory or tuning.");
        }

        private static bool Positive(float value) => float.IsFinite(value) && value > 0;
        private static bool Nonnegative(float value) => float.IsFinite(value) && value >= 0;
    }
}
