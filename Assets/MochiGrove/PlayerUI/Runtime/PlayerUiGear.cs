using System;
using UnityEngine;
using UnityEngine.UI;

namespace MochiGrove.PlayerUI
{
    internal sealed class PlayerUiGear
    {
        private const int Columns = 6;
        private const int Rows = 5;
        private static readonly (int index, string label, bool left, float y)[] ActiveSlots =
        {
            (0, "Head", true, 160),
            (1, "Body", true, 272),
            (2, "Hands", true, 384),
            (3, "Feet", true, 496),
            (4, "Main Hand", false, 185),
            (9, "Off Hand", false, 315),
            (6, "Accessory", false, 445)
        };

        private readonly PlayerUiLayout _ui;
        private readonly Action<PlayerUiCommand> _command;
        private readonly Func<string, PlayerUiStat[]> _previewStats;
        private readonly RawImage _preview;
        private readonly RectTransform _previewBounds;
        private readonly PlayerUiSlot[] _gearSlots = new PlayerUiSlot[ActiveSlots.Length];
        private readonly PlayerUiGearSlot[] _visibleGear = new PlayerUiGearSlot[ActiveSlots.Length];
        private readonly PlayerUiSlot[] _bagSlots = new PlayerUiSlot[Columns * Rows];
        private readonly Text[] _stats = new Text[5];
        private readonly Text _bagSummary, _pageText, _emptyBag, _compareHeading;
        private readonly PlayerUiItemDetails _details, _compare;
        private readonly PlayerUiControl _use, _equip, _unequip, _prevPage, _nextPage;
        private PlayerUiState _state;
        private string _selectedGearSlot;
        private string _selectedBagId;
        private int _page;
        private float _zoom = 1f;

        internal void ResetZoom() => _zoom = 1f;

        internal void Unequip()
        {
            if (_unequip.gameObject.activeInHierarchy && !string.IsNullOrEmpty(_selectedGearSlot))
                _command(new PlayerUiCommand(PlayerUiCommandKind.Unequip, _selectedGearSlot));
        }

        internal void Assign(int slot)
        {
            if (_state == null || string.IsNullOrEmpty(_selectedBagId)) return;
            var item = Array.Find(_state.Inventory, entry => entry != null && entry.Id == _selectedBagId);
            if (item?.CanUse == true)
                _command(new PlayerUiCommand(PlayerUiCommandKind.AssignItem, item.Id, slot));
        }

        internal PlayerUiGear(PlayerUiLayout ui, RectTransform root, Action<PlayerUiCommand> command,
            Func<string, PlayerUiStat[]> previewStats, Action<float> rotate, Action<float> zoom, Action reset)
        {
            _ui = ui;
            _command = command;
            _previewStats = previewStats;

            // Left zone: 3D character + 7 real equipment slots + compact stats (no dead buttons, no duplicate HP/MP bars).
            ui.Heading(root, "E Q U I P M E N T", 24, 112, 512, 18);
            var equipPanel = ui.Frame(root, "EquipmentZone", 24, 144, 512, 542, true).transform;
            PlayerUiGlyph.Create(equipPanel, "PreviewSideLight", 112, 30, 288, 430, PlayerUiGlyph.Shape.SoftLight,
                new Color32(135, 68, 181, 86));
            PlayerUiGlyph.Create(equipPanel, "CharacterHalo", 132, 32, 248, 412, PlayerUiGlyph.Shape.Orbit,
                PlayerUiFrame.WithAlpha(ui.Violet, .43f));
            PlayerUiGlyph.Create(equipPanel, "CharacterDais", 132, 405, 248, 56, PlayerUiGlyph.Shape.Orbit,
                PlayerUiFrame.WithAlpha(ui.Pink, .75f));

            _previewBounds = PlayerUiLayout.Rect(equipPanel, "AvatarPreview", 132, 24, 248, 444);
            _preview = PlayerUiLayout.Raw(_previewBounds, "Character", 0, 0, 248, 444);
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
                _zoom = 1f;
                reset();
            };

            for (int i = 0; i < ActiveSlots.Length; i++)
            {
                int slotIdx = i;
                var info = ActiveSlots[i];
                float x = info.left ? 16 : 410;
                float y = info.y - 144;
                _gearSlots[i] = new PlayerUiSlot(ui, equipPanel, "Gear" + info.label, x, y, 86, 98, () =>
                {
                    var clicked = _visibleGear[slotIdx];
                    if (clicked == null) return;
                    _selectedGearSlot = clicked.Id;
                    _selectedBagId = null;
                    Render(_state);
                }, description: info.label);
                PlayerUiLayout.Line(equipPanel, info.left ? x + 90 : x - 24, y + 46, 20, ui.Faint);
            }

            ui.Button(equipPanel, "ResetView", "Reset View", 190, 494, 132, 32, () =>
            {
                _zoom = 1f;
                reset();
            });

            var statsPanel = ui.Frame(root, "CharacterStats", 24, 698, 512, 148).transform;
            ui.Heading(statsPanel, "C H A R A C T E R   S T A T S", 14, 6, 480, 15);
            for (int i = 0; i < _stats.Length; i++)
            {
                float colX = i < 3 ? 16 : 264;
                float rowY = 42 + (i < 3 ? i : i - 3) * 32;
                PlayerUiLayout.Line(statsPanel, colX, rowY + 26, 224, ui.Faint);
                _stats[i] = ui.Label(statsPanel, "Stat" + i, "", colX + 4, rowY, 218, 25, 15);
            }

            // Center zone: Unified Inventory grid right next to Equipment.
            ui.Heading(root, "I N V E N T O R Y", 552, 112, 300, 18);
            _bagSummary = ui.Label(root, "BagSummary", "", 860, 112, 326, 26, 15, TextAnchor.MiddleRight, ui.Muted);
            var bag = ui.Frame(root, "InventoryGrid", 552, 144, 634, 702, true).transform;
            for (int i = 0; i < _bagSlots.Length; i++)
            {
                int slot = i;
                _bagSlots[i] = new PlayerUiSlot(ui, bag, "Item" + (i + 1), 16 + i % Columns * 101,
                    16 + i / Columns * 124, 93, 112, () => SelectBag(slot));
            }
            _emptyBag = ui.Label(bag, "EmptyInventory", "Inventory is empty", 100, 290, 434, 41, 20, TextAnchor.MiddleCenter, ui.Muted);
            _prevPage = ui.Button(bag, "PreviousPage", "‹", 244, 654, 42, 32, () => Page(-1));
            _pageText = ui.Label(bag, "Page", "", 288, 654, 60, 32, 15, TextAnchor.MiddleCenter);
            _nextPage = ui.Button(bag, "NextPage", "›", 350, 654, 42, 32, () => Page(1));

            // Right zone: Item Details + Direct Equip / Unequip / Use + Live Stat Comparison.
            ui.Heading(root, "I T E M   D E T A I L S", 1202, 112, 446, 18);
            _details = new PlayerUiItemDetails(ui, root, "ItemDetails", 1202, 144, 446, 344);
            _equip = ui.Button(root, "EquipItem", "Equip", 1482, 442, 146, 34,
                () => command(new PlayerUiCommand(PlayerUiCommandKind.Equip, _selectedBagId)));
            _unequip = ui.Button(root, "UnequipItem", "Unequip", 1482, 442, 146, 34,
                () => command(new PlayerUiCommand(PlayerUiCommandKind.Unequip, _selectedGearSlot)));
            _use = ui.Button(root, "UseItem", "Use", 1482, 442, 146, 34,
                () => command(new PlayerUiCommand(PlayerUiCommandKind.UseItem, _selectedBagId)));

            _compareHeading = ui.Label(root, "CompareHeading", "G E A R   C O M P A R I S O N", 1226, 502, 418, 25, 16);
            ui.Heading(root, "", 1202, 502, 24);
            _compare = new PlayerUiItemDetails(ui, root, "Comparison", 1202, 536, 446, 310);

            PlayerUiLayout.Line(root, 19, 859, 1630, ui.Edge);
            ui.Label(root, "RotateHint", "A / D · Drag   Rotate Character       Scroll   Zoom", 32, 861, 560, 59, 15);
            ui.Label(root, "ActionHint", "1–8   Assign Consumable       F   Unequip       Esc   Close",
                940, 861, 700, 59, 15, TextAnchor.MiddleRight);
        }

        internal void Render(PlayerUiState state)
        {
            _state = state;
            RenderPreview(state.CharacterPreview);
            for (int i = 0; i < _stats.Length; i++)
                _stats[i].text = i < state.CharacterStats.Length
                    ? state.CharacterStats[i].Name + "   " + state.CharacterStats[i].Value
                    : "";

            // Resolve inventory pagination & selection.
            int pages = Mathf.Max(1, Mathf.CeilToInt((float)state.Inventory.Length / _bagSlots.Length));
            _page = Mathf.Clamp(_page, 0, pages - 1);
            _prevPage.interactable = _page > 0;
            _nextPage.interactable = _page + 1 < pages;
            _pageText.text = $"{_page + 1} / {pages}";
            _bagSummary.text = $"{state.Inventory.Length} items";
            _emptyBag.enabled = state.Inventory.Length == 0;

            PlayerUiEntry selectedBag = null;
            if (!string.IsNullOrEmpty(_selectedBagId))
                selectedBag = Array.Find(state.Inventory, e => e != null && e.Id == _selectedBagId);
            if (selectedBag == null) _selectedBagId = null;

            for (int i = 0; i < _bagSlots.Length; i++)
            {
                var item = BagAt(i);
                bool picked = item != null && item.Id == _selectedBagId;
                _bagSlots[i].Render(item, picked, item != null);
            }

            // Render active equipment slots (7 real slots).
            PlayerUiGearSlot selectedGear = null;
            for (int i = 0; i < ActiveSlots.Length; i++)
            {
                int srcIdx = ActiveSlots[i].index;
                var slot = srcIdx < state.Equipment.Length ? state.Equipment[srcIdx] : null;
                _visibleGear[i] = slot;
                bool matchFromBag = selectedBag != null && slot != null && selectedBag.EquipmentSlotId == slot.Id;
                bool picked = slot != null && (slot.Id == _selectedGearSlot || matchFromBag);
                if (slot != null && slot.Id == _selectedGearSlot) selectedGear = slot;
                _gearSlots[i].Render(slot?.Equipped, picked, slot != null, slot?.EmptyIcon);
            }

            if (selectedBag != null)
            {
                _details.Render(selectedBag, "Select an item");
                _equip.gameObject.SetActive(selectedBag.CanEquip);
                _use.gameObject.SetActive(selectedBag.CanUse);
                _unequip.gameObject.SetActive(false);

                if (selectedBag.CanEquip)
                {
                    _compareHeading.text = "G E A R   C O M P A R I S O N";
                    var currentInSlot = FindEquippedForSlot(state, selectedBag.EquipmentSlotId);
                    _compare.Render(currentInSlot?.Equipped, "Selected equipment slot is empty",
                        _previewStats(selectedBag.Id));
                }
                else
                {
                    _compareHeading.text = "N O T E";
                    _compare.Render(null, selectedBag.CanUse ? "Press keys 1–8 to assign to the quick hotbar." : "Mission or material item.");
                }
            }
            else if (selectedGear != null)
            {
                _details.Render(selectedGear.Equipped, "Empty equipment slot");
                _unequip.gameObject.SetActive(selectedGear.Equipped?.CanUnequip == true);
                _equip.gameObject.SetActive(false);
                _use.gameObject.SetActive(false);
                _compareHeading.text = "T I P";
                _compare.Render(null, "Select gear in the Inventory panel to compare stats and equip directly.");
            }
            else
            {
                _details.Render(null, "Select an item or equipment slot");
                _equip.gameObject.SetActive(false);
                _unequip.gameObject.SetActive(false);
                _use.gameObject.SetActive(false);
                _compareHeading.text = "G E A R   C O M P A R I S O N";
                _compare.Render(null, "Select gear from your bag to preview stat changes");
            }
        }

        private static PlayerUiGearSlot FindEquippedForSlot(PlayerUiState state, string slotId)
        {
            if (string.IsNullOrEmpty(slotId)) return null;
            foreach (var slot in state.Equipment)
                if (slot != null && slot.Id == slotId) return slot;
            return null;
        }

        private void SelectBag(int slot)
        {
            var picked = BagAt(slot);
            _selectedBagId = picked?.Id;
            if (picked != null) _selectedGearSlot = null;
            Render(_state);
        }

        private PlayerUiEntry BagAt(int slot)
        {
            int index = _page * _bagSlots.Length + slot;
            return _state != null && index < _state.Inventory.Length ? _state.Inventory[index] : null;
        }

        private void Page(int delta)
        {
            _page += delta;
            _selectedBagId = null;
            Render(_state);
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
    }
}
