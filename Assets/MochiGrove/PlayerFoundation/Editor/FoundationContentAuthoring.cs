using System;
using System.IO;
using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.PlayerFoundation.Contracts;
using MochiGrove.PlayerFoundation.Runtime;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MochiGrove.PlayerFoundation.Editor
{
    internal static class FoundationContentAuthoring
    {
        internal const string Root = "Assets/MochiGrove/PlayerFoundation";
        internal const string Content = Root + "/Authoring";
        private const string Avatar = "Assets/MochiGrove/PlayerAvatar/Authoring/";
        private const string Art = "Assets/MochiGrove/PlayerUiArt/Resources/PlayerUiArt/";

        internal static FoundationCatalog Create()
        {
            if (!AssetDatabase.IsValidFolder(Content)) AssetDatabase.CreateFolder(Root, "Authoring");
            return Asset("StarterCatalog", () =>
            {
                var food = Item("food.travel-ration", "Travel Ration", "Restores hunger when consumed in the world.", ItemKind.Food,
                    "item_food", 10, EquipmentSlot.None, null, default, 30, 0, 0, 3);
                var drink = Item("drink.water-flask", "Water Flask", "Restores thirst after drinking.", ItemKind.Drink,
                    "item_water", 10, EquipmentSlot.None, null, default, 0, 28, 0, 0);
                var coat = Item("armor.field-coat", "Field Coat", "Increases defense and cold resistance.", ItemKind.Equipment,
                    "item_armor", 1, EquipmentSlot.Body, "FieldCoat", new PlayerStats(0, 8, 15, 0, 0));
                var cap = Item("armor.wool-cap", "Wool Cap", "Keeps you warm in chilly fog.", ItemKind.Equipment,
                    "item_wool_cap", 1, EquipmentSlot.Head, "WoolCap", new PlayerStats(0, 3, 0, 5, 0));
                var blade = Item("weapon.training-blade", "Training Blade", "Increases melee attack damage.", ItemKind.Equipment,
                    "item_training_blade", 1, EquipmentSlot.MainHand, "TrainingBlade", new PlayerStats(12, 0, 0, 0, .4f));
                var insight = Item("skill.insight", "Insight Shard", "Used to unlock new spells in the spellbook.", ItemKind.Material,
                    "item_insight", 20);
                var shard = Item("material.frost-shard", "Frost Shard", "Material for inventory and crafting checks.", ItemKind.Material,
                    "item_frost_shard", 20);
                var source = Required<ProjectileAbilityDefinition>("Assets/MochiGrove/Training/Authoring/IceAbility.asset");
                var focus = Asset("FocusedAbility", () =>
                {
                    var value = UnityEngine.Object.Instantiate(source);
                    Fields(value, s =>
                    {
                        s.FindProperty("stableId").stringValue = "ice-drawn-focused-v1";
                        s.FindProperty("manaCost").floatValue = 30;
                        s.FindProperty("damage").floatValue = 40;
                        s.FindProperty("cooldownSeconds").floatValue = 2.5f;
                    });
                    return value;
                });
                var ice = Spell(source, "Ice Bolt", "Hold RMB and Q to draw a cast trajectory.", "spell_ice", 0, null);
                var focused = Spell(focus, "Focused Ice", "Costs more mana, deals heavier damage.", "spell_ice_focused", 1, ice.Id);
                var result = ScriptableObject.CreateInstance<FoundationCatalog>();
                Fields(result, s =>
                {
                    Objects(s.FindProperty("items"), new[] { food, drink, coat, cap, blade, insight, shard });
                    Objects(s.FindProperty("spells"), new[] { ice, focused });
                    var stacks = s.FindProperty("starterInventory");
                    FoundationItem[] starter = { food, drink, coat, cap, blade, insight, shard };
                    int[] amounts = { 5, 4, 1, 1, 1, 2, 7 };
                    stacks.arraySize = starter.Length;
                    for (int i = 0; i < starter.Length; i++)
                    {
                        var stack = stacks.GetArrayElementAtIndex(i);
                        stack.FindPropertyRelative("id").stringValue = starter[i].Id;
                        stack.FindPropertyRelative("quantity").intValue = amounts[i];
                    }
                    var hotbar = s.FindProperty("starterHotbar");
                    hotbar.arraySize = 8;
                    Binding(hotbar.GetArrayElementAtIndex(0), HotbarKind.Spell, ice.Id);
                    Binding(hotbar.GetArrayElementAtIndex(1), HotbarKind.Item, food.Id);
                    Binding(hotbar.GetArrayElementAtIndex(2), HotbarKind.Item, drink.Id);
                    for (int i = 3; i < 8; i++) Binding(hotbar.GetArrayElementAtIndex(i), HotbarKind.Empty, "");
                });
                return result;
            });
        }

        internal static InputActionAsset Actions()
        {
            string path = Content + "/FoundationControls.inputactions";
            if (!File.Exists(path))
            {
                var asset = ScriptableObject.CreateInstance<InputActionAsset>();
                var map = asset.AddActionMap("Foundation");
                map.AddAction("Inventory", InputActionType.Button, "<Keyboard>/i");
                map.AddAction("Equipment", InputActionType.Button, "<Keyboard>/c");
                map.AddAction("Spellbook", InputActionType.Button, "<Keyboard>/k");
                map.AddAction("WorldMap", InputActionType.Button, "<Keyboard>/m");
                map.AddAction("Rest", InputActionType.Button, "<Keyboard>/e");
                map.AddAction("Save", InputActionType.Button, "<Keyboard>/f5");
                map.AddAction("Scroll", InputActionType.PassThrough, "<Mouse>/scroll", expectedControlLayout: "Vector2");
                for (int i = 1; i <= 8; ++i)
                    map.AddAction("Slot" + i, InputActionType.Button, "<Keyboard>/" + i);
                File.WriteAllText(path, asset.ToJson());
                UnityEngine.Object.DestroyImmediate(asset);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            }
            return Required<InputActionAsset>(path);
        }

        private static FoundationItem Item(string id, string label, string text, ItemKind kind, string icon, int stack,
            EquipmentSlot slot = EquipmentSlot.None, string attachment = null, PlayerStats modifier = default,
            float hunger = 0, float thirst = 0, float warmth = 0, float health = 0)
        {
            return Asset(id, () =>
            {
                var item = ScriptableObject.CreateInstance<FoundationItem>();
                Fields(item, s =>
                {
                    s.FindProperty("id").stringValue = id;
                    s.FindProperty("displayName").stringValue = label;
                    s.FindProperty("description").stringValue = text;
                    s.FindProperty("kind").enumValueIndex = (int)kind;
                    s.FindProperty("slot").enumValueIndex = (int)slot;
                    s.FindProperty("stackLimit").intValue = stack;
                    Ref(s, "icon", Required<Sprite>(Art + icon + ".png"));
                    if (attachment != null) Ref(s, "attachment", Required<GameObject>(Avatar + attachment + ".prefab"));
                    s.FindProperty("attack").floatValue = modifier.Attack;
                    s.FindProperty("defense").floatValue = modifier.Defense;
                    s.FindProperty("maxHealth").floatValue = modifier.MaxHealth;
                    s.FindProperty("maxMana").floatValue = modifier.MaxMana;
                    s.FindProperty("moveSpeed").floatValue = modifier.MoveSpeed;
                    s.FindProperty("hunger").floatValue = hunger;
                    s.FindProperty("thirst").floatValue = thirst;
                    s.FindProperty("warmth").floatValue = warmth;
                    s.FindProperty("health").floatValue = health;
                });
                return item;
            });
        }

        private static FoundationSpell Spell(ProjectileAbilityDefinition ability, string label, string description, string icon, int cost, string prerequisite)
        {
            string id = ability.Snapshot().Id;
            return Asset(id, () =>
            {
                var spell = ScriptableObject.CreateInstance<FoundationSpell>();
                Fields(spell, s =>
                {
                    s.FindProperty("id").stringValue = id;
                    s.FindProperty("displayName").stringValue = label;
                    s.FindProperty("description").stringValue = description;
                    s.FindProperty("unlockCost").intValue = cost;
                    s.FindProperty("prerequisiteId").stringValue = prerequisite ?? "";
                    Ref(s, "icon", Required<Sprite>(Art + icon + ".png"));
                    Ref(s, "ability", ability);
                });
                return spell;
            });
        }

        private static T Asset<T>(string name, Func<T> create) where T : UnityEngine.Object
        {
            string path = Content + "/" + name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing) return existing;
            var asset = create();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static void Binding(SerializedProperty property, HotbarKind kind, string id)
        {
            property.FindPropertyRelative("kind").enumValueIndex = (int)kind;
            property.FindPropertyRelative("id").stringValue = id;
        }

        internal static void Fields(UnityEngine.Object target, Action<SerializedObject> edit)
        {
            var fields = new SerializedObject(target);
            edit(fields);
            fields.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void Objects<T>(SerializedProperty array, T[] values) where T : UnityEngine.Object
        {
            array.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        internal static void Ref(SerializedObject fields, string field, UnityEngine.Object value) =>
            fields.FindProperty(field).objectReferenceValue = value;

        internal static T Required<T>(string path) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            return asset ? asset : throw new InvalidOperationException("Required Foundation asset missing: " + path);
        }
    }
}
