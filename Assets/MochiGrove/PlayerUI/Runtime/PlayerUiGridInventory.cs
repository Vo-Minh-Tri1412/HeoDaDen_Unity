using TMPro;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MochiGrove.PlayerUI
{
    /// <summary>
    /// Scrollable multi-container 2D grid inventory rendered from <see cref="PlayerUiState.Containers"/>.
    /// Supports hover inspection, selection, drag & drop between cells/containers, stack merging,
    /// R to rotate while dragging, Shift+drag to split stacks in half, and dropping outside any grid to drop on ground.
    /// </summary>
    internal sealed class PlayerUiGridInventory
    {
        private const float PanelWidth = 634f;
        private const float PanelHeight = 702f;
        private const float ViewportInset = 10f;
        private const float ViewportWidth = PanelWidth - ViewportInset * 2f;
        private const float ViewportHeight = PanelHeight - ViewportInset * 2f;
        private const float SectionPaddingX = 14f;
        private const float MaxGridWidth = ViewportWidth - SectionPaddingX * 2f - 12f;
        private const float HeaderHeight = 30f;
        private const float CellGap = 4f;
        private const float SectionSpacing = 14f;

        private readonly PlayerUiLayout _ui;
        private readonly Action<PlayerUiCommand> _command;
        private readonly Action<PlayerUiGridCell> _onSelect;
        private readonly Action _onInspectionChanged;
        private readonly RectTransform _viewport;
        private readonly RectTransform _content;
        private readonly TextMeshProUGUI _emptyLabel;
        private readonly List<ContainerSection> _sections = new List<ContainerSection>();

        // Drag ghost (parented to root canvas so it renders above scroll mask)
        private readonly RectTransform _ghostRoot;
        private readonly PlayerUiFrame _ghostFrame;
        private readonly Image _ghostIcon;
        private readonly TextMeshProUGUI _ghostName;
        private readonly TextMeshProUGUI _ghostQty;
        private readonly TextMeshProUGUI _ghostHint;

        // Drop preview highlight (re-parented into hovered container grid)
        private readonly RectTransform _previewRoot;
        private readonly PlayerUiFrame _previewFrame;

        private PlayerUiContainer[] _containers = Array.Empty<PlayerUiContainer>();
        private string _lastSignature;
        private string _selectedInstanceId;
        private PlayerUiGridCell _hoveredCell;
        private bool _dragging;
        private bool _pendingRebuild;
        private PlayerUiGridCell _dragCell;
        private string _dragSourceContainerId;
        private int _dragQuantity;
        private int _dragWidth;
        private int _dragHeight;
        private bool _dragRotated;
        private float _dragCellSize = 56f;
        private Vector2 _lastPointerScreen;

        private sealed class ContainerSection
        {
            internal PlayerUiContainer Container;
            internal RectTransform Root;
            internal RectTransform GridRect;
            internal float CellSize;
            internal float GridWidth;
            internal float GridHeight;
            internal readonly List<ItemTile> Tiles = new List<ItemTile>();
        }

        private sealed class ItemTile
        {
            internal PlayerUiGridCell Cell;
            internal PlayerUiFrame Frame;
            internal CanvasGroup CanvasGroup;
        }

        internal PlayerUiGridCell HoveredCell => _hoveredCell;
        internal bool IsDragging => _dragging;

        internal PlayerUiGridInventory(PlayerUiLayout ui, RectTransform root, float x, float y,
            Action<PlayerUiCommand> command, Action<PlayerUiGridCell> onSelect, Action onInspectionChanged)
        {
            _ui = ui;
            _command = command;
            _onSelect = onSelect;
            _onInspectionChanged = onInspectionChanged;

            var panel = ui.Frame(root, "InventoryGridPanel", x, y, PanelWidth, PanelHeight, true).rectTransform;
            _viewport = PlayerUiLayout.Rect(panel, "Viewport", ViewportInset, ViewportInset, ViewportWidth, ViewportHeight);
            var viewportHit = _viewport.gameObject.AddComponent<Image>();
            viewportHit.color = Color.clear;
            viewportHit.raycastTarget = true;
            _viewport.gameObject.AddComponent<RectMask2D>();

            _content = PlayerUiLayout.Rect(_viewport, "Content", 0, 0, ViewportWidth, ViewportHeight);
            var scroll = panel.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = _viewport;
            scroll.content = _content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 38f;
            scroll.inertia = true;
            scroll.decelerationRate = 0.12f;

            _emptyLabel = ui.Label(panel, "EmptyContainers", "No containers available", 60, 310, PanelWidth - 120, 40,
                18, TextAnchor.MiddleCenter, ui.Muted);

            // Drag ghost
            _ghostRoot = PlayerUiLayout.Rect(ui.Root, "GridDragGhost", 0, 0, 64, 64);
            var ghostGroup = _ghostRoot.gameObject.AddComponent<CanvasGroup>();
            ghostGroup.blocksRaycasts = false;
            ghostGroup.interactable = false;
            ghostGroup.alpha = 0.88f;
            _ghostFrame = _ghostRoot.gameObject.AddComponent<PlayerUiFrame>();
            _ghostFrame.raycastTarget = false;
            _ghostIcon = PlayerUiLayout.Image(_ghostRoot, "Icon", 6, 6, 52, 52, Color.white);
            _ghostName = ui.Label(_ghostRoot, "Name", "", 4, 4, 56, 36, 12, TextAnchor.MiddleCenter, ui.TextColor);
            _ghostName.enableAutoSizing = true;
            _ghostName.fontSizeMin = 9;
            _ghostName.fontSizeMax = 12;
            _ghostQty = ui.Label(_ghostRoot, "Qty", "", 4, 40, 56, 20, 14, TextAnchor.MiddleRight, ui.TextColor, bold: true);
            _ghostHint = ui.Label(_ghostRoot, "Hint", "", -36, -24, 136, 20, 12, TextAnchor.MiddleCenter, ui.Cyan, bold: true);
            _ghostRoot.gameObject.SetActive(false);

            // Drop preview frame
            _previewRoot = PlayerUiLayout.Rect(_content, "GridDropPreview", 0, 0, 56, 56);
            _previewFrame = _previewRoot.gameObject.AddComponent<PlayerUiFrame>();
            _previewFrame.raycastTarget = false;
            _previewRoot.gameObject.SetActive(false);
        }

        internal void Render(PlayerUiContainer[] containers, string selectedInstanceId)
        {
            _containers = containers ?? Array.Empty<PlayerUiContainer>();
            _selectedInstanceId = selectedInstanceId;
            _emptyLabel.enabled = _containers.Length == 0;

            string signature = ComputeSignature(_containers);
            if (_dragging)
            {
                if (!string.Equals(signature, _lastSignature, StringComparison.Ordinal))
                    _pendingRebuild = true;
                return;
            }

            if (!string.Equals(signature, _lastSignature, StringComparison.Ordinal))
            {
                _lastSignature = signature;
                RebuildSections();
            }

            // Refresh hovered cell reference if it still exists
            if (_hoveredCell != null)
            {
                _hoveredCell = FindCellByInstance(_hoveredCell.InstanceId);
            }

            PaintTileStates();
        }

        internal PlayerUiGridCell FindCellByInstance(string instanceId)
        {
            if (string.IsNullOrEmpty(instanceId)) return null;
            for (int i = 0; i < _containers.Length; i++)
            {
                var cells = _containers[i].Cells;
                if (cells == null) continue;
                for (int j = 0; j < cells.Length; j++)
                    if (string.Equals(cells[j].InstanceId, instanceId, StringComparison.Ordinal))
                        return cells[j];
            }
            return null;
        }

        internal void UpdateDrag()
        {
            if (!_dragging) return;
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame ||
                mouse != null && mouse.rightButton.wasPressedThisFrame)
            {
                CancelDrag();
                return;
            }

            if (keyboard != null && keyboard.rKey.wasPressedThisFrame)
            {
                _dragRotated = !_dragRotated;
                int prevW = _dragWidth;
                _dragWidth = _dragHeight;
                _dragHeight = prevW;
                ResizeGhost();
            }

            if (mouse != null)
                _lastPointerScreen = mouse.position.ReadValue();

            UpdateGhostAndPreview(_lastPointerScreen);
        }

        internal void CancelDrag()
        {
            if (!_dragging) return;
            _dragging = false;
            _dragCell = null;
            _dragSourceContainerId = null;
            _ghostRoot.gameObject.SetActive(false);
            _previewRoot.gameObject.SetActive(false);
            if (_pendingRebuild)
            {
                _pendingRebuild = false;
                _lastSignature = ComputeSignature(_containers);
                RebuildSections();
            }
            PaintTileStates();
        }

        private void RebuildSections()
        {
            // Keep preview out of destroyed section subtrees
            _previewRoot.SetParent(_content, false);
            _previewRoot.gameObject.SetActive(false);

            for (int i = 0; i < _sections.Count; i++)
            {
                if (_sections[i].Root != null)
                    UnityEngine.Object.Destroy(_sections[i].Root.gameObject);
            }
            _sections.Clear();

            float cursorY = 8f;
            for (int i = 0; i < _containers.Length; i++)
            {
                var container = _containers[i];
                int cols = Mathf.Max(1, container.Width);
                int rows = Mathf.Max(1, container.Height);
                float cellSize = Mathf.Clamp(Mathf.Floor((MaxGridWidth - (cols - 1) * CellGap) / cols), 38f, 64f);
                float step = cellSize + CellGap;
                float gridW = cols * cellSize + (cols - 1) * CellGap;
                float gridH = rows * cellSize + (rows - 1) * CellGap;
                float sectionH = HeaderHeight + 10f + gridH + 14f;

                var sectionRoot = _ui.Frame(_content, "Container_" + container.Id, 8f, cursorY, ViewportWidth - 16f, sectionH,
                    glow: !container.Personal, cut: 10).rectTransform;

                string title = string.IsNullOrEmpty(container.Title) ? container.Kind : container.Title;
                _ui.Heading(sectionRoot, title, 8f, 5f, ViewportWidth - 160f, 15);
                string tag = container.Personal ? $"{cols}×{rows}" : $"Nearby · {cols}×{rows}";
                _ui.Label(sectionRoot, "SizeTag", tag, ViewportWidth - 196f, 5f, 166f, 25f, 13,
                    TextAnchor.MiddleRight, container.Personal ? _ui.Muted : _ui.Cyan);
                PlayerUiLayout.Line(sectionRoot, 10f, HeaderHeight + 3f, ViewportWidth - 36f, _ui.Faint);

                float gridOffsetX = Mathf.Floor((ViewportWidth - 16f - gridW) * 0.5f);
                var gridRect = PlayerUiLayout.Rect(sectionRoot, "Grid", gridOffsetX, HeaderHeight + 10f, gridW, gridH);

                // Background empty cells
                for (int cy = 0; cy < rows; cy++)
                {
                    for (int cx = 0; cx < cols; cx++)
                    {
                        var bg = _ui.Frame(gridRect, $"Cell_{cx}_{cy}", cx * step, cy * step, cellSize, cellSize, cut: 4);
                        bg.Style(new Color32(28, 18, 37, 224), _ui.Faint, Color.clear, 4);
                    }
                }

                var section = new ContainerSection
                {
                    Container = container,
                    Root = sectionRoot,
                    GridRect = gridRect,
                    CellSize = cellSize,
                    GridWidth = gridW,
                    GridHeight = gridH
                };

                // Placed item rectangles
                if (container.Cells != null)
                {
                    for (int j = 0; j < container.Cells.Length; j++)
                    {
                        var cell = container.Cells[j];
                        var tile = BuildItemTile(section, cell, step);
                        section.Tiles.Add(tile);
                    }
                }

                _sections.Add(section);
                cursorY += sectionH + SectionSpacing;
            }

            float contentHeight = Mathf.Max(ViewportHeight, cursorY + 8f);
            float prevY = _content.anchoredPosition.y;
            _content.sizeDelta = new Vector2(ViewportWidth, contentHeight);
            float maxScroll = Mathf.Max(0f, contentHeight - ViewportHeight);
            _content.anchoredPosition = new Vector2(0f, Mathf.Clamp(prevY, 0f, maxScroll));
        }

        private ItemTile BuildItemTile(ContainerSection section, PlayerUiGridCell cell, float step)
        {
            float tileX = cell.X * step;
            float tileY = cell.Y * step;
            float tileW = cell.Width * section.CellSize + (cell.Width - 1) * CellGap;
            float tileH = cell.Height * section.CellSize + (cell.Height - 1) * CellGap;

            var frame = _ui.Frame(section.GridRect, "Item_" + cell.InstanceId, tileX, tileY, tileW, tileH, cut: 6);
            frame.raycastTarget = true;
            var group = frame.gameObject.AddComponent<CanvasGroup>();

            var item = cell.Item;
            bool hasIcon = item?.Icon != null;
            float pad = 5f;
            var icon = PlayerUiLayout.Image(frame.transform, "Icon", pad, pad, tileW - pad * 2f, tileH - pad * 2f, Color.white);
            icon.sprite = item?.Icon;
            icon.enabled = hasIcon;
            if (hasIcon && cell.Rotated && cell.Width != cell.Height)
            {
                icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = icon.rectTransform.pivot = new Vector2(.5f, .5f);
                icon.rectTransform.anchoredPosition = Vector2.zero;
                icon.rectTransform.sizeDelta = new Vector2(tileH - pad * 2f, tileW - pad * 2f);
                icon.rectTransform.localEulerAngles = new Vector3(0f, 0f, -90f);
            }

            if (!hasIcon && item != null)
            {
                var label = _ui.Label(frame.transform, "ShortName", item.Name, 4f, 4f, tileW - 8f, tileH - 18f, 12,
                    TextAnchor.MiddleCenter, _ui.TextColor);
                label.enableAutoSizing = true;
                label.fontSizeMin = 9;
                label.fontSizeMax = 13;
            }

            if (item != null && item.Quantity > 1)
            {
                _ui.Label(frame.transform, "Quantity", item.Quantity.ToString(), 2f, tileH - 22f, tileW - 6f, 20f, 14,
                    TextAnchor.MiddleRight, _ui.TextColor, bold: true);
            }

            if (cell.Usable)
            {
                PlayerUiGlyph.Create(frame.transform, "UsableDot", 5f, 5f, 8f, 8f, PlayerUiGlyph.Shape.Diamond, _ui.Cyan);
            }

            var input = frame.gameObject.AddComponent<PlayerUiGridItemInput>();
            var capturedCell = cell;
            var capturedSection = section;
            input.PointerEnter = () =>
            {
                if (_dragging) return;
                _ui.HoverCue();
                _hoveredCell = capturedCell;
                PaintTileStates();
                _onInspectionChanged?.Invoke();
            };
            input.PointerExit = () =>
            {
                if (_hoveredCell == capturedCell)
                {
                    _hoveredCell = null;
                    PaintTileStates();
                    _onInspectionChanged?.Invoke();
                }
            };
            input.Click = data =>
            {
                if (data.button != PointerEventData.InputButton.Left || _dragging) return;
                _ui.PlayCue?.Invoke("ui.click");
                _selectedInstanceId = capturedCell.InstanceId;
                PaintTileStates();
                _onSelect?.Invoke(capturedCell);
            };
            input.BeginDrag = data => StartDrag(capturedSection, capturedCell, data);
            input.Drag = data =>
            {
                if (!_dragging) return;
                _lastPointerScreen = data.position;
                UpdateGhostAndPreview(data.position);
            };
            input.EndDrag = data => FinishDrag(data.position);

            return new ItemTile { Cell = cell, Frame = frame, CanvasGroup = group };
        }

        private void StartDrag(ContainerSection section, PlayerUiGridCell cell, PointerEventData data)
        {
            if (data.button != PointerEventData.InputButton.Left || cell?.Item == null) return;
            bool shift = Keyboard.current != null && Keyboard.current.shiftKey.isPressed;
            _ui.PlayCue?.Invoke("ui.item_lift");
            _dragging = true;
            _pendingRebuild = false;
            _dragCell = cell;
            _dragSourceContainerId = section.Container.Id;
            _dragQuantity = shift && cell.Item.Quantity > 1 ? Mathf.Max(1, cell.Item.Quantity / 2) : cell.Item.Quantity;
            _dragWidth = cell.Width;
            _dragHeight = cell.Height;
            _dragRotated = cell.Rotated;
            _dragCellSize = section.CellSize;
            _lastPointerScreen = data.position;

            _selectedInstanceId = cell.InstanceId;
            _onSelect?.Invoke(cell);

            ResizeGhost();
            _ghostRoot.gameObject.SetActive(true);
            _ghostRoot.SetAsLastSibling();
            PaintTileStates();
            UpdateGhostAndPreview(data.position);
        }

        private void ResizeGhost()
        {
            if (_dragCell?.Item == null) return;
            float w = _dragWidth * _dragCellSize + (_dragWidth - 1) * CellGap;
            float h = _dragHeight * _dragCellSize + (_dragHeight - 1) * CellGap;
            _ghostRoot.sizeDelta = new Vector2(w, h);

            bool hasIcon = _dragCell.Item.Icon != null;
            _ghostIcon.sprite = _dragCell.Item.Icon;
            _ghostIcon.enabled = hasIcon;
            if (hasIcon)
            {
                _ghostIcon.rectTransform.anchorMin = _ghostIcon.rectTransform.anchorMax = _ghostIcon.rectTransform.pivot = new Vector2(.5f, .5f);
                _ghostIcon.rectTransform.anchoredPosition = Vector2.zero;
                bool rotatedAspect = _dragRotated && _dragWidth != _dragHeight;
                _ghostIcon.rectTransform.sizeDelta = rotatedAspect ? new Vector2(h - 10f, w - 10f) : new Vector2(w - 10f, h - 10f);
                _ghostIcon.rectTransform.localEulerAngles = rotatedAspect ? new Vector3(0f, 0f, -90f) : Vector3.zero;
            }

            _ghostName.text = hasIcon ? "" : _dragCell.Item.Name;
            PlayerUiLayout.Place(_ghostName.rectTransform, 4f, 4f, w - 8f, h - 16f);
            _ghostQty.text = _dragQuantity > 1 ? _dragQuantity.ToString() : "";
            PlayerUiLayout.Place(_ghostQty.rectTransform, 2f, h - 22f, w - 6f, 20f);
            PlayerUiLayout.Place(_ghostHint.rectTransform, (w - 136f) * 0.5f, -22f, 136f, 20f);
        }

        private void UpdateGhostAndPreview(Vector2 screenPos)
        {
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_ui.Root, screenPos, _ui.Camera, out var local))
            {
                float x = local.x - _ui.Root.rect.xMin - _ghostRoot.sizeDelta.x * 0.5f;
                float y = _ui.Root.rect.yMax - local.y - _ghostRoot.sizeDelta.y * 0.5f;
                PlayerUiLayout.Place(_ghostRoot, x, y, _ghostRoot.sizeDelta.x, _ghostRoot.sizeDelta.y);
            }

            if (TryResolveDrop(screenPos, out var section, out int gx, out int gy, out bool valid, out bool isMerge, out PlayerUiGridCell mergeTarget))
            {
                float step = section.CellSize + CellGap;
                int pw = isMerge && mergeTarget != null ? mergeTarget.Width : _dragWidth;
                int ph = isMerge && mergeTarget != null ? mergeTarget.Height : _dragHeight;
                int px = isMerge && mergeTarget != null ? mergeTarget.X : gx;
                int py = isMerge && mergeTarget != null ? mergeTarget.Y : gy;
                float w = pw * section.CellSize + (pw - 1) * CellGap;
                float h = ph * section.CellSize + (ph - 1) * CellGap;

                _previewRoot.SetParent(section.GridRect, false);
                PlayerUiLayout.Place(_previewRoot, px * step, py * step, w, h);
                Color accent = isMerge ? _ui.Cyan : valid ? new Color32(108, 238, 168, 255) : new Color32(255, 88, 118, 255);
                _previewFrame.Style(PlayerUiFrame.WithAlpha(accent, .24f), accent, PlayerUiFrame.WithAlpha(accent, .55f), 6);
                _previewRoot.gameObject.SetActive(true);
                _previewRoot.SetAsLastSibling();

                _ghostFrame.Style(PlayerUiFrame.WithAlpha(_ui.Cell, .95f), valid ? _ui.Pink : new Color32(255, 88, 118, 255),
                    PlayerUiFrame.WithAlpha(_ui.Pink, .45f), 6);
                _ghostHint.text = isMerge ? "Merge" : _dragWidth != _dragHeight ? "R Rotate" : "";
                _ghostHint.color = _ui.Cyan;
            }
            else
            {
                _previewRoot.gameObject.SetActive(false);
                Color dropTint = new Color32(255, 166, 92, 255);
                _ghostFrame.Style(new Color32(58, 24, 34, 240), dropTint, PlayerUiFrame.WithAlpha(dropTint, .65f), 6);
                _ghostHint.text = "Drop on ground";
                _ghostHint.color = dropTint;
            }
        }

        private void FinishDrag(Vector2 screenPos)
        {
            if (!_dragging) return;
            var cell = _dragCell;
            string sourceContainerId = _dragSourceContainerId;
            int quantity = _dragQuantity;
            bool rotated = _dragRotated;

            bool insideGrid = TryResolveDrop(screenPos, out var section, out int gx, out int gy, out bool valid, out bool isMerge, out _);

            _dragging = false;
            _dragCell = null;
            _dragSourceContainerId = null;
            _ghostRoot.gameObject.SetActive(false);
            _previewRoot.gameObject.SetActive(false);

            if (insideGrid && section != null)
            {
                bool sameSpot = !isMerge && quantity == cell.Item.Quantity &&
                    string.Equals(section.Container.Id, sourceContainerId, StringComparison.Ordinal) &&
                    gx == cell.X && gy == cell.Y && rotated == cell.Rotated;
                if (!sameSpot && valid)
                {
                    _command(new PlayerUiCommand(PlayerUiCommandKind.MoveItem, id: cell.InstanceId,
                        quantity: quantity, containerId: section.Container.Id, gridX: gx, gridY: gy, rotated: rotated));
                }
            }
            else if (cell != null)
            {
                _command(new PlayerUiCommand(PlayerUiCommandKind.DropItem, id: cell.InstanceId, quantity: quantity));
            }

            if (_pendingRebuild)
            {
                _pendingRebuild = false;
                _lastSignature = ComputeSignature(_containers);
                RebuildSections();
            }
            PaintTileStates();
        }

        private bool TryResolveDrop(Vector2 screenPos, out ContainerSection hitSection, out int gx, out int gy,
            out bool valid, out bool isMerge, out PlayerUiGridCell mergeTarget)
        {
            hitSection = null;
            gx = gy = 0;
            valid = false;
            isMerge = false;
            mergeTarget = null;

            if (!RectTransformUtility.RectangleContainsScreenPoint(_viewport, screenPos, _ui.Camera))
                return false;

            for (int i = 0; i < _sections.Count; i++)
            {
                var section = _sections[i];
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(section.GridRect, screenPos, _ui.Camera, out var local))
                    continue;
                float localX = local.x - section.GridRect.rect.xMin;
                float localY = section.GridRect.rect.yMax - local.y;
                if (localX < 0f || localX > section.GridWidth || localY < 0f || localY > section.GridHeight)
                    continue;

                hitSection = section;
                var container = section.Container;
                float step = section.CellSize + CellGap;
                int hoverX = Mathf.Clamp(Mathf.FloorToInt(localX / step), 0, container.Width - 1);
                int hoverY = Mathf.Clamp(Mathf.FloorToInt(localY / step), 0, container.Height - 1);

                var occupant = FindCellAt(container, hoverX, hoverY);
                if (occupant != null && !string.Equals(occupant.InstanceId, _dragCell.InstanceId, StringComparison.Ordinal) &&
                    occupant.Item != null && _dragCell.Item != null &&
                    string.Equals(occupant.Item.Id, _dragCell.Item.Id, StringComparison.Ordinal))
                {
                    gx = hoverX;
                    gy = hoverY;
                    isMerge = true;
                    mergeTarget = occupant;
                    valid = true;
                    return true;
                }

                int maxX = Mathf.Max(0, container.Width - _dragWidth);
                int maxY = Mathf.Max(0, container.Height - _dragHeight);
                gx = Mathf.Clamp(Mathf.RoundToInt(localX / step - _dragWidth * 0.5f), 0, maxX);
                gy = Mathf.Clamp(Mathf.RoundToInt(localY / step - _dragHeight * 0.5f), 0, maxY);
                string ignoreId = _dragQuantity == _dragCell.Item.Quantity ? _dragCell.InstanceId : null;
                valid = CanPlaceLocally(container, gx, gy, _dragWidth, _dragHeight, ignoreId);
                return true;
            }
            return false;
        }

        private static PlayerUiGridCell FindCellAt(PlayerUiContainer container, int x, int y)
        {
            if (container?.Cells == null) return null;
            for (int i = 0; i < container.Cells.Length; i++)
            {
                var c = container.Cells[i];
                if (x >= c.X && x < c.X + c.Width && y >= c.Y && y < c.Y + c.Height)
                    return c;
            }
            return null;
        }

        private static bool CanPlaceLocally(PlayerUiContainer container, int x, int y, int width, int height, string ignoreInstanceId)
        {
            if (x < 0 || y < 0 || x + width > container.Width || y + height > container.Height) return false;
            if (container.Cells == null) return true;
            for (int i = 0; i < container.Cells.Length; i++)
            {
                var other = container.Cells[i];
                if (!string.IsNullOrEmpty(ignoreInstanceId) && string.Equals(other.InstanceId, ignoreInstanceId, StringComparison.Ordinal))
                    continue;
                bool overlaps = x < other.X + other.Width && x + width > other.X &&
                                y < other.Y + other.Height && y + height > other.Y;
                if (overlaps) return false;
            }
            return true;
        }

        private void PaintTileStates()
        {
            for (int i = 0; i < _sections.Count; i++)
            {
                var tiles = _sections[i].Tiles;
                for (int j = 0; j < tiles.Count; j++)
                {
                    var tile = tiles[j];
                    bool selected = string.Equals(tile.Cell.InstanceId, _selectedInstanceId, StringComparison.Ordinal);
                    bool hovered = _hoveredCell != null && string.Equals(tile.Cell.InstanceId, _hoveredCell.InstanceId, StringComparison.Ordinal);
                    bool isDraggedSource = _dragging && _dragCell != null &&
                        string.Equals(tile.Cell.InstanceId, _dragCell.InstanceId, StringComparison.Ordinal);

                    Color accent = tile.Cell.Usable ? _ui.Cyan : _ui.Pink;
                    Color fill = selected
                        ? PlayerUiFrame.WithAlpha(accent * .34f, .96f)
                        : hovered ? new Color32(66, 40, 86, 246) : _ui.Cell;
                    Color edge = selected
                        ? Color.Lerp(accent, Color.white, .5f)
                        : hovered ? new Color32(223, 185, 245, 255) : _ui.Edge;
                    Color glow = selected
                        ? PlayerUiFrame.WithAlpha(accent, .85f)
                        : hovered ? PlayerUiFrame.WithAlpha(_ui.Violet, .55f) : Color.clear;

                    tile.Frame.Style(fill, edge, glow, 6, gloss: selected ? .85f : hovered ? .55f : 0f);
                    tile.CanvasGroup.alpha = isDraggedSource ? 0.35f : 1f;
                }
            }
        }

        private static string ComputeSignature(PlayerUiContainer[] containers)
        {
            if (containers == null || containers.Length == 0) return "";
            var sb = new System.Text.StringBuilder(256);
            for (int i = 0; i < containers.Length; i++)
            {
                var c = containers[i];
                sb.Append(c.Id).Append('|').Append(c.Title).Append('|').Append(c.Width).Append('x').Append(c.Height)
                  .Append('|').Append(c.Personal ? '1' : '0').Append(':');
                if (c.Cells != null)
                {
                    for (int j = 0; j < c.Cells.Length; j++)
                    {
                        var cell = c.Cells[j];
                        sb.Append(cell.InstanceId).Append('@').Append(cell.X).Append(',').Append(cell.Y)
                          .Append('#').Append(cell.Width).Append('x').Append(cell.Height)
                          .Append(cell.Rotated ? 'R' : 'N').Append(cell.Usable ? 'U' : 'X')
                          .Append('*').Append(cell.Item?.Quantity ?? 0).Append(';');
                    }
                }
                sb.Append('\n');
            }
            return sb.ToString();
        }
    }
}
