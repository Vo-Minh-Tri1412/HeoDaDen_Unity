using System;
using UnityEngine;
using UnityEngine.UI;

namespace MochiGrove.PlayerUI
{
    internal sealed class PlayerUiGear
    {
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
        private readonly PlayerUiGridInventory _grid;
        private readonly Text[] _stats = new Text[5];
        private readonly Text _bagSummary, _compareHeading;
        private readonly PlayerUiItemDetails _details, _compare;
        private readonly PlayerUiControl _use, _equip, _unequip;
        private PlayerUiState _state;
        private string _selectedGearSlot;
        private string _selectedInstanceId;
        private string _selectedItemId;
        private float _zoom = 1f;

        internal void ResetZoom() => _zoom = 1f;
        internal void UpdateInput() => _grid.UpdateDrag();
        internal void CancelDrag() => _grid.CancelDrag();

        internal void Unequip()
        {
            if (_unequip.gameObject.activeInHierarchy && !string.IsNullOrEmpty(_selectedGearSlot))
                _command(new PlayerUiCommand(PlayerUiCommandKind.Unequip, _selectedGearSlot));
        }

        internal void Assign(int slot)
        {
            if (_state == null || string.IsNullOrEmpty(_selectedInstanceId)) return;
            var cell = _grid.FindCellByInstance(_selectedInstanceId);
            if (cell != null && cell.Usable && cell.Item != null)
                _command(new PlayerUiCommand(PlayerUiCommandKind.AssignItem, cell.Item.Id, slot));
        }

        internal PlayerUiGear(PlayerUiLayout ui, RectTransform root, Action<PlayerUiCommand> command,
            Func<string, PlayerUiStat[]> previewStats, Action<float> rotate, Action<float> zoom, Action reset)
        {
            _ui = ui;
            _command = command;
            _previewStats = previewStats;

            // Left zone: 3D character + 7 real equipment slots + compact stats.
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
                    _selectedInstanceId = null;
                    _selectedItemId = null;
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

            // Center zone: Multi-container 2D grid inventory.
            ui.Heading(root, "I N V E N T O R Y", 552, 112, 300, 18);
            _bagSummary = ui.Label(root, "BagSummary", "", 860, 112, 326, 26, 15, TextAnchor.MiddleRight, ui.Muted);
            _grid = new PlayerUiGridInventory(ui, root, 552, 144, command, OnSelectGridCell, RefreshInspection);

            // Right zone: Item Details + Direct Equip / Unequip / Use + Live Stat Comparison.
            ui.Heading(root, "I T E M   D E T A I L S", 1202, 112, 446, 18);
            _details = new PlayerUiItemDetails(ui, root, "ItemDetails", 1202, 144, 446, 344);
            _equip = ui.Button(root, "EquipItem", "Equip", 1482, 442, 146, 34,
                () => command(new PlayerUiCommand(PlayerUiCommandKind.Equip, _selectedItemId)));
            _unequip = ui.Button(root, "UnequipItem", "Unequip", 1482, 442, 146, 34,
                () => command(new PlayerUiCommand(PlayerUiCommandKind.Unequip, _selectedGearSlot)));
            _use = ui.Button(root, "UseItem", "Use", 1482, 442, 146, 34,
                () => command(new PlayerUiCommand(PlayerUiCommandKind.UseInstance, _selectedInstanceId)));

            _compareHeading = ui.Label(root, "CompareHeading", "G E A R   C O M P A R I S O N", 1226, 502, 418, 25, 16);
            ui.Heading(root, "", 1202, 502, 24);
            _compare = new PlayerUiItemDetails(ui, root, "Comparison", 1202, 536, 446, 310);

            PlayerUiLayout.Line(root, 19, 859, 1630, ui.Edge);
            ui.Label(root, "RotateHint", "A / D · Drag   Rotate Character       Scroll   Zoom", 32, 861, 510, 59, 15);
            ui.Label(root, "ActionHint", "Drag   Move       R   Rotate       Shift+Drag   Split       Drop Outside   Ground       8   Hotbar       F   Unequip       Esc   Close",
                556, 861, 1084, 59, 14, TextAnchor.MiddleRight);
        }

        private void OnSelectGridCell(PlayerUiGridCell cell)
        {
            _selectedInstanceId = cell?.InstanceId;
            _selectedItemId = cell?.Item?.Id;
            if (cell != null) _selectedGearSlot = null;
            if (_state != null) Render(_state);
        }

        internal void Render(PlayerUiState state)
        {
            _state = state;
            RenderPreview(state.CharacterPreview);
            for (int i = 0; i < _stats.Length; i++)
                _stats[i].text = i < state.CharacterStats.Length
                    ? state.CharacterStats[i].Name + "   " + state.CharacterStats[i].Value
                    : "";

            int totalStacks = 0;
            if (state.Containers != null)
            {
                for (int i = 0; i < state.Containers.Length; i++)
                    totalStacks += state.Containers[i].Cells?.Length ?? 0;
            }
            int containerCount = state.Containers?.Length ?? 0;
            _bagSummary.text = $"{containerCount} {(containerCount == 1 ? "container" : "containers")} · {totalStacks} {(totalStacks == 1 ? "item" : "items")}";

            _grid.Render(state.Containers, _selectedInstanceId);

            var selectedCell = _grid.FindCellByInstance(_selectedInstanceId);
            if (selectedCell == null)
            {
                _selectedInstanceId = null;
                _selectedItemId = null;
            }
            else
            {
                _selectedItemId = selectedCell.Item?.Id;
            }

            // Render active equipment slots (7 real slots).
            for (int i = 0; i < ActiveSlots.Length; i++)
            {
                int srcIdx = ActiveSlots[i].index;
                var slot = srcIdx < state.Equipment.Length ? state.Equipment[srcIdx] : null;
                _visibleGear[i] = slot;
                var inspected = _grid.HoveredCell ?? selectedCell;
                bool matchFromBag = inspected?.Item != null && slot != null && inspected.Item.EquipmentSlotId == slot.Id;
                bool picked = slot != null && (slot.Id == _selectedGearSlot || matchFromBag);
                _gearSlots[i].Render(slot?.Equipped, picked, slot != null, slot?.EmptyIcon);
            }

            RefreshInspection();
        }

        private void RefreshInspection()
        {
            if (_state == null) return;
            var hoveredCell = _grid.HoveredCell;
            var selectedCell = _grid.FindCellByInstance(_selectedInstanceId);
            var inspectedCell = hoveredCell ?? selectedCell;

            PlayerUiGearSlot selectedGear = null;
            if (!string.IsNullOrEmpty(_selectedGearSlot))
            {
                for (int i = 0; i < _visibleGear.Length; i++)
                {
                    if (_visibleGear[i] != null && _visibleGear[i].Id == _selectedGearSlot)
                    {
                        selectedGear = _visibleGear[i];
                        break;
                    }
                }
            }

            if (inspectedCell?.Item != null)
            {
                var entry = inspectedCell.Item;
                _details.Render(entry, "Select an item");
                bool showActions = selectedCell != null;
                _equip.gameObject.SetActive(showActions && selectedCell.Item?.CanEquip == true);
                _use.gameObject.SetActive(showActions && selectedCell.Usable);
                _unequip.gameObject.SetActive(false);

                if (entry.CanEquip)
                {
                    _compareHeading.text = "G E A R   C O M P A R I S O N";
                    var currentInSlot = FindEquippedForSlot(_state, entry.EquipmentSlotId);
                    _compare.Render(currentInSlot?.Equipped, "Selected equipment slot is empty",
                        _previewStats(entry.Id));
                }
                else
                {
                    _compareHeading.text = "N O T E";
                    string hint = inspectedCell.Usable
                        ? "Click to select and press Use, drag to Pockets for the Tab wheel, or press 8 to assign hotbar."
                        : "Drag to rearrange (R to rotate, Shift+Drag to split) or drop outside to place on the ground.";
                    _compare.Render(null, hint);
                }
            }
            else if (selectedGear != null)
            {
                _details.Render(selectedGear.Equipped, "Empty equipment slot");
                _unequip.gameObject.SetActive(selectedGear.Equipped?.CanUnequip == true);
                _equip.gameObject.SetActive(false);
                _use.gameObject.SetActive(false);
                _compareHeading.text = "T I P";
                _compare.Render(null, "Hover or select gear in a container to compare stats and equip.");
            }
            else
            {
                _details.Render(null, "Hover or select an item");
                _equip.gameObject.SetActive(false);
                _unequip.gameObject.SetActive(false);
                _use.gameObject.SetActive(false);
                _compareHeading.text = "G E A R   C O M P A R I S O N";
                _compare.Render(null, "Drag items between grids · R to rotate · Shift+Drag to split · Drop outside to drop on ground.");
            }
        }

        private static PlayerUiGearSlot FindEquippedForSlot(PlayerUiState state, string slotId)
        {
            if (string.IsNullOrEmpty(slotId)) return null;
            foreach (var slot in state.Equipment)
                if (slot != null && slot.Id == slotId) return slot;
            return null;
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
