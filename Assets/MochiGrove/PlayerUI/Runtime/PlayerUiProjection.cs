using System;
using System.Collections.Generic;
using MochiGrove.PlayerFoundation.Contracts;
using UnityEngine;

namespace MochiGrove.PlayerUI
{
    internal sealed class PlayerUiProjection
    {
        private readonly PlayerUiLayout _ui;
        private IPlayerMapSource _map;
        private PlayerUiMapMarker[] _markers;
        private readonly Texture _water;

        internal PlayerUiProjection(PlayerUiLayout ui, Texture water)
        {
            _ui = ui;
            _water = water;
        }

        internal void Reset()
        {
            _map = null;
            _markers = null;

        }

        internal PlayerUiState Read(IPlayerFoundation session, PlayerViewState source, bool includeMapDetails)
        {
            int insight = 0;
            var inventory = new PlayerUiEntry[source.Inventory.Count];
            var quick = new PlayerUiEntry[2];
            for (int i = 0; i < inventory.Length; i++)
            {
                var item = source.Inventory[i];
                var entry = Item(item, equipped: false, source.EquipmentAvailable);
                inventory[i] = entry;
                if (item.Id == "skill.insight") insight = item.Quantity;
                if (item.Kind == ItemKind.Food && quick[0] == null) quick[0] = entry;
                if (item.Kind == ItemKind.Drink && quick[1] == null) quick[1] = entry;
            }
            var spells = Spells(source.Spells, insight);
            var hotbar = new PlayerUiEntry[8];
            foreach (var binding in source.Hotbar)
            {
                if (binding.Slot < 1 || binding.Slot > hotbar.Length || binding.Kind == HotbarKind.Empty ||
                    string.IsNullOrEmpty(binding.Id)) continue;
                var spell = Array.Find(spells, candidate => candidate.Id == binding.Id);
                var item = Array.Find(inventory, candidate => candidate.Id == binding.Id);
                var details = (PlayerUiEntry)spell ?? item;
                float maximum = binding.CooldownSeconds;
                if (maximum <= 0 && spell != null)
                {
                    foreach (var data in source.Spells)
                        if (data.Id == spell.Id) { maximum = data.CooldownSeconds; break; }
                }
                hotbar[binding.Slot - 1] = new PlayerUiEntry
                {
                    Id = binding.Id,
                    Name = binding.Name,
                    Category = details?.Category,
                    Description = details?.Description,
                    Icon = binding.Kind == HotbarKind.Item ? ItemIcon(binding.Id, binding.Icon) : ElementIcon(binding.Id, binding.Icon),
                    Accent = binding.Kind == HotbarKind.Spell ? ElementAccent(binding.Id) : default,
                    Quantity = binding.Quantity,
                    CooldownRemaining = binding.CooldownRemaining,
                    CooldownFraction = maximum > 0 ? binding.CooldownRemaining / maximum : 0,
                    Selected = source.SelectedHotbar == binding.Slot,
                    CanUse = true
                };
            }

            var equipment = new PlayerUiGearSlot[10];
            foreach (var gear in source.Equipment)
            {
                int index;
                string icon;
                switch (gear.Slot)
                {
                    case EquipmentSlot.Head: index = 0; icon = "slot_head"; break;
                    case EquipmentSlot.Body: index = 1; icon = "slot_chest"; break;
                    case EquipmentSlot.Hands: index = 2; icon = "slot_hands"; break;
                    case EquipmentSlot.Feet: index = 3; icon = "slot_feet"; break;
                    case EquipmentSlot.MainHand: index = 4; icon = "slot_main_hand"; break;
                    case EquipmentSlot.Accessory: index = 6; icon = "slot_ring"; break;
                    case EquipmentSlot.OffHand: index = 9; icon = "slot_off_hand"; break;
                    default: continue;
                }
                equipment[index] = new PlayerUiGearSlot
                {
                    Id = gear.Slot.ToString(),
                    EmptyIcon = _ui.Icon(icon),
                    Equipped = string.IsNullOrEmpty(gear.Item.Id) ? null : Item(gear.Item, equipped: true)
                };
            }

            var containers = ProjectContainers(source.Containers, source.EquipmentAvailable);

            return new PlayerUiState
            {
                Health = new PlayerUiMeter { Current = source.Health, Maximum = source.MaxHealth },
                Mana = new PlayerUiMeter { Current = source.Mana, Maximum = source.MaxMana },
                CharacterPreview = session.EquipmentPreview,
                CharacterStats = StatRows(source.Stats),
                Feedback = source.Feedback,
                Hotbar = hotbar,
                QuickItems = quick,
                Inventory = inventory,
                Containers = containers,
                BackpackWorn = source.BackpackWorn,
                Recovering = source.Recovering,
                RecoveryProgress = source.RecoveryProgress,
                Quests = ProjectObjectives(source.Objectives),
                Equipment = equipment,
                Skills = spells,
                SkillPoints = insight,
                Map = ReadMap(session.Map, source, includeMapDetails),
                Needs = new[]
                {
                    Need(PlayerUiNeed.Hunger, source.Hunger), Need(PlayerUiNeed.Thirst, source.Thirst),
                    Need(PlayerUiNeed.Sleepiness, source.Rest), Need(PlayerUiNeed.Cold, source.Warmth)
                }
            };
        }

        private static PlayerUiQuest[] ProjectObjectives(IReadOnlyList<PlayerObjectiveView> source)
        {
            if (source.Count == 0) return Array.Empty<PlayerUiQuest>();
            var quests = new PlayerUiQuest[source.Count];
            int index = 0;
            // The current HUD has two rows. Surface the next pending steps before completed history.
            foreach (bool complete in new[] { false, true })
                for (int i = 0; i < source.Count; i++)
                {
                    var objective = source[i];
                    if (objective.Complete != complete) continue;
                    quests[index++] = new PlayerUiQuest
                    {
                        Title = objective.Title,
                        Objective = objective.Text,
                        Complete = complete,
                        Tracked = !objective.Optional && (!complete || source.Count == 1)
                    };
                }
            return quests;
        }

        private PlayerUiContainer[] ProjectContainers(IReadOnlyList<ContainerView> source, bool equipmentAvailable)
        {
            if (source == null || source.Count == 0) return Array.Empty<PlayerUiContainer>();
            var result = new PlayerUiContainer[source.Count];
            for (int i = 0; i < source.Count; i++)
            {
                var container = source[i];
                var cells = new PlayerUiGridCell[container.Cells.Count];
                for (int j = 0; j < container.Cells.Count; j++)
                {
                    var cell = container.Cells[j];
                    var entry = Item(cell.Item, equipped: false, equipmentAvailable);
                    entry.CanUse = cell.Usable;
                    cells[j] = new PlayerUiGridCell
                    {
                        InstanceId = cell.InstanceId,
                        Item = entry,
                        X = cell.X,
                        Y = cell.Y,
                        Width = cell.Width,
                        Height = cell.Height,
                        Rotated = cell.Rotated,
                        Usable = cell.Usable
                    };
                }
                result[i] = new PlayerUiContainer
                {
                    Id = container.Id,
                    Kind = container.Kind,
                    Title = container.Title,
                    Width = container.Width,
                    Height = container.Height,
                    Personal = container.Personal,
                    Cells = cells
                };
            }
            return result;
        }

        private static PlayerUiNeedState Need(PlayerUiNeed kind, float fullness) => new PlayerUiNeedState
        {
            Kind = kind,
            Severity = 1 - Mathf.Clamp01(fullness / 100)
        };

        private PlayerUiEntry Item(ItemView item, bool equipped, bool equipmentAvailable = true) => new PlayerUiEntry
        {
            Id = item.Id,
            Name = item.Name,
            Description = item.Description,
            Category = item.Kind == ItemKind.Equipment ? item.Slot.ToString() : item.Kind.ToString(),
            EquipmentSlotId = item.Slot.ToString(),
            Quantity = item.Quantity,
            Icon = ItemIcon(item.Id, item.Icon),
            CanUse = !equipped && (item.Kind == ItemKind.Food || item.Kind == ItemKind.Drink),
            CanEquip = equipmentAvailable && !equipped && item.Kind == ItemKind.Equipment,
            CanUnequip = equipped,
            Stats = item.Kind == ItemKind.Equipment ? ModifierRows(item.Modifiers) : Array.Empty<PlayerUiStat>()
        };

        private PlayerUiSkill[] Spells(IReadOnlyList<SpellView> source, int insight)
        {
            var result = new PlayerUiSkill[source.Count];
            for (int i = 0; i < result.Length; i++)
            {
                var spell = source[i];
                var ids = new HashSet<string>();
                int tier = 0;
                bool prerequisiteMet = string.IsNullOrEmpty(spell.PrerequisiteId);
                string prerequisiteName = spell.PrerequisiteId;
                string ancestor = spell.PrerequisiteId;
                while (!string.IsNullOrEmpty(ancestor) && ids.Add(ancestor))
                {
                    int dependency = FindSpell(source, ancestor);
                    if (dependency < 0) break;
                    if (tier == 0)
                    {
                        prerequisiteName = source[dependency].Name;
                        prerequisiteMet = source[dependency].Unlocked;
                    }
                    tier++;
                    ancestor = source[dependency].PrerequisiteId;
                }

                result[i] = new PlayerUiSkill
                {
                    Id = spell.Id,
                    Name = spell.Name,
                    Description = spell.Description,
                    Icon = ElementIcon(spell.Id, spell.Icon),
                    Accent = ElementAccent(spell.Id),
                    Category = ElementCategory(spell.Id),
                    School = PlayerUiSkillSchool.Utility,
                    Tier = tier,
                    Locked = !spell.Unlocked,
                    CanAssign = spell.Unlocked,
                    CanUpgrade = !spell.Unlocked && prerequisiteMet && insight >= spell.UnlockCost,
                    UpgradeCost = spell.UnlockCost,
                    Level = spell.Unlocked ? 1 : 0,
                    MaxLevel = 1,
                    ManaCost = spell.ManaCost.ToString("0.##"),
                    Cooldown = $"{spell.CooldownSeconds:0.##} s",
                    CooldownRemaining = spell.CooldownRemaining,
                    CooldownFraction = spell.CooldownSeconds > 0 ? spell.CooldownRemaining / spell.CooldownSeconds : 0,
                    PrerequisiteIds = string.IsNullOrEmpty(spell.PrerequisiteId) ? Array.Empty<string>() : new[] { spell.PrerequisiteId },
                    Prerequisites = string.IsNullOrEmpty(prerequisiteName) ? Array.Empty<PlayerUiStat>() :
                        new[] { new PlayerUiStat { Name = prerequisiteName, Value = prerequisiteMet ? "✓ Learned" : "□ Required" } },
                    DisabledReason = spell.Unlocked ? null : !prerequisiteMet ? "Learn the prerequisite first" :
                        insight < spell.UnlockCost ? $"Requires {spell.UnlockCost} skill points" : null
                };
            }
            return result;
        }

        private Sprite ItemIcon(string id, Sprite fallback)
        {
            if (string.IsNullOrEmpty(id)) return fallback;
            var key = id.Substring(id.LastIndexOf('.') + 1).Replace('-', '_');
            return _ui.Icon(key switch
            {
                "insight" => "item_insight_shard",
                "lure_egg" => "item_titan_egg",
                "hide" => "item_beast_hide",
                _ => "item_" + key
            }) ?? fallback;
        }

        private Sprite ElementIcon(string id, Sprite fallback)
        {
            if (string.IsNullOrEmpty(id)) return fallback;
            if (id.Contains("cold") || id.Contains("ice")) return _ui.Icon("element_ice") ?? fallback;
            if (id == "sandbox.ignite") return _ui.Icon("element_fire") ?? fallback;
            if (id == "tuxedo-scout-orb-v1") return _ui.Icon("element_light") ?? fallback;
            if (id.Contains("dark")) return _ui.Icon("element_shadow") ?? fallback;
            foreach (string element in ElementIconIds)
                if (id.Contains(element)) return _ui.Icon("element_" + element) ?? fallback;
            return fallback;
        }

        private static readonly string[] ElementIconIds = { "fire", "earth", "wind", "light", "water" };

        internal Color ElementAccent(string id)
        {
            if (string.IsNullOrEmpty(id)) return _ui.Cyan;
            if (id.Contains("fire", StringComparison.OrdinalIgnoreCase) || id == "sandbox.ignite") return new Color32(255, 118, 72, 255);
            if (id.Contains("dark", StringComparison.OrdinalIgnoreCase)) return new Color32(186, 114, 255, 255);
            if (id.Contains("earth", StringComparison.OrdinalIgnoreCase)) return new Color32(214, 152, 74, 255);
            if (id.Contains("wind", StringComparison.OrdinalIgnoreCase)) return new Color32(118, 236, 178, 255);
            if (id.Contains("light", StringComparison.OrdinalIgnoreCase) || id.Contains("orb", StringComparison.OrdinalIgnoreCase))
                return new Color32(255, 222, 112, 255);
            if (id.Contains("water", StringComparison.OrdinalIgnoreCase)) return new Color32(66, 178, 255, 255);
            return _ui.Cyan;
        }

        private static string ElementCategory(string id)
        {
            if (string.IsNullOrEmpty(id)) return "Element";
            if (id.Contains("fire", StringComparison.OrdinalIgnoreCase)) return "Element · Fire";
            if (id.Contains("dark", StringComparison.OrdinalIgnoreCase)) return "Element · Shadow";
            if (id.Contains("earth", StringComparison.OrdinalIgnoreCase)) return "Element · Earth";
            if (id.Contains("wind", StringComparison.OrdinalIgnoreCase)) return "Element · Wind";
            if (id.Contains("orb", StringComparison.OrdinalIgnoreCase)) return "Variant · Scout";
            if (id.Contains("light", StringComparison.OrdinalIgnoreCase)) return "Element · Light";
            if (id.Contains("water", StringComparison.OrdinalIgnoreCase)) return "Element · Water";
            if (id.Contains("cold", StringComparison.OrdinalIgnoreCase) || id.Contains("ice", StringComparison.OrdinalIgnoreCase))
                return "Element · Ice";
            return "Skill";
        }

        private static int FindSpell(IReadOnlyList<SpellView> spells, string id)
        {
            for (int i = 0; i < spells.Count; i++)
                if (spells[i].Id == id) return i;
            return -1;
        }

        private PlayerUiMap ReadMap(IPlayerMapSource source, PlayerViewState view, bool includeDetails)
        {
            if (source?.Texture == null) return null;
            if (!ReferenceEquals(source, _map))
            {
                _map = source;
                _markers = Array.Empty<PlayerUiMapMarker>();
                var points = source.Points;
                if (points != null)
                {
                    _markers = new PlayerUiMapMarker[points.Count];
                    for (int i = 0; i < _markers.Length; i++)
                    {
                        var point = points[i];
                        var category = ToMapCategory(point.Category);
                        _markers[i] = new PlayerUiMapMarker
                        {
                            Id = point.Id,
                            Name = point.Name,
                            Position = source.WorldToUv(point.Position),
                            Category = category,
                            Icon = _ui.Icon(category == PlayerUiMapCategory.Settlement ? "map_settlement" : "map_landmark"),
                            Region = Region(source, point.Position)
                        };
                    }
                }
            }
            if (includeDetails)
            {
                for (int i = 0; i < _markers.Length; i++)
                {
                    var position = source.Points[i].Position;
                    var delta = new Vector2(position.x - view.Position.x, position.z - view.Position.z);
                    _markers[i].DistanceMetres = delta.magnitude;
                    _markers[i].Distance = $"≈ {delta.magnitude / 1000:0.0} km";
                }
            }
            var markers = _markers;
            if (view.Observations.Count > 0)
            {
                markers = new PlayerUiMapMarker[_markers.Length + view.Observations.Count];
                Array.Copy(_markers, markers, _markers.Length);
                for (int i = 0; i < view.Observations.Count; i++)
                {
                    var observation = view.Observations[i];
                    var delta = observation.Position - view.Position;
                    float distance = new Vector2(delta.x, delta.z).magnitude;
                    string direction = observation.HasHeading ? $" · Heading {observation.Heading:0}°" : "";
                    var position = source.WorldToUv(observation.Position);
                    double age = Math.Max(0, view.WorldSeconds - observation.ObservedAt);
                    string ageLabel = age < 60 ? $"{age:0}s ago" : $"{Math.Floor(age / 60):0}m ago";
                    string icon = observation.Name switch
                    {
                        "The Blue" => "map_the_blue",
                        "Scout Guard" => "map_guard",
                        "Titan Egg" => "map_egg",
                        _ => "map_landmark"
                    };
                    markers[_markers.Length + i] = new PlayerUiMapMarker
                    {
                        Id = observation.Id,
                        Name = $"{observation.Name} · {ageLabel}",
                        Position = position,
                        Category = PlayerUiMapCategory.Landmark,
                        Icon = _ui.Icon(age >= 300 ? "map_stale_observation" : icon) ?? _ui.Icon(icon),
                        Region = Region(source, observation.Position),
                        DistanceMetres = distance,
                        Description = observation.Detail + direction,
                        Distance = $"≈ {distance:0} m",
                        Observation = true,
                        Opacity = age >= 300 ? .45f : age >= 60 ? .7f : 1
                    };
                }
            }
            var uv = source.WorldToUv(view.Position);
            return new PlayerUiMap
            {
                Texture = source.Texture,
                WaterOverlay = _water,
                PlayerPosition = uv,
                PlayerHeading = view.HeadingDegrees,
                HasPlayerPosition = uv.x >= 0 && uv.x <= 1 && uv.y >= 0 && uv.y <= 1,
                Coordinates = $"X: {view.Position.x:N0} m     Z: {view.Position.z:N0} m",
                WidthMetres = source.WorldXZ.width,
                Markers = markers,
                Waypoint = view.Waypoint.HasValue ? source.WorldToUv(view.Waypoint.Value) : (Vector2?)null,
                Region = includeDetails ? Region(source, view.Position) : null
            };
        }

        private static PlayerUiMapRegion Region(IPlayerMapSource source, Vector3 point)
        {
            var uv = source.WorldToUv(point);
            float centerX = Mathf.Clamp(uv.x, .11f, .89f);
            float centerY = Mathf.Clamp(uv.y, .038f, .962f);
            return new PlayerUiMapRegion
            {
                Name = source.RegionAt(point),
                Coordinates = $"X: {point.x:N0} m   Z: {point.z:N0} m",
                Image = source.Texture,
                ImageCrop = new Rect(centerX - .11f, centerY - .038f, .22f, .076f)
            };
        }

        private static PlayerUiMapCategory ToMapCategory(string category)
        {
            if (string.IsNullOrEmpty(category)) return PlayerUiMapCategory.Landmark;
            if (category.IndexOf("settlement", StringComparison.OrdinalIgnoreCase) >= 0) return PlayerUiMapCategory.Settlement;
            if (category.IndexOf("river", StringComparison.OrdinalIgnoreCase) >= 0) return PlayerUiMapCategory.Water;
            if (category.IndexOf("region", StringComparison.OrdinalIgnoreCase) >= 0) return PlayerUiMapCategory.Region;
            if (category.IndexOf("route", StringComparison.OrdinalIgnoreCase) >= 0) return PlayerUiMapCategory.Route;
            if (category.IndexOf("undiscovered", StringComparison.OrdinalIgnoreCase) >= 0) return PlayerUiMapCategory.Undiscovered;
            return PlayerUiMapCategory.Landmark;
        }

        internal static PlayerUiStat[] Comparison(IPlayerFoundation session, string id) =>
            StatRows(session.PreviewEquipment(id), session.State.Stats);

        private static PlayerUiStat[] ModifierRows(PlayerStats stats)
        {
            var rows = new List<PlayerUiStat>();
            AddModifier(rows, "Attack", stats.Attack);
            AddModifier(rows, "Defense", stats.Defense);
            AddModifier(rows, "Max HP", stats.MaxHealth);
            AddModifier(rows, "Max MP", stats.MaxMana);
            AddModifier(rows, "Move speed", stats.MoveSpeed);
            return rows.ToArray();
        }

        private static void AddModifier(List<PlayerUiStat> rows, string name, float number)
        {
            if (Mathf.Approximately(number, 0)) return;
            rows.Add(new PlayerUiStat { Name = name, Value = number.ToString("+0.##;-0.##;0") });
        }

        private static PlayerUiStat[] StatRows(PlayerStats values, PlayerStats? baseline = null) => new[]
        {
            Stat("Attack", values.Attack, baseline?.Attack),
            Stat("Defense", values.Defense, baseline?.Defense),
            Stat("Max HP", values.MaxHealth, baseline?.MaxHealth),
            Stat("Max MP", values.MaxMana, baseline?.MaxMana),
            Stat("Move speed", values.MoveSpeed, baseline?.MoveSpeed)
        };

        private static PlayerUiStat Stat(string name, float value, float? baseline)
        {
            float change = baseline.HasValue ? value - baseline.Value : 0;
            return new PlayerUiStat
            {
                Name = name,
                Value = value.ToString("0.##"),
                Delta = !baseline.HasValue || Mathf.Approximately(change, 0f) ? null : change.ToString("+0.##;-0.##;0"),
                DeltaDirection = change > 0 ? 1 : change < 0 ? -1 : 0
            };
        }
    }
}
