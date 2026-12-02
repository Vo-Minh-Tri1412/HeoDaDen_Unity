using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MochiGrove.PlayerUI
{
    /// <summary>
    /// Hold-Tab circular radial wheel in the screen centre showing the 4 body-pocket items.
    /// Hovering selects a pocket; releasing Tab quick-uses the hovered usable item.
    /// </summary>
    internal sealed class PlayerUiRadialWheel
    {
        private const int SectorCount = 4;
        private const float WheelDiameter = 436f;
        private const float HubDiameter = 196f;
        private const float SectorRadius = 152f;
        private const float CardSize = 98f;
        private const float DeadzoneRadius = 56f;

        private readonly PlayerUiLayout _ui;
        private readonly Action<PlayerUiCommand> _command;
        private readonly RectTransform _root;
        private readonly RectTransform _wheel;
        private readonly SectorView[] _sectors = new SectorView[SectorCount];
        private readonly Text _centerTitle, _centerCategory, _centerDescription, _centerAction;
        private readonly PlayerUiGridCell[] _cells = new PlayerUiGridCell[SectorCount];
        private int _hovered = -1;
        private bool _open;

        private sealed class SectorView
        {
            internal PlayerUiFrame Frame;
            internal Image Icon;
            internal Text ShortName;
            internal Text Quantity;
        }

        internal bool IsOpen => _open;

        internal PlayerUiRadialWheel(PlayerUiLayout ui, RectTransform parent, Action<PlayerUiCommand> command)
        {
            _ui = ui;
            _command = command;

            _root = PlayerUiLayout.Rect(parent, "RadialWheel", 0, 0, PlayerUiLayout.Width, PlayerUiLayout.Height);
            _root.anchorMin = Vector2.zero;
            _root.anchorMax = Vector2.one;
            _root.pivot = new Vector2(.5f, .5f);
            _root.offsetMin = _root.offsetMax = Vector2.zero;

            float wheelX = (PlayerUiLayout.Width - WheelDiameter) * .5f;
            float wheelY = (PlayerUiLayout.Height - WheelDiameter) * .5f;
            _wheel = PlayerUiLayout.Rect(_root, "Wheel", wheelX, wheelY, WheelDiameter, WheelDiameter);

            PlayerUiGlyph.Create(_wheel, "OuterFill", 0, 0, WheelDiameter, WheelDiameter,
                PlayerUiGlyph.Shape.Disc, new Color32(18, 11, 25, 224));
            PlayerUiGlyph.Create(_wheel, "OuterRing", 0, 0, WheelDiameter, WheelDiameter,
                PlayerUiGlyph.Shape.Ring, ui.Edge);

            // Four cardinal sectors: Top (0), Right (1), Bottom (2), Left (3).
            Vector2[] offsets =
            {
                new Vector2(0f, -SectorRadius),
                new Vector2(SectorRadius, 0f),
                new Vector2(0f, SectorRadius),
                new Vector2(-SectorRadius, 0f)
            };

            float half = WheelDiameter * .5f;
            for (int i = 0; i < SectorCount; i++)
            {
                float cx = half + offsets[i].x - CardSize * .5f;
                float cy = half + offsets[i].y - CardSize * .5f;
                var frame = ui.Frame(_wheel, "Sector" + i, cx, cy, CardSize, CardSize, cut: 10);
                var icon = PlayerUiLayout.Image(frame.transform, "Icon", 14, 10, CardSize - 28, CardSize - 32, Color.white);
                icon.enabled = false;
                var shortName = ui.Label(frame.transform, "Name", "", 6, 10, CardSize - 12, CardSize - 24, 13,
                    TextAnchor.MiddleCenter, ui.TextColor);
                shortName.resizeTextForBestFit = true;
                shortName.resizeTextMinSize = 10;
                shortName.resizeTextMaxSize = 13;
                var quantity = ui.Label(frame.transform, "Qty", "", 6, CardSize - 26, CardSize - 10, 22, 15,
                    TextAnchor.MiddleRight, ui.TextColor, bold: true);
                _sectors[i] = new SectorView { Frame = frame, Icon = icon, ShortName = shortName, Quantity = quantity };
            }

            float hubInset = (WheelDiameter - HubDiameter) * .5f;
            PlayerUiGlyph.Create(_wheel, "HubFill", hubInset, hubInset, HubDiameter, HubDiameter,
                PlayerUiGlyph.Shape.Disc, new Color32(25, 15, 34, 248));
            PlayerUiGlyph.Create(_wheel, "HubRing", hubInset, hubInset, HubDiameter, HubDiameter,
                PlayerUiGlyph.Shape.Ring, ui.Pink);

            float textLeft = hubInset + 18f;
            float textWidth = HubDiameter - 36f;
            _centerTitle = ui.Label(_wheel, "CenterTitle", "Pockets", textLeft, hubInset + 24f, textWidth, 30f, 17,
                TextAnchor.MiddleCenter, ui.TextColor, bold: true);
            _centerTitle.resizeTextForBestFit = true;
            _centerTitle.resizeTextMinSize = 13;
            _centerTitle.resizeTextMaxSize = 17;
            _centerCategory = ui.Label(_wheel, "CenterCategory", "", textLeft, hubInset + 54f, textWidth, 20f, 12,
                TextAnchor.MiddleCenter, ui.Muted);
            _centerDescription = ui.Label(_wheel, "CenterDesc", "", textLeft, hubInset + 76f, textWidth, 64f, 12,
                TextAnchor.MiddleCenter, ui.Muted);
            _centerAction = ui.Label(_wheel, "CenterAction", "", textLeft, hubInset + 144f, textWidth, 24f, 12,
                TextAnchor.MiddleCenter, ui.Cyan, bold: true);

            _root.gameObject.SetActive(false);
        }

        internal void Render(PlayerUiState state)
        {
            Array.Clear(_cells, 0, _cells.Length);
            if (state?.Containers != null && state.Containers.Length > 0)
            {
                PlayerUiContainer body = null;
                for (int i = 0; i < state.Containers.Length; i++)
                {
                    if (string.Equals(state.Containers[i].Kind, "body", StringComparison.Ordinal))
                    {
                        body = state.Containers[i];
                        break;
                    }
                }
                body ??= state.Containers[0];
                if (body?.Cells != null)
                {
                    for (int i = 0; i < body.Cells.Length; i++)
                    {
                        var cell = body.Cells[i];
                        int slot = PreferredSlot(cell.X, cell.Y);
                        if (_cells[slot] == null) _cells[slot] = cell;
                        else
                        {
                            for (int fallback = 0; fallback < SectorCount; fallback++)
                            {
                                if (_cells[fallback] == null)
                                {
                                    _cells[fallback] = cell;
                                    break;
                                }
                            }
                        }
                    }
                }
            }
            if (_open) Paint();
        }

        internal void Open()
        {
            if (_open) return;
            _open = true;
            _hovered = -1;
            _root.gameObject.SetActive(true);
            _root.SetAsLastSibling();
            Paint();
        }

        internal void UpdatePointer()
        {
            if (!_open) return;
            var mouse = Mouse.current;
            if (mouse == null) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_wheel, mouse.position.ReadValue(), _ui.Camera, out var local))
                return;
            Vector2 delta = local - _wheel.rect.center;
            int next = -1;
            if (delta.magnitude >= DeadzoneRadius)
            {
                float angle = Mathf.Atan2(delta.x, delta.y) * Mathf.Rad2Deg;
                if (angle < 0f) angle += 360f;
                next = angle < 45f || angle >= 315f ? 0
                    : angle < 135f ? 1
                    : angle < 225f ? 2
                    : 3;
            }
            if (next != _hovered)
            {
                _hovered = next;
                Paint();
            }
        }

        internal void ReleaseAndUse()
        {
            if (!_open) return;
            int chosen = _hovered;
            Close();
            if (chosen < 0 || chosen >= SectorCount) return;
            var cell = _cells[chosen];
            if (cell != null && cell.Usable && !string.IsNullOrEmpty(cell.InstanceId))
                _command(new PlayerUiCommand(PlayerUiCommandKind.QuickUse, cell.InstanceId));
        }

        internal void Close()
        {
            if (!_open) return;
            _open = false;
            _hovered = -1;
            _root.gameObject.SetActive(false);
        }

        private void Paint()
        {
            for (int i = 0; i < SectorCount; i++)
            {
                var view = _sectors[i];
                var cell = _cells[i];
                bool selected = i == _hovered;
                bool hasItem = cell?.Item != null;
                Color fill = selected
                    ? PlayerUiFrame.WithAlpha(hasItem && cell.Usable ? _ui.Pink * .35f : _ui.Violet * .30f, .96f)
                    : _ui.Cell;
                Color edge = selected
                    ? Color.Lerp(hasItem && cell.Usable ? _ui.Pink : _ui.Edge, Color.white, .45f)
                    : hasItem ? _ui.Edge : _ui.Faint;
                Color glow = selected ? PlayerUiFrame.WithAlpha(hasItem && cell.Usable ? _ui.Pink : _ui.Violet, .85f) : Color.clear;
                view.Frame.Style(fill, edge, glow, 10, gloss: selected ? .85f : 0f);

                if (hasItem)
                {
                    bool hasIcon = cell.Item.Icon != null;
                    view.Icon.sprite = cell.Item.Icon;
                    view.Icon.enabled = hasIcon;
                    view.ShortName.text = hasIcon ? "" : cell.Item.Name;
                    view.ShortName.color = _ui.TextColor;
                    view.Quantity.text = cell.Item.Quantity > 1 ? cell.Item.Quantity.ToString() : "";
                }
                else
                {
                    view.Icon.sprite = null;
                    view.Icon.enabled = false;
                    view.ShortName.text = "—";
                    view.ShortName.color = _ui.Muted;
                    view.Quantity.text = "";
                }
            }

            if (_hovered < 0)
            {
                _centerTitle.text = "Pockets";
                _centerCategory.text = "Quick Wheel";
                _centerDescription.text = "Hover a pocket with the mouse";
                _centerAction.text = "Release Tab to use";
                _centerAction.color = _ui.Muted;
                return;
            }

            var hovered = _cells[_hovered];
            if (hovered?.Item == null)
            {
                _centerTitle.text = "Empty Pocket";
                _centerCategory.text = "";
                _centerDescription.text = "Move items into Pockets to quick-use.";
                _centerAction.text = "";
                return;
            }

            _centerTitle.text = hovered.Item.Name;
            _centerCategory.text = hovered.Item.Category ?? "";
            _centerDescription.text = hovered.Item.Description ?? "";
            _centerAction.text = hovered.Usable ? "Release Tab to use" : "Not quick-usable";
            _centerAction.color = hovered.Usable ? _ui.Cyan : _ui.Muted;
        }

        private static int PreferredSlot(int x, int y)
        {
            if (x == 0 && y == 0) return 0; // Top
            if (x >= 1 && y == 0) return 1; // Right
            if (x >= 1 && y >= 1) return 2; // Bottom
            return 3; // Left
        }
    }
}
