using System;
using UnityEngine;

namespace MochiGrove.PlayerFoundation.Runtime
{
    [Serializable]
    public sealed class FoundationSnapshot
    {
        public const int Version = 2;
        public int schemaVersion;
        public FoundationStack[] inventory; // v1 only; v2 keeps items in containers
        public MochiGrove.Inventory.InventorySnapshot containers;
        public FoundationGear[] equipment;
        public FoundationBinding[] hotbar;
        public string[] unlocked;
        public FoundationCooldown[] cooldowns;
        public string activeSpell;
        public int selectedHotbar;
        public float health, mana, hunger, thirst, warmth, rest;
        public double seconds;
        public bool hasWaypoint;
        public Vector2 waypointUv;
    }
}
