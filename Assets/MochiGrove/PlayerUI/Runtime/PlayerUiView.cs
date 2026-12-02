using System;
using System.Collections.Generic;
using MochiGrove.PlayerFoundation.Contracts;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MochiGrove.PlayerUI
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster))]
    public sealed class PlayerUiView : MonoBehaviour, IPlayerFoundationView
    {
        [SerializeField] private Font textFont;
        [SerializeField] private Texture wordmark;
        [SerializeField] private Texture riverOverlay;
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
        private Text _menuFeedback;
        private RectTransform _menuFeedbackRoot;
        private string _commandError, _lastFeedback;
        private float _errorUntil, _feedbackUntil;
        private bool _feedbackVisible;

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
            if (quickWheelAction != null && quickWheelAction.action != null)
                quickWheelAction.action.Enable();
        }
        private void OnDisable()
        {
            _radialWheel?.Close();
            _gear?.CancelDrag();
            if (quickWheelAction != null && quickWheelAction.action != null)
                quickWheelAction.action.Disable();
        }
        private void OnDestroy()
        {
            Unbind();
            if (_layout?.MinimapMaterial != null) Destroy(_layout.MinimapMaterial);
        }

        public void Bind(IPlayerFoundation session)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));
            if (ReferenceEquals(session, _session)) return;
            Build();
            Unbind();
            _session = session;
            _session.Changed += Refresh;
            Refresh();
        }

        public void Unbind()
        {
            if (_session == null) return;
            _session.Changed -= Refresh;
            _session = null;
            _projection.Reset();
            _commandError = _lastFeedback = null;
            _feedbackVisible = false;
            _menuFeedbackRoot.gameObject.SetActive(false);
            _modalProgress = _chromeProgress = 0;
            _menuBackdrop.alpha = _menuChrome.alpha = 0;
            _menuBackdrop.blocksRaycasts = false;
            _menuChrome.interactable = _menuChrome.blocksRaycasts = false;
            ClearFocus(_menuChrome.transform);
            _layout.HideTooltip();
            _spellbook.CancelDrag();
            _gear.CancelDrag();
            _radialWheel.Close();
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
            _layout = new PlayerUiLayout(root, null, textFont, wordmark);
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

            _hud = new PlayerUiHud(_layout, AddScreen(PlayerUiScreen.Hud), Command, () => Open(PlayerUiScreen.WorldMap));
            _gear = new PlayerUiGear(_layout, AddScreen(PlayerUiScreen.Equipment), Command,
                id => PlayerUiProjection.Comparison(_session, id), value => _session?.RotateEquipmentPreview(value),
                value => _session?.SetEquipmentPreviewZoom(value), () => _session?.ResetEquipmentPreview());
            _spellbook = new PlayerUiSpellbook(_layout, AddScreen(PlayerUiScreen.Spellbook), Command);
            _map = new PlayerUiWorldMap(_layout, AddScreen(PlayerUiScreen.WorldMap), Command);
            _radialWheel = new PlayerUiRadialWheel(_layout, root, Command);
            _recoveryOverlay = new PlayerUiRecoveryOverlay(_layout, root);
            _menuFeedbackRoot = _layout.Frame(root, "CommandFeedback", 609, 865, 454, 35).rectTransform;
            _menuFeedback = _layout.Label(_menuFeedbackRoot, "Feedback", "", 8, 0, 438, 35, 15, TextAnchor.MiddleCenter);
            _menuFeedbackRoot.gameObject.SetActive(false);
        }

        private RectTransform AddScreen(PlayerUiScreen screen)
        {
            var rect = PlayerUiLayout.Rect(_layout.Root, screen.ToString(), 0, 0, PlayerUiLayout.Width, PlayerUiLayout.Height);
            var body = PlayerUiLayout.Rect(rect, "Content", 0, 0, PlayerUiLayout.Width, PlayerUiLayout.Height);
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
                "│      H E O   D A   D E N      │      T H E   B L U E   ·   S Y S T E M I C   W O R L D",
                263, 0, 940, 50, 15);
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
                ClearFocus(_screens[_active].Root);
                if (!IsMainMenu(next)) ClearFocus(_menuChrome.transform);
                _spellbook.CancelDrag();
                _gear.CancelDrag();
                if (next != PlayerUiScreen.Hud) _radialWheel.Close();
                _layout.HideTooltip();
                _active = next;
                _menuBackdrop.blocksRaycasts = next != PlayerUiScreen.Hud;
                if (next == PlayerUiScreen.Equipment) _gear.ResetZoom();
                var active = _screens[next];
                active.Root.gameObject.SetActive(true);
                active.Root.SetAsLastSibling();
                _menuChrome.transform.SetAsLastSibling();
                _menuChrome.blocksRaycasts = _menuChrome.interactable = IsMainMenu(next);
                if (_menuFeedbackRoot.gameObject.activeSelf) _menuFeedbackRoot.SetAsLastSibling();
                foreach (var pair in _screens)
                {
                    pair.Value.Canvas.blocksRaycasts = pair.Key == next;
                    pair.Value.Canvas.interactable = pair.Key == next;
                }
            }
            var data = _projection.Read(_session, state, includeMapDetails: next == PlayerUiScreen.WorldMap);
            float now = Time.unscaledTime;
            if (!string.Equals(_lastFeedback, data.Feedback, StringComparison.Ordinal))
            {
                _lastFeedback = data.Feedback;
                _feedbackUntil = now + 2.6f;
            }
            data.Feedback = !string.IsNullOrEmpty(_commandError) && now < _errorUntil ? _commandError :
                now < _feedbackUntil || state.Sleeping ? _lastFeedback : null;
            _feedbackVisible = !string.IsNullOrWhiteSpace(data.Feedback);
            UpdateFeedback(data);
            switch (next)
            {
                case PlayerUiScreen.Equipment: _gear.Render(data); break;
                case PlayerUiScreen.Spellbook: _spellbook.Render(data); break;
                case PlayerUiScreen.WorldMap: _map.Render(data); break;
                case PlayerUiScreen.StyleGuide: _styleGuide.Render(data); break;
                default: _hud.Render(data); break;
            }
            _radialWheel.Render(data);
            if (data.Recovering || next != PlayerUiScreen.Hud) _radialWheel.Close();
            _recoveryOverlay.Render(data.Recovering, data.RecoveryProgress);

            foreach (var tab in _navTabs) tab.Value.Present(tab.Key == next, _layout.Pink, null);
            if (changed && next != PlayerUiScreen.Hud && !preserveNavFocus) FocusActiveTab(next);
        }

        private void UpdateFeedback(PlayerUiState state)
        {
            _menuFeedback.text = state.Feedback;
            _menuFeedbackRoot.gameObject.SetActive(_active != PlayerUiScreen.Hud && _active != PlayerUiScreen.StyleGuide &&
                _commandError != null && _feedbackVisible);
            if (_menuFeedbackRoot.gameObject.activeSelf) _menuFeedbackRoot.SetAsLastSibling();
        }

        private void Command(PlayerUiCommand command)
        {
            if (_session == null) return;
            int slot = command.Slot + 1;
            _commandError = null;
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
        }

        private void Result(PlayerCommandResult result)
        {
            _commandError = result switch
            {
                PlayerCommandResult.Ok => null,
                PlayerCommandResult.Missing => "The item is no longer available.",
                PlayerCommandResult.Locked => "The requirements are not met.",
                PlayerCommandResult.Full => "Inventory is full.",
                PlayerCommandResult.Unsafe => "This action needs a safe place.",
                PlayerCommandResult.Busy => "Finish the current action first.",
                _ => "This action is unavailable."
            };
            _errorUntil = Time.unscaledTime + 2.6f;
            Refresh();
        }

        private void Update()
        {
            if (_session == null) return;
            float step = Time.unscaledDeltaTime / Mathf.Max(.01f, transitionSeconds);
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
                screen.Progress = Mathf.MoveTowards(screen.Progress, target, step);
                float alpha = Mathf.SmoothStep(0, 1, screen.Progress);
                screen.Canvas.alpha = alpha;
                if (pair.Key != PlayerUiScreen.Hud)
                    screen.Body.anchoredPosition = new Vector2(0, -10 * (1 - alpha));
                if (!current && alpha <= 0) SetVisibility(screen, false);
            }

            float now = Time.unscaledTime;
            bool errorExpired = _commandError != null && now >= _errorUntil;
            if (errorExpired) _commandError = null;
            if (errorExpired || _feedbackVisible && _commandError == null && now >= _feedbackUntil && !_session.State.Sleeping)
                Refresh();

            var keyboard = Keyboard.current;
            if (_active == PlayerUiScreen.Hud)
            {
                bool canWheel = !_session.State.Recovering && !_showStyleGuide && Time.timeScale > 0f;
                bool wheelHeld = canWheel && IsQuickWheelHeld(keyboard);
                if (wheelHeld)
                {
                    if (!_radialWheel.IsOpen) _radialWheel.Open();
                    _radialWheel.UpdatePointer();
                }
                else if (_radialWheel.IsOpen)
                {
                    if (canWheel) _radialWheel.ReleaseAndUse();
                    else _radialWheel.Close();
                }
                return;
            }
            if (_radialWheel.IsOpen) _radialWheel.Close();
            if (keyboard == null) return;
            if (keyboard.tabKey.wasPressedThisFrame) FocusNext(keyboard.shiftKey.isPressed);
            if (_active == PlayerUiScreen.WorldMap) _map.UpdateInput(keyboard);
            if (_active == PlayerUiScreen.Equipment)
            {
                _gear.UpdateInput();
                float axis = (keyboard.dKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed ? 1 : 0);
                if (axis != 0) _session.RotateEquipmentPreview(axis * 80 * Time.unscaledDeltaTime);
                if (keyboard.fKey.wasPressedThisFrame) _gear.Unequip();
            }
            if (_active != PlayerUiScreen.Spellbook && _active != PlayerUiScreen.Equipment) return;
            for (int i = 0; i < 8; i++)
            {
                if (!keyboard[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame) continue;
                if (_active == PlayerUiScreen.Spellbook) _spellbook.Assign(i);
                else _gear.Assign(i);
                break;
            }
        }

        private bool IsQuickWheelHeld(Keyboard keyboard)
        {
            if (quickWheelAction != null && quickWheelAction.action != null)
                return quickWheelAction.action.IsPressed();
            return keyboard != null && keyboard.tabKey.isPressed;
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
