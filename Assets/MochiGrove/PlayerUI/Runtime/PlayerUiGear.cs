using System;
using UnityEngine;
using UnityEngine.UI;

namespace MochiGrove.PlayerUI
{
    internal sealed class PlayerUiGear
    {
        private readonly PlayerUiLayout _ui;
        private readonly Action<PlayerUiCommand> _command;
        private readonly Func<string, PlayerUiStat[]> _previewStats;
        private readonly PlayerUiBar _health, _mana, _experience;
        private readonly Text _name, _level, _class;
        private readonly RawImage _preview, _portraitPreview;
        private readonly Image _portrait;
        private readonly RectTransform _previewBounds;
        private readonly PlayerUiSlot[] _slots = new PlayerUiSlot[10];
        private readonly PlayerUiGearSlot[] _visible = new PlayerUiGearSlot[10];
        private readonly Text[] _stats, _resistances, _bonuses;
        private readonly PlayerUiItemDetails _equipped, _compare;
        private readonly Text _compareIndex;
        private readonly PlayerUiControl _previous, _next, _equip, _unequip;
        private PlayerUiState _state;
        private string _slot;
        private string _compareId;
        private bool _overview;
        private float _zoom = 1;
        private readonly PlayerUiControl _gearTab, _overviewTab;

        internal void SetCharacter(bool overview)
        {
            _overview = overview;
            _gearTab.Present(!overview, _ui.Pink, null);
            _overviewTab.Present(overview, _ui.Pink, null);
        }

        internal void ResetZoom() => _zoom = 1;

        internal void Unequip()
        {
            if (_unequip.gameObject.activeInHierarchy)
                _command(new PlayerUiCommand(PlayerUiCommandKind.Unequip, _slot));
        }

        internal PlayerUiGear(PlayerUiLayout ui, RectTransform root, Action<PlayerUiCommand> command,
            Func<string, PlayerUiStat[]> previewStats, Action<float> rotate, Action<float> zoom, Action reset,
            Action<bool> selectOverview)
        {
            _ui = ui;
            _command = command;
            _previewStats = previewStats;
            var profile = ui.Frame(root, "Profile", 12, 125, 216, 701).transform;
            var portraitFrame = ui.Frame(profile, "PortraitFrame", 8, 13, 104, 149, true, 10);
            portraitFrame.Style(new Color32(38, 17, 42, 228), ui.Faint,
                PlayerUiFrame.WithAlpha(ui.Pink, .29f), 10);
            _portraitPreview = PlayerUiLayout.Raw(portraitFrame.transform, "AvatarBust", 2, 2, 100, 145);
            _portraitPreview.uvRect = new Rect(.325f, .58f, .35f, .34f);
            _portrait = PlayerUiLayout.Image(portraitFrame.transform, "Portrait", 2, 2, 100, 145, Color.white);
            _portrait.enabled = false;
            _name = ui.Label(profile, "Name", "", 114, 58, 94, 31, 16, TextAnchor.MiddleRight);
            _level = ui.Label(profile, "Level", "", 104, 102, 105, 25, 15, TextAnchor.MiddleRight);
            _class = ui.Label(profile, "Class", "", 19, 125, 178, 28, 15, TextAnchor.MiddleRight, ui.Muted);
            _experience = new PlayerUiBar(ui, profile, "XP", "status_unlock", "◇", 9, 143, 198, 42, ui.Pink, false);
            var gear = ui.Button(profile, "Equipment", "Equipment", 10, 193, 194, 49, () => selectOverview(false), picked: true);
            var overview = ui.Button(profile, "Overview", "Overview", 10, 249, 194, 47, () => selectOverview(true));
            var progression = ui.Button(profile, "Progression", "Progression", 10, 303, 194, 47, () => { });
            progression.interactable = false;
            var appearance = ui.Button(profile, "Appearance", "Appearance", 10, 357, 194, 47, () => { });
            appearance.interactable = false;
            _gearTab = gear;
            _overviewTab = overview;
            var gearIcon = PlayerUiLayout.Image(gear.transform, "GearGlyph", 14, 13, 24, 24, ui.TextColor);
            gearIcon.sprite = ui.Icon("slot_chest");
            gearIcon.enabled = gearIcon.sprite != null;
            ui.Label(overview.transform, "OverviewGlyph", "▥", 13, 0, 25, 47, 22, TextAnchor.MiddleCenter, ui.Muted);
            ui.Label(progression.transform, "ProgressionGlyph", "♧", 13, 0, 25, 47, 22, TextAnchor.MiddleCenter, ui.Muted);
            ui.Label(appearance.transform, "AppearanceGlyph", "♢", 13, 0, 25, 47, 22, TextAnchor.MiddleCenter, ui.Muted);


            PlayerUiGlyph.Create(root, "PreviewSideLight", 329, 133, 465, 662, PlayerUiGlyph.Shape.SoftLight,
                new Color32(135, 68, 181, 86));
            PlayerUiGlyph.Create(root, "PreviewFloorLight", 343, 725, 449, 118, PlayerUiGlyph.Shape.SoftLight,
                new Color32(224, 56, 165, 111));
            PlayerUiGlyph.Create(root, "CharacterHalo", 363, 115, 394, 700, PlayerUiGlyph.Shape.Orbit,
                PlayerUiFrame.WithAlpha(ui.Violet, .43f));
            PlayerUiGlyph.Create(root, "CharacterDais", 368, 737, 395, 91, PlayerUiGlyph.Shape.Orbit,
                PlayerUiFrame.WithAlpha(ui.Pink, .75f));
            PlayerUiGlyph.Create(root, "HaloFinial", 552, 116, 23, 27, PlayerUiGlyph.Shape.Diamond, ui.Edge);
            PlayerUiGlyph.Create(root, "DaisFinial", 550, 803, 27, 28, PlayerUiGlyph.Shape.Diamond, ui.Pink);
            _previewBounds = PlayerUiLayout.Rect(root, "AvatarPreview", 367, 125, 390, 696);
            _preview = PlayerUiLayout.Raw(_previewBounds, "Character", 0, 0, 390, 696);
            var hit = _previewBounds.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            var controls = _previewBounds.gameObject.AddComponent<PlayerUiMapInput>();
            controls.Drag = data => rotate(data.delta.x * .32f);
            controls.Scroll = data =>
            {
                _zoom = Mathf.Clamp(_zoom * Mathf.Pow(1.07f, PlayerUiLayout.ScrollSteps(data.scrollDelta.y)), .8f, 1.65f);
                zoom(_zoom);
            };
            controls.Click = data =>
            {
                if (data.button != UnityEngine.EventSystems.PointerEventData.InputButton.Middle) return;
                _zoom = 1;
                reset();
            };

            string[] slotTitles = { "Helmet", "Chest", "Gloves", "Boots", "Weapon", "Amulet", "Ring", "Cloak", "Artifact", "Off-hand" };
            for (int i = 0; i < _slots.Length; i++)
            {
                int slot = i;
                bool left = i < 5;
                float y = 150 + (left ? i : i - 5) * (left ? 128 : 112);
                if (i == 4) y += 19;
                if (i == 9) y += 15;
                float x = left ? 259 : 766;
                float width = left ? 98 : 91;
                _slots[i] = new PlayerUiSlot(ui, root, "Gear" + slotTitles[i], x, y, width, left ? 109 : 100,
                    () =>
                    {
                        if (_visible[slot] == null) return;
                        _slot = _visible[slot].Id;
                        _compareId = null;
                        Render(_state);
                    }, description: slotTitles[i]);
                PlayerUiLayout.Line(root, left ? x + width + 7 : x - 42, y + 48, 35, ui.Faint);
            }

            var stats = ui.Frame(root, "CharacterStats", 885, 120, 348, 703).transform;
            ui.Heading(stats, "C H A R A C T E R   S T A T S", 19, 5, 314);
            PlayerUiLayout.Line(stats, 16, 33, 315, ui.Faint);
            _health = new PlayerUiBar(ui, stats, "HP", "stat_hp", "♥", 14, 46, 321, 43, ui.Pink);
            _mana = new PlayerUiBar(ui, stats, "MP", "stat_mp", "◆", 14, 99, 321, 43, ui.Cyan);
            _stats = Rows(stats, 154, 5);
            ui.Heading(stats, "R E S I S T A N C E S", 19, 290, 313);
            _resistances = Rows(stats, 319, 6);
            ui.Heading(stats, "S U R V I V A L   B O N U S E S", 19, 484, 314);
            _bonuses = Rows(stats, 513, 6);

            var details = ui.Frame(root, "EquipmentDetails", 1247, 120, 413, 703).transform;
            ui.Heading(details, "E Q U I P P E D   G E A R", 16, 4, 381);
            _equipped = new PlayerUiItemDetails(ui, details, "EquippedGear", 11, 45, 391, 335);
            _unequip = ui.Button(details, "Unequip", "Unequip", 259, 337, 129, 32, () =>
                command(new PlayerUiCommand(PlayerUiCommandKind.Unequip, _slot)));
            ui.Heading(details, "C O M P A R E", 16, 401, 253);
            _previous = ui.Button(details, "PreviousCandidate", "‹", 282, 403, 30, 25, () => Cycle(-1));
            _next = ui.Button(details, "NextCandidate", "›", 362, 403, 30, 25, () => Cycle(1));
            _compareIndex = ui.Label(details, "CompareIndex", "", 311, 403, 51, 25, 14, TextAnchor.MiddleCenter);
            _compare = new PlayerUiItemDetails(ui, details, "Comparison", 11, 433, 391, 256);
            _equip = ui.Button(details, "EquipCandidate", "Equip", 259, 645, 129, 32, () =>
                command(new PlayerUiCommand(PlayerUiCommandKind.Equip, _compareId)));
            ui.Button(root, "ResetView", "Reset view", 475, 871, 116, 35, () =>
            {
                _zoom = 1;
                reset();
            });
            PlayerUiLayout.Line(root, 19, 859, 1630, ui.Edge);
            ui.Label(root, "RotateHint", "A / D   Rotate", 36, 861, 151, 59, 15);
            ui.Label(root, "DragHint", "Drag   Rotate", 190, 861, 130, 59, 15);
            ui.Label(root, "ZoomHint", "Scroll   Zoom", 331, 861, 131, 59, 15);
            ui.Label(root, "BackHint", "F   Unequip     Esc   Back", 1270, 861, 373, 59, 15, TextAnchor.MiddleRight);
        }

        internal void Render(PlayerUiState state)
        {
            _state = state;
            _name.text = state.CharacterName ?? "Character";
            _level.text = state.CharacterLevel ?? "";
            _class.text = state.CharacterClass ?? "";
            _portrait.sprite = state.Portrait;
            _portrait.enabled = _portrait.sprite != null;
            _portraitPreview.texture = state.CharacterPreview;
            _portraitPreview.enabled = !_portrait.enabled && state.CharacterPreview != null;
            _experience.SetVisible(!string.IsNullOrEmpty(state.CharacterLevel));
            _experience.Render($"{state.Experience:P0}", state.Experience);
            RenderPreview(state.CharacterPreview);
            PlayerUiHud.RenderVitals(_health, _mana, state);
            Fill(_stats, state.CharacterStats);
            Fill(_resistances, state.Resistances);
            Fill(_bonuses, state.SurvivalBonuses);

            PlayerUiGearSlot chosen = null;
            for (int i = 0; i < _slots.Length; i++)
            {
                _visible[i] = i < state.Equipment.Length ? state.Equipment[i] : null;
                var slot = _visible[i];
                if (slot != null && slot.Id == _slot) chosen = slot;
            }
            if (chosen == null)
            {
                foreach (var slot in _visible)
                    if (slot != null && (chosen == null || slot.Equipped != null)) chosen = slot;
                _slot = chosen?.Id;
            }
            for (int i = 0; i < _slots.Length; i++)
            {
                var slot = _visible[i];
                _slots[i].Render(slot?.Equipped, !_overview && slot != null && ReferenceEquals(slot, chosen),
                    !_overview && slot != null, slot?.EmptyIcon);
            }
            _equipped.Render(_overview ? null : chosen?.Equipped, _overview ? "Select Equipment to inspect a slot" : "Slot empty");
            _unequip.gameObject.SetActive(!_overview && chosen?.Equipped?.CanUnequip == true);
            var candidates = Candidates();
            int index = candidates.FindIndex(entry => entry.Id == _compareId);
            if (index < 0) index = 0;
            var candidate = !_overview && index < candidates.Count ? candidates[index] : null;
            _compareId = candidate?.Id;
            _compareIndex.text = candidate != null ? $"{index + 1}/{candidates.Count}" : "";
            _previous.interactable = _next.interactable = !_overview && candidates.Count > 1;
            _compare.Render(candidate, "No compatible gear", candidate != null ? _previewStats(candidate.Id) : null);
            _equip.gameObject.SetActive(candidate?.CanEquip == true);
        }

        private void RenderPreview(Texture texture)
        {
            _preview.texture = texture;
            _preview.enabled = texture != null;
            if (texture == null || texture.height == 0 || texture.width == 0) return;
            var bounds = _previewBounds.rect.size;
            float scale = Mathf.Min(bounds.x / texture.width, bounds.y / texture.height);
            var size = new Vector2(texture.width, texture.height) * scale;
            PlayerUiLayout.Place(_preview.rectTransform, (bounds.x - size.x) / 2, (bounds.y - size.y) / 2, size.x, size.y);
        }

        private Text[] Rows(Transform parent, int top, int count)
        {
            var rows = new Text[count];
            for (int i = 0; i < count; i++)
            {
                PlayerUiLayout.Line(parent, 19, top + i * 25, 310, _ui.Faint);
                rows[i] = _ui.Label(parent, "Stat", "", 31, top + i * 25, 290, 25, 15);
            }
            return rows;
        }

        private static void Fill(Text[] rows, PlayerUiStat[] values)
        {
            for (int i = 0; i < rows.Length; i++)
                rows[i].text = i < values.Length ? values[i].Name + "    " + values[i].Value : i == 0 && values.Length == 0 ? "—" : "";
        }

        private System.Collections.Generic.List<PlayerUiEntry> Candidates()
        {
            var candidates = new System.Collections.Generic.List<PlayerUiEntry>();
            if (string.IsNullOrEmpty(_slot)) return candidates;
            foreach (var item in _state.Inventory)
                if (item != null && item.EquipmentSlotId == _slot) candidates.Add(item);
            return candidates;
        }

        private void Cycle(int step)
        {
            var candidates = Candidates();
            if (candidates.Count == 0) return;
            int index = candidates.FindIndex(entry => entry.Id == _compareId);
            _compareId = candidates[(Mathf.Max(0, index) + step + candidates.Count) % candidates.Count].Id;
            Render(_state);
        }
    }
}
