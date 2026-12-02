using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.PlayerFoundation.Contracts
{
    public readonly struct PlayerStats
    {
        public float Attack { get; }
        public float Defense { get; }
        public float MaxHealth { get; }
        public float MaxMana { get; }
        public float MoveSpeed { get; }
        /// <summary>Cold protection from clothing (separate from damage defense).</summary>
        public float Insulation { get; }

        public PlayerStats(float attack, float defense, float maxHealth, float maxMana, float moveSpeed, float insulation = 0)
        {
            Attack = attack;
            Defense = defense;
            MaxHealth = maxHealth;
            MaxMana = maxMana;
            MoveSpeed = moveSpeed;
            Insulation = insulation;
        }
    }
}
