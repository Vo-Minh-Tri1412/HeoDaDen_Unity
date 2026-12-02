using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MochiGrove.PlayerUI
{
    internal sealed class PlayerUiStyleGuide
    {
        private readonly PlayerUiBar _health, _mana;
        private readonly PlayerUiBar[] _needs;
        private readonly PlayerUiSlot[] _inventory = new PlayerUiSlot[20];
        private readonly PlayerUiSlot[] _equipment = new PlayerUiSlot[8];
        private readonly PlayerUiSlot[] _hotbar = new PlayerUiSlot[8];
        private readonly PlayerUiControl[] _tabs = new PlayerUiControl[3];
        private readonly PlayerUiMinimap _map;
        private readonly PlayerUiItemDetails _details;
        private readonly TextMeshProUGUI[] _stats = new TextMeshProUGUI[5];
        private readonly Image _portrait;
        private PlayerUiState _state;
        private int _itemIndex;
        private int _equipmentIndex = -1;
        private int _hotbarIndex = -1;

        internal PlayerUiStyleGuide(PlayerUiLayout ui, RectTransform root)
        {
            PlayerUiLayout.Image(root, "Backplate", 0, 0, PlayerUiLayout.Width, PlayerUiLayout.Height,
                new Color32(17, 10, 23, 255)).raycastTarget = true;
            ui.Wordmark(root, 35, 7, 282);
            ui.Label(root, "Title", "|   UI DESIGN SYSTEM   |   PC RPG · FANTASY · LIGHT – MAGIC",
                354, 5, 1109, 58, 19).characterSpacing = 8;
            PlayerUiLayout.Line(root, 30, 78, 1613, ui.Edge);
            ui.Heading(root, "VITAL BARS", 36, 98, 496);
            _health = new PlayerUiBar(ui, root, "HP", "stat_hp", "♥", 29, 142, 506, 57, ui.Pink);
            _mana = new PlayerUiBar(ui, root, "MP", "stat_mp", "◆", 29, 218, 506, 57, ui.Cyan);
            ui.Heading(root, "SURVIVAL STATUS", 580, 98, 714);
            _needs = PlayerUiHud.BuildNeeds(ui, root, 581, 141, 357, 56, false);
            ui.Heading(root, "MINIMAP FRAME", 1358, 73, 290);
            _map = new PlayerUiMinimap(ui, root, 1378, 99, 247, true);

            PlayerUiLayout.Line(root, 29, 306, 1280, ui.Faint);
            ui.Heading(root, "TAB BUTTONS", 28, 319, 430);
            string[] tabs = { "Inventory", "Character", "Skills" };
            for (int i = 0; i < tabs.Length; i++)
            {
                int selected = i;
                _tabs[i] = ui.Button(root, tabs[i], tabs[i], 30 + 141 * i, 359, 147, 47, () =>
                {
                    for (int j = 0; j < _tabs.Length; j++) _tabs[j].Present(j == selected, ui.Pink, null);
                }, true, i == 0);
            }
            ui.Heading(root, "TOGGLE BUTTONS", 28, 439, 430);
            AddToggle(ui, root, 71, 128, true);
            AddToggle(ui, root, 275, 332, false);
            AddCheckbox(ui, root, 71, true);
            AddCheckbox(ui, root, 252, false);

            ui.Heading(root, "CHARACTER STATS", 30, 609, 431);
            var profile = ui.Frame(root, "CharacterStats", 35, 650, 430, 249).transform;
            _portrait = PlayerUiLayout.Image(profile, "Portrait", 10, 18, 112, 211, Color.white);
            ui.Label(profile, "Character", "Character", 149, 8, 266, 40, 22, bold: true);
            for (int i = 0; i < _stats.Length; i++)
            {
                PlayerUiLayout.Line(profile, 149, 59 + 33 * i, 264, ui.Faint);
                _stats[i] = ui.Label(profile, "Stat", "", 153, 59 + 33 * i, 254, 31, 16);
            }

            ui.Heading(root, "INVENTORY GRID ( ITEM SLOTS )", 496, 319, 408);
            var grid = ui.Frame(root, "Grid", 500, 355, 388, 326).transform;
            for (int i = 0; i < _inventory.Length; i++)
            {
                int index = i;
                _inventory[i] = new PlayerUiSlot(ui, grid, "Item" + i, 11 + i % 5 * 74, 12 + i / 5 * 77, 68, 70,
                    () => Inspect(index));
            }

            ui.Heading(root, "EQUIPMENT SLOTS", 922, 318, 318);
            var gear = ui.Frame(root, "EquipmentSlots", 922, 352, 323, 329).transform;
            PlayerUiGlyph.Create(gear, "Orbit", 71, 34, 185, 251, PlayerUiGlyph.Shape.Orbit, ui.Violet);
            for (int i = 0; i < _equipment.Length; i++)
            {
                int index = i;
                _equipment[i] = new PlayerUiSlot(ui, gear, "Gear" + i, i < 4 ? 18 : 245,
                    16 + i % 4 * 77, 65, 65, () => InspectEquipment(index));
            }

            ui.Heading(root, "ITEM TOOLTIP", 1285, 344, 364);
            _details = new PlayerUiItemDetails(ui, root, "Inspection", 1286, 378, 365, 253);
            ui.Heading(root, "SKILL HOTBAR ( KEY 1 – 8 )", 500, 723, 684);
            var tray = ui.Frame(root, "Hotbar", 504, 766, 691, 113, true).transform;
            for (int i = 0; i < _hotbar.Length; i++)
            {
                int index = i;
                _hotbar[i] = new PlayerUiSlot(ui, tray, "Hotbar" + i, 13 + i * 83.4f, 15, 76, 81, () =>
                {
                    _hotbarIndex = index;
                    _equipmentIndex = -1;
                    Render(_state);
                }, (i + 1).ToString());
            }

            ui.Heading(root, "UI COLOR PALETTE", 1227, 723, 405);
            Color[] colors = { Color.white, ui.Pink, new Color32(202, 26, 186, 255), ui.Violet, ui.Cyan, ui.Panel, ui.Cell };
            string[] swatches = { "White", "Hot Pink", "Magenta", "Purple", "Cyan", "Charcoal", "Plum" };
            for (int i = 0; i < swatches.Length; i++)
            {
                var swatch = ui.Frame(root, swatches[i], 1234 + i * 60, 778, 50, 50, false, 4);
                swatch.Style(colors[i], ui.Edge, Color.clear, 4);
                ui.Label(root, "SwatchLabel", swatches[i], 1229 + i * 60, 832, 60, 26, 12, TextAnchor.MiddleCenter);
            }
        }

        internal void Tick(float dt)
        {
            _health.Tick(dt);
            _mana.Tick(dt);
            foreach (var bar in _needs) bar.Tick(dt);
        }

        internal void Render(PlayerUiState state)
        {
            _state = state;
            PlayerUiHud.RenderVitals(_health, _mana, state);
            PlayerUiHud.RenderNeeds(_needs, state.Needs);
            _map.Render(state.Map, false);
            _portrait.sprite = state.Portrait;
            _portrait.enabled = state.Portrait != null;
            for (int i = 0; i < _stats.Length; i++)
                _stats[i].text = i < state.CharacterStats.Length ? state.CharacterStats[i].Name + "    " + state.CharacterStats[i].Value : "";
            for (int i = 0; i < _inventory.Length; i++)
                _inventory[i].Render(i < state.Inventory.Length ? state.Inventory[i] : null,
                    i == _itemIndex && _hotbarIndex < 0 && _equipmentIndex < 0, i < state.Inventory.Length);
            for (int i = 0; i < _equipment.Length; i++)
            {
                var gear = GearAt(i);
                _equipment[i].Render(gear?.Equipped, interactable: gear != null, emptyIcon: gear?.EmptyIcon);
            }
            for (int i = 0; i < _hotbar.Length; i++)
                _hotbar[i].Render(i < state.Hotbar.Length ? state.Hotbar[i] : null, _hotbarIndex == i);
            RenderInspection();
        }

        private static void AddToggle(PlayerUiLayout ui, Transform root, float captionX, float x, bool initial)
        {
            var caption = ui.Label(root, "ToggleState", "", captionX, 482, 49, 34, 16);
            var rim = PlayerUiGlyph.Create(root, "ToggleSwitch", x, 482, 76, 34,
                PlayerUiGlyph.Shape.Capsule, ui.Edge);
            rim.raycastTarget = true;
            var track = PlayerUiGlyph.Create(rim.transform, "Track", 1, 1, 74, 32,
                PlayerUiGlyph.Shape.Capsule, ui.Cell);
            var thumb = PlayerUiGlyph.Create(rim.transform, "Thumb", 5, 4, 26, 26,
                PlayerUiGlyph.Shape.Disc, ui.Muted);
            var control = rim.gameObject.AddComponent<Toggle>();
            control.targetGraphic = rim;
            control.SetIsOnWithoutNotify(initial);
            control.onValueChanged.AddListener(Paint);
            Paint(initial);

            void Paint(bool on)
            {
                caption.text = on ? "ON" : "OFF";
                rim.color = on ? Color.Lerp(ui.Pink, ui.TextColor, .41f) : ui.Edge;
                track.color = on ? new Color32(115, 28, 82, 255) : ui.Cell;
                thumb.color = on ? ui.TextColor : ui.Muted;
                PlayerUiLayout.Place(thumb.rectTransform, on ? 45 : 5, 4, 26, 26);
            }
        }

        private static void AddCheckbox(PlayerUiLayout ui, Transform root, float x, bool enabled)
        {
            var frame = ui.Frame(root, enabled ? "EnabledCheckbox" : "DisabledCheckbox", x, 539, 28, 28, enabled, 3);
            frame.raycastTarget = true;
            var check = ui.Label(frame.transform, "Checkmark", "✓", 1, -4, 28, 32, 27, TextAnchor.MiddleCenter, bold: true);
            var control = frame.gameObject.AddComponent<Toggle>();
            control.targetGraphic = frame;
            control.graphic = check;
            control.SetIsOnWithoutNotify(enabled);
            control.interactable = enabled;
            ui.Label(root, "CheckboxLabel", enabled ? "Enabled" : "Disabled", x + 50, 538, 119, 29, 17,
                tint: enabled ? ui.TextColor : ui.Muted);
        }

        private void Inspect(int index)
        {
            _itemIndex = index;
            _equipmentIndex = _hotbarIndex = -1;
            Render(_state);
        }

        private void RenderInspection()
        {
            if (_hotbarIndex >= 0 && _hotbarIndex < _state.Hotbar.Length)
                _details.Render(_state.Hotbar[_hotbarIndex], "Empty hotbar slot");
            else if (_equipmentIndex >= 0)
                _details.Render(GearAt(_equipmentIndex)?.Equipped, "Slot empty");
            else if (_itemIndex < _state.Inventory.Length)
                _details.Render(_state.Inventory[_itemIndex], "Select an item");
            else _details.Render(null, "Inventory is empty");
        }

        private PlayerUiGearSlot GearAt(int index)
        {
            int slot = index == 7 ? 9 : index;
            return slot < _state.Equipment.Length ? _state.Equipment[slot] : null;
        }

        private void InspectEquipment(int index)
        {
            _equipmentIndex = index;
            _hotbarIndex = -1;
            Render(_state);
        }
    }
}
