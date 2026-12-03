using System;
using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Localization;
using MochiGrove.PlayerFoundation.Contracts;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MochiGrove.PlayerUI
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster))]
    public sealed partial class PlayerUiView : MonoBehaviour, IPlayerFoundationView
    {
        [SerializeField] private Font textFont;
        [SerializeField] private Texture wordmark;
        [SerializeField] private Texture riverOverlay;
        [SerializeField] private Texture2D[] approvedIcons;
        [SerializeField] private InputActionReference quickWheelAction;
        [SerializeField, Min(.01f)] private float transitionSeconds = .18f;
        private readonly Dictionary<PlayerUiScreen, ScreenView> _screens = new Dictionary<PlayerUiScreen, ScreenView>();
        private readonly List<Selectable> _focus = new List<Selectable>();
        private readonly Dictionary<PlayerUiScreen, PlayerUiControl> _navTabs = new Dictionary<PlayerUiScreen, PlayerUiControl>();
        private IPlayerFoundation _session;
        private PlayerUiLayout _layout;
        private PlayerUiProjection _projection;
        private PlayerUiHud _hud;
        private PlayerUiGear _gear;
        private PlayerUiSpellbook _spellbook;
        private PlayerUiWorldMap _map;
        private PlayerUiRadialWheel _radialWheel;
        private PlayerUiRecoveryOverlay _recoveryOverlay;
        private PlayerUiStyleGuide _styleGuide;
        private bool _showStyleGuide;
        private int _inventoryCancelFrame = -1;

        public void ToggleStyleGuide()
        {
            if (_session == null) return;
            _showStyleGuide = !_showStyleGuide;
            if (_showStyleGuide && _styleGuide == null)
                _styleGuide = new PlayerUiStyleGuide(_layout, AddScreen(PlayerUiScreen.StyleGuide));
            Refresh();
        }

        private PlayerUiScreen _active = PlayerUiScreen.Hud;
        private CanvasGroup _menuBackdrop, _menuChrome;
        private float _modalProgress, _chromeProgress;
        private PlayerUiToasts _toasts;
        private CanvasGroup _loadingGroup;
        private TextMeshProUGUI _loadingMessage;
        private TextMeshProUGUI _menuNotice;
        private IPlayerUiFeedback _feedback;
        private string _fallbackNotice;

        private sealed class ScreenView
        {
            internal RectTransform Root;
            internal RectTransform Body;
            internal CanvasGroup Canvas;
            internal float Progress;
        }

        private void Awake() => Build();
        private void OnEnable()
        {
            _layout?.Input?.Map.Enable();
            if (quickWheelAction != null && quickWheelAction.action != null)
                quickWheelAction.action.Enable();
        }
        private void OnDisable()
        {
            _radialWheel?.Hide();
            _gear?.CancelDrag();
            _layout?.Input?.Map.Disable();
            if (quickWheelAction != null && quickWheelAction.action != null)
                quickWheelAction.action.Disable();
        }
        private void OnDestroy()
        {
            Unbind();
            _layout?.Dispose();
        }

        public void BindActionMaps(InputActionAsset training, InputActionAsset mission)
        {
            Build();
            _layout.Input?.Map.Disable();
            _layout.Input = new PlayerUiActionBindings(training, mission);
            if (isActiveAndEnabled) _layout.Input.Map.Enable();
        }

        public bool ConsumeInventoryCancel()
        {
            if (_inventoryCancelFrame == Time.frameCount) return true;
            if (_active != PlayerUiScreen.Equipment || !_gear.IsDragging || _layout.Input == null ||
                !_layout.Input.CancelDrag.WasPressedThisFrame() && !_layout.Input.Secondary.WasPressedThisFrame())
                return false;
            _gear.CancelDrag();
            _inventoryCancelFrame = Time.frameCount;
            return true;
        }

        public void Bind(IPlayerFoundation session)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));
            if (ReferenceEquals(session, _session)) return;
            Build();
            Unbind();
            _session = session;
            _session.Changed += Refresh;
            if (session is IPlayerUiFeedback feedback)
            {
                _feedback = feedback;
                _layout.PlayCue = feedback.PlayUiCue;
                feedback.CastRejected += _hud.RejectCast;
            }
            Refresh();
        }

        public void Unbind()
        {
            if (_session == null) return;
            UnbindKnowledge();
            _session.Changed -= Refresh;
            _session = null;
            _projection.Reset();
            if (_feedback != null) _feedback.CastRejected -= _hud.RejectCast;
            _feedback = null;
            _layout.PlayCue = null;
            _fallbackNotice = null;
            _toasts.Reset();
            _menuNotice.text = "";
            _hud.Reset();
            _loadingGroup.alpha = 0;
            _loadingGroup.gameObject.SetActive(false);
            _modalProgress = _chromeProgress = 0;
            _menuBackdrop.alpha = _menuChrome.alpha = 0;
            _menuBackdrop.blocksRaycasts = false;
            _menuChrome.interactable = _menuChrome.blocksRaycasts = false;
            ClearFocus(_menuChrome.transform);
            _layout.HideTooltip();
            _spellbook.CancelDrag();
            _gear.CancelDrag();
            _radialWheel.Hide();
            _recoveryOverlay.Hide();
            ClearFocus(_screens[_active].Root);
            foreach (var screen in _screens.Values) SetVisibility(screen, false);
            _active = PlayerUiScreen.Hud;
            _showStyleGuide = false;
        }

        private void Build()
        {
            if (_layout != null) return;
            var canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            var scaler = GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(PlayerUiLayout.Width, PlayerUiLayout.Height);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var root = PlayerUiLayout.Rect(transform, "PlayerUiLayout", 0, 0, PlayerUiLayout.Width, PlayerUiLayout.Height);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(.5f, .5f);
            root.anchoredPosition = Vector2.zero;
            _layout = new PlayerUiLayout(root, null, textFont, wordmark, approvedIcons);
            _projection = new PlayerUiProjection(_layout, riverOverlay);
            var backdrop = PlayerUiLayout.Rect(root, "MenuBackdrop", 0, 0, PlayerUiLayout.Width, PlayerUiLayout.Height);
            backdrop.anchorMin = Vector2.zero;
            backdrop.anchorMax = Vector2.one;
            backdrop.pivot = new Vector2(.5f, .5f);
            backdrop.offsetMin = backdrop.offsetMax = Vector2.zero;
            backdrop.SetAsFirstSibling();
            backdrop.gameObject.AddComponent<PlayerUiMenuBackdrop>();
            _menuBackdrop = backdrop.gameObject.AddComponent<CanvasGroup>();
            _menuBackdrop.alpha = 0;
            _menuBackdrop.blocksRaycasts = false;
            _menuChrome = BuildMenuChrome(root);

            var overlay = PlayerUiLayout.Rect(transform, "PlayerOverlays", 0, 0, 0, 0);
            PlayerUiLayout.Stretch(overlay);
            _toasts = new PlayerUiToasts(_layout, overlay);
            _knowledgeOverlay = root;
            _cornerNotices = new PlayerUiCornerNotices(_layout, overlay);
            _hud = new PlayerUiHud(_layout, AddScreen(PlayerUiScreen.Hud), Command, () => Open(PlayerUiScreen.WorldMap), _toasts);
            _gear = new PlayerUiGear(_layout, AddScreen(PlayerUiScreen.Equipment), Command,
                id => PlayerUiProjection.Comparison(_session, id), value => _session?.RotateEquipmentPreview(value),
                value => _session?.SetEquipmentPreviewZoom(value), () => _session?.ResetEquipmentPreview());
            _spellbook = new PlayerUiSpellbook(_layout, AddScreen(PlayerUiScreen.Spellbook), Command);
            _map = new PlayerUiWorldMap(_layout, AddScreen(PlayerUiScreen.WorldMap), Command);
            _radialWheel = new PlayerUiRadialWheel(_layout, root, Command);
            _recoveryOverlay = new PlayerUiRecoveryOverlay(_layout, overlay);
            var loading = PlayerUiLayout.Dock(overlay, "StandaloneLoading", Vector2.up, new Vector2(36, -32), 590, 60);
            _loadingGroup = loading.gameObject.AddComponent<CanvasGroup>();
            _loadingGroup.alpha = 0;
            _loadingGroup.blocksRaycasts = false;
            var card = _layout.Frame(loading, "LoadingCard", 0, 0, 590, 60, true);
            _loadingMessage = _layout.Label(card.transform, "Status", "", 18, 2, 554, 56, 20);
            loading.gameObject.SetActive(false);
        }

        private RectTransform AddScreen(PlayerUiScreen screen)
        {
            var rect = PlayerUiLayout.Rect(_layout.Root, screen.ToString(), 0, 0, PlayerUiLayout.Width, PlayerUiLayout.Height);
            var body = PlayerUiLayout.Rect(rect, "Content", 0, 0, PlayerUiLayout.Width, PlayerUiLayout.Height);
            if (screen == PlayerUiScreen.Hud)
            {
                rect.SetParent(transform, false);
                rect.SetAsFirstSibling();
                PlayerUiLayout.Stretch(rect);
                PlayerUiLayout.Stretch(body);
            }
            var view = new ScreenView { Root = rect, Body = body, Canvas = rect.gameObject.AddComponent<CanvasGroup>() };
            _screens.Add(screen, view);
            SetVisibility(view, false);
            if (screen != PlayerUiScreen.WorldMap) return body;
            const float mapStart = 53;
            const float contentStart = 102;
            float scaleY = (PlayerUiLayout.Height - contentStart) / (PlayerUiLayout.Height - mapStart);
            var mapContent = PlayerUiLayout.Rect(body, "MapContentLayout", 0, contentStart - mapStart * scaleY,
                PlayerUiLayout.Width, PlayerUiLayout.Height);
            mapContent.localScale = new Vector3(1, scaleY, 1);
            return mapContent;
        }

        private CanvasGroup BuildMenuChrome(RectTransform root)
        {
            var chrome = PlayerUiLayout.Rect(root, "MenuChrome", 0, 0, PlayerUiLayout.Width, 102);
            var group = chrome.gameObject.AddComponent<CanvasGroup>();
            var header = _layout.Frame(chrome, "BrandHeader", 0, 0, 1672, 52, false, 0);
            header.Style(new Color32(23, 13, 28, 247), _layout.Edge, Color.clear, 0);
            header.raycastTarget = true;
            _layout.Wordmark(header.transform, 25, 3, 213);
            _layout.Label(header.transform, "DesignTitle",
                "|  HEO DA DEN  |  THE BLUE · SYSTEMIC WORLD",
                263, 0, 940, 50, 15).characterSpacing = 12;
            PlayerUiLayout.Line(header.transform, 7, 51, 1630, PlayerUiFrame.WithAlpha(_layout.Pink, .63f));
            var flourish = PlayerUiLayout.Image(header.transform, "HeaderFlourish", 1634, 47, 59, 2, _layout.Pink);
            flourish.rectTransform.pivot = new Vector2(0, .5f);
            flourish.rectTransform.localEulerAngles = new Vector3(0, 0, 43);
            PlayerUiGlyph.Create(header.transform, "HeaderFinial", 1516, 37, 15, 15, PlayerUiGlyph.Shape.Diamond, _layout.Pink);

            var bar = _layout.Frame(chrome, "Navigation", 0, 53, 1672, 49, false, 0);
            bar.Style(new Color32(25, 14, 31, 235), _layout.Faint, Color.clear, 0);
            bar.raycastTarget = true;
            AddTab(bar.transform, "Equipment & Bag", PlayerUiScreen.Equipment, 58, 220);
            AddTab(bar.transform, "Spellbook", PlayerUiScreen.Spellbook, 288, 170);
            AddTab(bar.transform, "World Map", PlayerUiScreen.WorldMap, 468, 170);
            _menuNotice = _layout.Label(bar.transform, "MenuNotice", "", 656, 2, 855, 45, 16,
                TextAnchor.MiddleCenter, _layout.Muted);
            _layout.Button(bar.transform, "Back", "Esc   Close", 1527, 6, 123, 40,
                () => Open(PlayerUiScreen.Hud), true);
            group.alpha = 0;
            group.interactable = group.blocksRaycasts = false;
            return group;
        }

        private void AddTab(Transform parent, string title, PlayerUiScreen screen, float x, float width)
        {
            var tab = _layout.Button(parent, title, title, x, 6, width, 40, () => Open(screen), true);
            _navTabs.Add(screen, tab);
        }

        private static bool IsMainMenu(PlayerUiScreen screen) =>
            screen != PlayerUiScreen.Hud && screen != PlayerUiScreen.StyleGuide;

        private void Open(PlayerUiScreen screen)
        {
            if (_session == null) return;
            PlayerPanel panel = screen switch
            {
                PlayerUiScreen.Equipment or PlayerUiScreen.Inventory or PlayerUiScreen.Character => PlayerPanel.Inventory,
                PlayerUiScreen.Spellbook => PlayerPanel.Spellbook,
                PlayerUiScreen.WorldMap => PlayerPanel.WorldMap,
                _ => PlayerPanel.None
            };
            var result = _session.SetPanel(panel);
            if (panel == PlayerPanel.Inventory && result != PlayerCommandResult.Ok)
                result = _session.SetPanel(PlayerPanel.Equipment);
            Result(result);
        }

        private void Refresh()
        {
            var state = _session?.State;
            if (state == null) return;
            var next = _showStyleGuide ? PlayerUiScreen.StyleGuide : state.Panel switch
            {
                PlayerPanel.Inventory or PlayerPanel.Equipment => PlayerUiScreen.Equipment,
                PlayerPanel.Spellbook => PlayerUiScreen.Spellbook,
                PlayerPanel.WorldMap => PlayerUiScreen.WorldMap,
                _ => PlayerUiScreen.Hud
            };
            bool changed = next != _active || !_screens[next].Root.gameObject.activeSelf;
            bool preserveNavFocus = IsMainMenu(_active) && IsMainMenu(next) && CurrentFocusIsInChrome();
            if (changed)
            {
                bool wasMenu = IsMainMenu(_active);
                bool nextMenu = IsMainMenu(next);
                if (wasMenu || nextMenu)
                    _layout.PlayCue?.Invoke(wasMenu && nextMenu ? "ui.tab_switch" : nextMenu ? "ui.panel_open" : "ui.panel_close");
                ClearFocus(_screens[_active].Root);
                if (!IsMainMenu(next)) ClearFocus(_menuChrome.transform);
                _spellbook.CancelDrag();
                _gear.CancelDrag();
                if (next != PlayerUiScreen.Hud) _radialWheel.Close();
                _layout.HideTooltip();
                _active = next;
                _toasts.SetVisible(!nextMenu);
                _menuBackdrop.blocksRaycasts = next != PlayerUiScreen.Hud;
                if (next == PlayerUiScreen.Equipment) _gear.ResetZoom();
                var active = _screens[next];
                active.Root.gameObject.SetActive(true);
                if (next != PlayerUiScreen.Hud) active.Root.SetAsLastSibling();
                _menuChrome.transform.SetAsLastSibling();
                _menuChrome.blocksRaycasts = _menuChrome.interactable = IsMainMenu(next);
                foreach (var pair in _screens)
                {
                    pair.Value.Canvas.blocksRaycasts = pair.Key == next;
                    pair.Value.Canvas.interactable = pair.Key == next;
                }
            }
            var data = _projection.Read(_session, state, includeMapDetails: next == PlayerUiScreen.WorldMap);
            _toasts.Render(state.LatestToast);
            if (!state.LatestToast.HasValue && !string.Equals(_fallbackNotice, data.Feedback, StringComparison.Ordinal))
            {
                _fallbackNotice = data.Feedback;
                _toasts.Push(data.Feedback);
            }
            _hud.Render(data, state, _projection.ElementAccent(state.CastHints.ElementId));
            switch (next)
            {
                case PlayerUiScreen.Equipment: _gear.Render(data); break;
                case PlayerUiScreen.Spellbook: _spellbook.Render(data); break;
                case PlayerUiScreen.WorldMap: _map.Render(data); break;
                case PlayerUiScreen.StyleGuide: _styleGuide.Render(data); break;
            }
            RefreshKnowledge(next);
            _radialWheel.Render(data);
            if (data.Recovering || next != PlayerUiScreen.Hud) _radialWheel.Close();
            _recoveryOverlay.Render(state);

            foreach (var tab in _navTabs) tab.Value.Present(tab.Key == next, _layout.Pink, null);
            if (changed && next != PlayerUiScreen.Hud && !preserveNavFocus) FocusActiveTab(next);
        }

        private void Command(PlayerUiCommand command)
        {
            if (_session == null) return;
            int slot = command.Slot + 1;
            PlayerCommandResult result = command.Kind switch
            {
                PlayerUiCommandKind.ActivateHotbar => _session.ActivateHotbar(slot),
                PlayerUiCommandKind.AssignHotbar => _session.AssignHotbar(slot, HotbarKind.Spell, command.Id),
                PlayerUiCommandKind.AssignItem => _session.AssignHotbar(slot, HotbarKind.Item, command.Id),
                PlayerUiCommandKind.ClearHotbar => _session.AssignHotbar(slot, HotbarKind.Empty, null),
                PlayerUiCommandKind.ActivateQuickItem => _session.UseItem(command.Id),
                PlayerUiCommandKind.UseItem => _session.UseItem(command.Id),
                PlayerUiCommandKind.UseInstance => _session.UseInstance(command.Id),
                PlayerUiCommandKind.QuickUse => _session.QuickUse(command.Id),
                PlayerUiCommandKind.MoveItem => _session.MoveItem(command.Id, command.Quantity, command.ContainerId,
                    command.GridX, command.GridY, command.Rotated),
                PlayerUiCommandKind.DropItem => _session.DropItem(command.Id, command.Quantity),
                PlayerUiCommandKind.Equip => _session.Equip(command.Id),
                PlayerUiCommandKind.Unequip => Enum.TryParse(command.Id, out EquipmentSlot gear)
                    ? _session.Unequip(gear) : PlayerCommandResult.Invalid,
                PlayerUiCommandKind.UpgradeSkill => _session.UnlockSpell(command.Id),
                PlayerUiCommandKind.SetWaypoint => _session.SetWaypoint(command.MapPosition),
                PlayerUiCommandKind.ClearWaypoint => _session.ClearWaypoint(),
                _ => PlayerCommandResult.Invalid
            };
            Result(result);
            if (result == PlayerCommandResult.Ok)
            {
                if (command.Kind is PlayerUiCommandKind.MoveItem or PlayerUiCommandKind.DropItem)
                    _layout.PlayCue?.Invoke("ui.item_drop");
                else if (command.Kind is PlayerUiCommandKind.UpgradeSkill or PlayerUiCommandKind.UseInstance or PlayerUiCommandKind.QuickUse or
                    PlayerUiCommandKind.AssignHotbar or PlayerUiCommandKind.AssignItem or PlayerUiCommandKind.SetWaypoint)
                    _layout.PlayCue?.Invoke("ui.confirm");
            }
        }

        private void Result(PlayerCommandResult result)
        {
            if (result == PlayerCommandResult.Ok) return;
            string key = result switch
            {
                PlayerCommandResult.Missing => "hud.command_missing",
                PlayerCommandResult.Locked => "hud.command_locked",
                PlayerCommandResult.Full => "hud.command_full",
                PlayerCommandResult.Unsafe => "hud.command_unsafe",
                PlayerCommandResult.Busy => "hud.command_busy",
                _ => "hud.command_invalid"
            };
            _layout.PlayCue?.Invoke("ui.invalid");
            _toasts.Push(GameStrings.Get(key));
        }

        private void Update()
        {
            if (_session == null) return;
            float dt = Time.unscaledDeltaTime;
            TickLoading(dt);
            if (_session.State == null) return;
            _layout.Tick(dt);
            if (_map.Knowledge?.NeedsRefresh == true) _renderKnowledge?.Invoke();
            _actingPalette?.Render();
            _hud.Tick(dt);
            if (_active == PlayerUiScreen.StyleGuide) _styleGuide?.Tick(dt);
            _radialWheel.Tick(dt);
            _toasts.Tick(dt);
            _menuNotice.text = _toasts.LatestMessage;
            _recoveryOverlay.Tick(dt);
            float step = dt / Mathf.Max(.01f, transitionSeconds);
            _modalProgress = Mathf.MoveTowards(_modalProgress, _active == PlayerUiScreen.Hud ? 0 : 1, step);
            _chromeProgress = Mathf.MoveTowards(_chromeProgress, IsMainMenu(_active) ? 1 : 0, step);
            _menuBackdrop.alpha = Mathf.SmoothStep(0, 1, _modalProgress);
            _menuChrome.alpha = Mathf.SmoothStep(0, 1, _chromeProgress);
            foreach (var pair in _screens)
            {
                var screen = pair.Value;
                if (!screen.Root.gameObject.activeSelf) continue;
                bool current = pair.Key == _active;
                float target = current ? 1 : 0;
                screen.Progress = Mathf.MoveTowards(screen.Progress, target, dt / (current ? .16f : .12f));
                float remaining = 1 - screen.Progress;
                float alpha = current ? 1 - remaining * remaining * remaining : screen.Progress * screen.Progress * screen.Progress;
                screen.Canvas.alpha = alpha;
                if (pair.Key != PlayerUiScreen.Hud)
                {
                    screen.Body.anchoredPosition = new Vector2(0, -14 * (1 - alpha));
                    screen.Body.localScale = Vector3.one * Mathf.Lerp(.99f, 1, alpha);
                }
                if (!current && alpha <= 0) SetVisibility(screen, false);
            }

            var input = _layout.Input;
            if (_active == PlayerUiScreen.Hud)
            {
                bool canWheel = _acting?.PaletteOpen != true && !_session.State.Recovering && !_session.State.IsPaused && !_showStyleGuide && Time.timeScale > 0f;
                var wheel = input?.QuickWheel ?? quickWheelAction?.action;
                bool wheelHeld = canWheel && wheel?.IsPressed() == true;
                if (wheelHeld)
                {
                    if (!_radialWheel.IsOpen) _radialWheel.Open();
                    _radialWheel.UpdatePointer(wheel.activeControl?.device as Gamepad);
                }
                else if (_radialWheel.IsOpen)
                {
                    if (canWheel) _radialWheel.ReleaseAndUse();
                    else _radialWheel.Close();
                }
                return;
            }
            if (_radialWheel.IsOpen) _radialWheel.Close();
            if (input == null || KnowledgeBlocksMapShortcuts || ConsumeInventoryCancel()) return;
            if (input.PreviousTab.WasPressedThisFrame()) FocusNext(true);
            else if (input.NextTab.WasPressedThisFrame()) FocusNext(false);
            if (_active == PlayerUiScreen.WorldMap) _map.UpdateInput(input);
            if (_active == PlayerUiScreen.Equipment)
            {
                bool dragging = _gear.IsDragging;
                _gear.UpdateInput();
                float axis = input.RotateAvatar.ReadValue<Vector2>().x;
                if (axis != 0) _session.RotateEquipmentPreview(axis * 80 * dt);
                if (!dragging && input.Unequip.WasPressedThisFrame()) _gear.Unequip();
            }
            if (_active != PlayerUiScreen.Spellbook && _active != PlayerUiScreen.Equipment) return;
            int slot = input.PressedHotbar();
            if (slot < 0) return;
            if (_active == PlayerUiScreen.Spellbook) _spellbook.Assign(slot);
            else _gear.Assign(slot);
        }

        private void TickLoading(float dt)
        {
            string message = (_session as IPlayerHudLoading)?.LoadingMessage;
            bool visible = !string.IsNullOrEmpty(message);
            if (visible)
            {
                _loadingGroup.gameObject.SetActive(true);
                _loadingMessage.text = message;
            }
            _loadingGroup.alpha = Mathf.MoveTowards(_loadingGroup.alpha, visible ? 1 : 0, dt / (visible ? .16f : .3f));
            if (!visible && _loadingGroup.alpha == 0 && _loadingGroup.gameObject.activeSelf)
                _loadingGroup.gameObject.SetActive(false);
        }

        private void FocusActiveTab(PlayerUiScreen selectedTab)
        {
            var events = EventSystem.current;
            if (events == null) return;
            if (_navTabs.TryGetValue(selectedTab, out var tab)) events.SetSelectedGameObject(tab.gameObject);
            else FocusNext(false);
        }

        private bool CurrentFocusIsInChrome()
        {
            var events = EventSystem.current;
            var focused = events != null ? events.currentSelectedGameObject : null;
            return focused != null && focused.transform.IsChildOf(_menuChrome.transform);
        }

        private void FocusNext(bool reverse)
        {
            var events = EventSystem.current;
            if (events == null) return;
            _focus.Clear();
            if (IsMainMenu(_active)) _menuChrome.GetComponentsInChildren(false, _focus);
            foreach (var control in _screens[_active].Root.GetComponentsInChildren<Selectable>(false)) _focus.Add(control);
            _focus.RemoveAll(control => !control.IsInteractable() || !control.isActiveAndEnabled);
            if (_focus.Count == 0) return;
            int from = _focus.FindIndex(control => control.gameObject == events.currentSelectedGameObject);
            int to = from < 0 ? reverse ? _focus.Count - 1 : 0 : (from + (reverse ? -1 : 1) + _focus.Count) % _focus.Count;
            events.SetSelectedGameObject(_focus[to].gameObject);
        }

        private static void ClearFocus(Transform root)
        {
            var events = EventSystem.current;
            var selected = events != null ? events.currentSelectedGameObject : null;
            if (selected != null && selected.transform.IsChildOf(root)) events.SetSelectedGameObject(null);
        }

        private static void SetVisibility(ScreenView screen, bool visible)
        {
            screen.Progress = visible ? 1 : 0;
            screen.Canvas.alpha = screen.Progress;
            screen.Canvas.interactable = screen.Canvas.blocksRaycasts = visible;
            screen.Root.gameObject.SetActive(visible);
        }
    }
}
