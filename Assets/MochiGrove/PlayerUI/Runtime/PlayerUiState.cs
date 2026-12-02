using System;
using UnityEngine;

namespace MochiGrove.PlayerUI
{
    internal enum PlayerUiScreen { Hud, Character, Equipment, Inventory, Spellbook, WorldMap, StyleGuide }
    internal enum PlayerUiCommandKind
    {
        ActivateHotbar, ActivateQuickItem, AssignHotbar, AssignItem, ClearHotbar, UseItem, UseInstance, QuickUse,
        MoveItem, DropItem, Equip, Unequip, UpgradeSkill, SetWaypoint, ClearWaypoint
    }

    internal readonly struct PlayerUiCommand
    {
        public readonly PlayerUiCommandKind Kind;
        public readonly string Id;
        public readonly int Slot;
        public readonly Vector2 MapPosition;
        public readonly int Quantity;
        public readonly string ContainerId;
        public readonly int GridX;
        public readonly int GridY;
        public readonly bool Rotated;

        public PlayerUiCommand(PlayerUiCommandKind kind, string id = null, int slot = -1, Vector2 mapPosition = default,
            int quantity = 1, string containerId = null, int gridX = 0, int gridY = 0, bool rotated = false)
        {
            Kind = kind;
            Id = id;
            Slot = slot;
            MapPosition = mapPosition;
            Quantity = quantity;
            ContainerId = containerId;
            GridX = gridX;
            GridY = gridY;
            Rotated = rotated;
        }
    }

    internal enum PlayerUiNeed { Hunger, Thirst, Sleepiness, Cold }
    internal enum PlayerUiMapCategory { Settlement, Landmark, Water, Region, Route, Undiscovered }
    internal enum PlayerUiSkillSchool { Earth, Light, Shadow, Utility, Survival }

    internal struct PlayerUiMeter
    {
        public float Current;
        public float Maximum;
        public float Fraction => Maximum > 0 ? Mathf.Clamp01(Current / Maximum) : 0;
    }

    internal sealed class PlayerUiState
    {
        public PlayerUiMeter Health;
        public PlayerUiMeter Mana;
        public string CharacterName;
        public string CharacterClass;
        public string CharacterLevel;
        public float Experience;
        public Texture CharacterPreview;
        public Sprite Portrait;
        public PlayerUiNeedState[] Needs = Array.Empty<PlayerUiNeedState>();
        public PlayerUiEntry[] Hotbar = Array.Empty<PlayerUiEntry>();
        public PlayerUiEntry[] QuickItems = Array.Empty<PlayerUiEntry>();
        public PlayerUiEntry[] Inventory = Array.Empty<PlayerUiEntry>();
        public PlayerUiContainer[] Containers = Array.Empty<PlayerUiContainer>();
        public bool BackpackWorn = true;
        public bool Recovering;
        public float RecoveryProgress;
        public PlayerUiGearSlot[] Equipment = Array.Empty<PlayerUiGearSlot>();
        public PlayerUiSkill[] Skills = Array.Empty<PlayerUiSkill>();
        public PlayerUiQuest[] Quests = Array.Empty<PlayerUiQuest>();
        public PlayerUiStat[] CharacterStats = Array.Empty<PlayerUiStat>();
        public PlayerUiStat[] Resistances = Array.Empty<PlayerUiStat>();
        public PlayerUiStat[] SurvivalBonuses = Array.Empty<PlayerUiStat>();
        public int SkillPoints;
        public string Feedback;
        public PlayerUiMap Map;
    }

    internal sealed class PlayerUiContainer
    {
        public string Id;
        public string Kind;
        public string Title;
        public int Width;
        public int Height;
        public bool Personal;
        public PlayerUiGridCell[] Cells = Array.Empty<PlayerUiGridCell>();
    }

    internal sealed class PlayerUiGridCell
    {
        public string InstanceId;
        public PlayerUiEntry Item;
        public int X;
        public int Y;
        public int Width;
        public int Height;
        public bool Rotated;
        public bool Usable;
    }

    internal struct PlayerUiNeedState
    {
        public PlayerUiNeed Kind;
        // Intensities use [0,1], increasing with severity.
        public float Severity;
    }

    internal struct PlayerUiStat
    {
        public string Name;
        public string Value;
        public string Delta;
        public int DeltaDirection;
    }

    internal class PlayerUiEntry
    {
        public string Id;
        public string Name;
        public string Category;
        public string Description;
        public string DisabledReason;
        public Sprite Icon;
        public Color Accent;
        public int Quantity;
        public float CooldownRemaining;
        public float CooldownFraction;
        public bool Selected;
        public bool CanUse;
        public bool CanEquip;
        public bool CanUnequip;
        public string EquipmentSlotId;
        public PlayerUiStat[] Stats = Array.Empty<PlayerUiStat>();
    }

    internal sealed class PlayerUiGearSlot
    {
        public string Id;
        public string Name;
        public Sprite EmptyIcon;
        public PlayerUiEntry Equipped;
    }

    internal sealed class PlayerUiSkill : PlayerUiEntry
    {
        public PlayerUiSkillSchool School;
        public int Tier;
        public int Level;
        public int MaxLevel;
        public int UpgradeCost;
        public bool Locked;
        public bool CanAssign;
        public bool CanUpgrade;
        public string ManaCost;
        public string Cooldown;
        public string Area;
        public string[] PrerequisiteIds = Array.Empty<string>();
        public PlayerUiStat[] Prerequisites = Array.Empty<PlayerUiStat>();
        public PlayerUiStat[] LevelEffects = Array.Empty<PlayerUiStat>();
    }

    internal struct PlayerUiQuest
    {
        public string Title;
        public string Objective;
        public bool Tracked;
        public bool Complete;
    }

    internal sealed class PlayerUiMap
    {
        public Texture Texture;
        public Texture MinimapTexture;
        public Texture WaterOverlay;
        public Vector2 PlayerPosition;
        public float PlayerHeading;
        public bool HasPlayerPosition;
        public string Coordinates;
        public float WidthMetres;
        public PlayerUiMapMarker[] Markers = Array.Empty<PlayerUiMapMarker>();
        public PlayerUiMapRegion Region;
        public Vector2? Waypoint;
    }

    internal sealed class PlayerUiMapMarker
    {
        public bool Observation;
        internal float Opacity = 1;
        public string Id;
        public string Name;
        public string Description;
        public string Distance;
        public float DistanceMetres;
        public PlayerUiMapCategory Category;
        public Vector2 Position;
        public Sprite Icon;
        public PlayerUiMapRegion Region;
    }

    internal sealed class PlayerUiMapRegion
    {
        public string Name;
        public string Coordinates;
        public Texture Image;
        public Rect ImageCrop = new Rect(0, 0, 1, 1);
    }
}
