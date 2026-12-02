using System;
using MochiGrove.Gameplay.Runtime.Localization;
using MochiGrove.PlayerFoundation.Contracts;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MochiGrove.PlayerUI
{
    internal sealed class PlayerUiHud
    {
        private readonly PlayerUiLayout _ui;
        private readonly RectTransform _root;
        private readonly PlayerUiBar _health, _mana, _titan, _mount, _orb;
        private readonly PlayerUiNeedMeter[] _needs;
        private readonly PlayerUiSlot[] _hotbar = new PlayerUiSlot[8];
        private readonly PlayerUiSlot[] _quick = new PlayerUiSlot[2];
        private readonly string[] _quickIds = new string[2];
        private readonly PlayerUiMinimap _map;
        private readonly PlayerUiToasts _toasts;
        private readonly PlayerUiReticle _reticle;
        private readonly TextMeshProUGUI _clock, _activity, _mountControls, _orbControls, _side, _strike, _cargo;
        private readonly TextMeshProUGUI[] _questTitles = new TextMeshProUGUI[2];
        private readonly TextMeshProUGUI[] _questText = new TextMeshProUGUI[2];
        private readonly bool[] _questComplete = new bool[2];
        private readonly PlayerUiGlyph[] _questMarkers = new PlayerUiGlyph[2];
        private readonly PlayerObjectiveView[] _lastQuests = new PlayerObjectiveView[2];
        private PlayerObjectiveView _completedQuest;
        private float _showCompleteUntil;
        private readonly Image[] _status = new Image[5];
        private readonly CanvasGroup _vitalsGroup, _objectivesGroup, _barGroup, _castGroup, _promptGroup;
        private readonly RectTransform _backpack, _titanRoot, _mountRoot, _orbRoot, _pause, _prompt, _targetKey;
        private readonly TextMeshProUGUI _targetKeyText, _targetText;
        private readonly TextMeshProUGUI _castName;
        private readonly TextMeshProUGUI[] _castHints = new TextMeshProUGUI[4];
        private readonly Image _vignette;
        private readonly Image _strikeArc;
        private readonly Color _cold;
        private PlayerViewState _snapshot;
        private float _castActiveUntil;
        private string _lastElement;
        private bool _chilled;

        internal PlayerUiHud(PlayerUiLayout ui, RectTransform root, Action<PlayerUiCommand> command, Action showMap, PlayerUiToasts toasts)
        {
            _ui = ui;
            _root = root;
            _toasts = toasts;
            _cold = new Color32(152, 226, 249, 255);
            _vignette = PlayerUiLayout.Image(root, "VitalsVignette", 0, 0, 0, 0, Color.clear);
            _vignette.sprite = ui.VignetteSprite;
            _vignette.preserveAspect = false;
            PlayerUiLayout.Stretch(_vignette.rectTransform);
            var vitals = PlayerUiLayout.Dock(root, "Vitals", Vector2.up, new Vector2(44, -27), 432, 239);
            _vitalsGroup = Group(vitals);
            _health = new PlayerUiBar(ui, vitals, "HP", "need_health", "♥", 0, 0, 432, 50, ui.Pink, damageTrail: true);
            _mana = new PlayerUiBar(ui, vitals, "MP", "need_mana", "◆", 0, 60, 432, 49, ui.Cyan);
            string[] needKeys = { "hunger", "thirst", "rest", "warmth" };
            Color[] needColors = { ui.Pink, ui.Cyan, ui.Violet, _cold };
            _needs = new PlayerUiNeedMeter[needKeys.Length];
            for (int i = 0; i < _needs.Length; i++)
                _needs[i] = new PlayerUiNeedMeter(ui, vitals, GameStrings.Get("hud." + needKeys[i]), "need_" + needKeys[i],
                    i % 2 * 216, 120 + i / 2 * 39, needColors[i]);
            string[] statusKeys = { "chilled", "burning", "wet", "exhausted", "heavy_load" };
            Color[] statusColors = { _cold, ui.Pink, ui.Cyan, ui.Violet, ui.Muted };
            for (int i = 0; i < _status.Length; i++)
            {
                var chip = ui.Frame(vitals, statusKeys[i], i * 42, 205, 34, 34, true, 7);
                _status[i] = PlayerUiLayout.Image(chip.transform, "StatusGlyph", 5, 5, 24, 24, statusColors[i]);
                _status[i].sprite = ui.Icon("status_" + statusKeys[i]);
                chip.gameObject.SetActive(false);
            }

            var right = PlayerUiLayout.Dock(root, "MapAndObjectives", Vector2.one, new Vector2(-14, -13), 282, 464);
            _map = new PlayerUiMinimap(ui, right, 32, 0, 236, true, showMap);
            var clock = ui.Frame(right, "ClockWeather", 38, 239, 230, 27, cut: 7);
            _clock = ui.Label(clock.transform, "Label", "", 0, 0, 230, 27, 16, TextAnchor.MiddleCenter, ui.Muted);
            var quests = ui.Frame(right, "QuestTracker", 0, 275, 282, 210, true).rectTransform;
            _objectivesGroup = Group(quests);
            ui.Heading(quests, GameStrings.Get("hud.objectives"), 13, 3, 250, 17);
            PlayerUiLayout.Line(quests, 10, 36, 262, ui.Faint);
            for (int i = 0; i < _questTitles.Length; i++)
            {
                float y = 37 + 62 * i;
                _questMarkers[i] = PlayerUiGlyph.Create(quests, "QuestDiamond" + i, 19, y + 9, 8, 8,
                    PlayerUiGlyph.Shape.Diamond, ui.Pink);
                _questTitles[i] = ui.Label(quests, "QuestTitle" + i, "", 33, y, 232, 24, 17);
                _questText[i] = ui.Label(quests, "Objective" + i, "", 19, y + 23, 246, 39, 15, TextAnchor.UpperLeft, ui.Muted);
                _questText[i].enableAutoSizing = true;
                _questText[i].fontSizeMin = 12;
                _questText[i].fontSizeMax = 15;
            }
            _side = ui.Label(quests, "NearbyObjective", "", 19, 163, 246, 44, 15, TextAnchor.UpperLeft, ui.Muted);
            _side.enableAutoSizing = true;
            _side.fontSizeMin = 12;
            _side.fontSizeMax = 15;

            var bottom = PlayerUiLayout.Dock(root, "HotbarAndCast", new Vector2(.5f, 0), new Vector2(0, 29), 704, 199);
            _barGroup = Group(bottom);
            var tray = ui.Frame(bottom, "Hotbar", 11, 94, 682, 105, true, 15).rectTransform;
            for (int i = 0; i < _hotbar.Length; i++)
            {
                int slot = i;
                _hotbar[i] = new PlayerUiSlot(ui, tray, "Hotbar" + (i + 1), 13 + i * 82.6f, 14, 78, 76,
                    () => command(new PlayerUiCommand(PlayerUiCommandKind.ActivateHotbar, slot: slot)), (i + 1).ToString());
            }
            PlayerUiGlyph.Create(tray, "HotbarFinial", 333, 90, 18, 23, PlayerUiGlyph.Shape.Diamond, ui.Pink);
            PlayerUiGlyph.Create(tray, "HotbarFinialCenter", 336, 94, 12, 15, PlayerUiGlyph.Shape.Diamond, ui.TextColor);
            var cast = ui.Frame(bottom, "CastMethods", 0, 40, 704, 45, true, 12);
            _castGroup = Group(cast.rectTransform);
            _castName = ui.Label(cast.transform, "Element", "", 12, 0, 104, 45, 17, bold: true);
            string[] methods = { "draw", "aim", "place", "channel" };
            float[] offsets = { 119, 239, 401, 557 };
            for (int i = 0; i < methods.Length; i++)
            {
                float x = offsets[i];
                PlayerUiLayout.Image(cast.transform, methods[i] + "Glyph", x, 13, 19, 19, ui.Cyan).sprite = ui.Icon("cast_" + methods[i]);
                float rightEdge = i == methods.Length - 1 ? 692 : offsets[i + 1];
                _castHints[i] = ui.Label(cast.transform, methods[i], "", x + 22, 1, rightEdge - x - 26, 43, 14);
                _castHints[i].enableAutoSizing = true;
                _castHints[i].fontSizeMin = 12;
                _castHints[i].fontSizeMax = 14;
            }
            _backpack = Pill(ui, bottom, "BackpackOff", GameStrings.Get("hud.backpack_off"), 142, 4, 420, 30).rectTransform.parent as RectTransform;

            var left = PlayerUiLayout.Dock(root, "MountAndItems", Vector2.zero, new Vector2(42, 44), 346, 213);
            for (int i = 0; i < _quick.Length; i++)
            {
                int slot = i;
                _quick[i] = new PlayerUiSlot(ui, left, "QuickItem" + (i + 1), i * 82, 129, 74, 84,
                    () => command(new PlayerUiCommand(PlayerUiCommandKind.ActivateQuickItem, _quickIds[slot])));
            }
            _mountRoot = PlayerUiLayout.Rect(left, "Mounted", 0, 15, 346, 109);
            _mount = new PlayerUiBar(ui, _mountRoot, GameStrings.Get("hud.horse_stamina"), "map_horse", "◇",
                0, 0, 346, 44, ui.Violet);
            _mountControls = Pill(ui, _mountRoot, "MountControls", "", 0, 48, 346, 32);
            _cargo = Pill(ui, left, "Cargo", "", 0, 96, 346, 29);

            _titanRoot = PlayerUiLayout.Dock(root, "TitanHud", new Vector2(.5f, 1), new Vector2(0, -27), 520, 80);
            _titan = new PlayerUiBar(ui, _titanRoot, GameStrings.Get("hud.the_blue"), "map_the_blue", "◆",
                0, 0, 520, 48, ui.Violet, damageTrail: true);
            _activity = Pill(ui, _titanRoot, "TitanActivity", "", 125, 51, 270, 27);
            var center = PlayerUiLayout.Dock(root, "ReticleHints", Vector2.one * .5f, Vector2.zero, 1, 1);
            _strike = Pill(ui, center, "TitanStrike", "", -215, 64, 430, 35);
            _strikeArc = PlayerUiLayout.Image(center, "StrikeWindup", -28, -28, 56, 56, ui.Pink);
            _strikeArc.sprite = ui.RingSprite;
            _strikeArc.type = Image.Type.Filled;
            _strikeArc.fillMethod = Image.FillMethod.Radial360;
            _strikeArc.fillOrigin = (int)Image.Origin360.Top;
            _reticle = new PlayerUiReticle(ui, root);

            _prompt = ui.Frame(root, "InteractionPrompt", 0, 0, 362, 48, true, 12).rectTransform;
            _prompt.anchorMin = _prompt.anchorMax = _prompt.pivot = Vector2.one * .5f;
            _promptGroup = Group(_prompt);
            _promptGroup.alpha = 0;
            _targetKey = ui.Frame(_prompt, "InteractKeycap", 8, 7, 55, 34, cut: 6).rectTransform;
            _targetKeyText = ui.Label(_targetKey, "Key", "", 4, 0, 47, 34, 15, TextAnchor.MiddleCenter, bold: true);
            _targetText = ui.Label(_prompt, "Action", "", 72, 3, 280, 42, 17);

            _orbRoot = PlayerUiLayout.Dock(root, "ScoutOrbHud", new Vector2(.5f, 1), new Vector2(0, -27), 430, 68);
            _orb = new PlayerUiBar(ui, _orbRoot, GameStrings.Get("hud.scout_orb"), "element_light", "◆", 0, 0, 430, 48, ui.Cyan);
            var orbBottom = PlayerUiLayout.Dock(root, "ScoutControls", new Vector2(.5f, 0), new Vector2(0, 33), 570, 36);
            _orbControls = Pill(ui, orbBottom, "Controls", "", 0, 0, 570, 36);
            _pause = PlayerUiLayout.Dock(root, "StandalonePause", new Vector2(.5f, 1), new Vector2(0, -127), 366, 44);
            Pill(ui, _pause, "PauseLabel", GameStrings.Get("hud.paused"), 0, 0, 366, 44);
        }

        internal void Render(PlayerUiState state, PlayerViewState snapshot, Color elementAccent)
        {
            _snapshot = snapshot;
            bool orb = snapshot.ScoutOrb?.Active == true;
            RenderVitals(_health, _mana, state);
            _needs[0].Render(snapshot.Hunger, _toasts);
            _needs[1].Render(snapshot.Thirst, _toasts);
            _needs[2].Render(snapshot.Rest, _toasts);
            _needs[3].Render(snapshot.Warmth, _toasts);
            _map.Render(state.Map, overview: false);
            _clock.text = $"{Clock(snapshot.WorldHour)} · {GameStrings.Get(snapshot.IsFoggy ? "hud.misty" : "hud.clear")}";
            RenderObjectives(snapshot);
            ShowStatus(0, snapshot.IsChilled);
            ShowStatus(1, snapshot.IsBurning);
            ShowStatus(2, snapshot.IsWet);
            ShowStatus(3, snapshot.IsExhausted);
            ShowStatus(4, snapshot.CarryPace < .9f);
            if (snapshot.IsChilled && !_chilled)
                _toasts.Push(GameStrings.Get("hud.chilled_notice"), icon: _status[0].sprite);
            _chilled = snapshot.IsChilled;

            for (int i = 0; i < _hotbar.Length; i++)
            {
                var entry = state.Hotbar[i];
                _hotbar[i].Render(entry, interactable: entry != null);
            }
            for (int i = 0; i < _quick.Length; i++)
            {
                var entry = orb ? null : state.QuickItems[i];
                _quickIds[i] = entry?.Id;
                _quick[i].Render(entry, interactable: entry != null);
                _quick[i].Button.SetLitRim(entry != null);
                _quick[i].Button.gameObject.SetActive(!orb);
            }

            var cast = snapshot.CastHints;
            if (cast.ElementId != _lastElement || cast.IsDrawing || cast.IsAiming || cast.IsChannelling)
                _castActiveUntil = Time.unscaledTime + 8;
            _lastElement = cast.ElementId;
            _castName.text = cast.ElementName;
            _castName.color = elementAccent;
            _castHints[0].text = cast.DrawnHint;
            _castHints[1].text = cast.AimedHint;
            _castHints[2].text = cast.PlacedHint;
            _castHints[3].text = cast.ChannelHint;
            _castGroup.gameObject.SetActive(!string.IsNullOrEmpty(cast.ElementName));
            _backpack.gameObject.SetActive(!state.BackpackWorn && !snapshot.Recovering && !orb);
            _pause.gameObject.SetActive(snapshot.IsPaused);
            _reticle.Render(cast, !string.IsNullOrEmpty(snapshot.InteractPrompt?.KeyHint),
                elementAccent, !snapshot.IsPaused && !snapshot.Recovering && !orb);

            var titan = snapshot.Titan.GetValueOrDefault();
            _titanRoot.gameObject.SetActive(titan.Visible && !orb);
            _titan.Meter(titan.Health, titan.MaxHealth);
            SetPill(_activity, titan.Activity);
            SetPill(_strike, !orb && !snapshot.IsPaused ? titan.PlayerInStrikeDanger ? GameStrings.Get("hud.windup") :
                titan.Recovering ? GameStrings.Get("hud.titan_recovery") : null : null);
            _strikeArc.fillAmount = titan.WindupFraction;
            _strikeArc.enabled = !orb && !snapshot.IsPaused && titan.PlayerInStrikeDanger;

            var mount = snapshot.Mount.GetValueOrDefault();
            _mountRoot.gameObject.SetActive(mount.Mounted && !orb);
            float stamina = Mathf.Clamp01(mount.Stamina / 100);
            _mount.Render($"{stamina:P0}", stamina);
            string ride = mount.AutoRiding ? GameStrings.Get("hud.auto_riding") : $"[{mount.AutoRideKey}] {GameStrings.Get("hud.auto_ride")}";
            SetPill(_mountControls, $"{GameStrings.Get(mount.Spooked ? "hud.mount_spooked" : "hud.mount_calm")} · {ride} · [{mount.DismountKey}] {GameStrings.Get("hud.dismount")}");
            SetPill(_cargo, orb ? null : mount.CargoHint);
            var scout = snapshot.ScoutOrb.GetValueOrDefault();
            _orbRoot.gameObject.SetActive(orb);
            _orb.Render($"{scout.RemainingSeconds:0}s · {scout.Distance:0}/{scout.MaxRange:0} m",
                scout.MaxSeconds > 0 ? scout.RemainingSeconds / scout.MaxSeconds : 0);
            SetPill(_orbControls, orb ? scout.Controls : null);
        }

        private void RenderObjectives(PlayerViewState snapshot)
        {
            var objectives = snapshot.Objectives;
            int slot = 0;
            float now = Time.unscaledTime;
            foreach (var last in _lastQuests)
            {
                if (last.Complete || string.IsNullOrEmpty(last.Id)) continue;
                foreach (string completedId in snapshot.CompletedObjectiveIds)
                {
                    if (completedId != last.Id) continue;
                    _completedQuest = new PlayerObjectiveView(last.Id, last.Title, last.Text, true, last.Optional);
                    _showCompleteUntil = now + 1.2f;
                    _toasts.Push(last.Text, ToastPriority.Progress);
                    break;
                }
            }
            bool holdComplete = now < _showCompleteUntil;
            int normalSlots = holdComplete ? _lastQuests.Length - 1 : _lastQuests.Length;
            for (int pass = 0; pass < 2; pass++)
                foreach (var objective in objectives)
                {
                    if (slot == normalSlots || objective.Complete != (pass == 1) ||
                        holdComplete && objective.Id == _completedQuest.Id) continue;
                    PresentObjective(slot++, objective);
                }
            for (int i = slot; i < _lastQuests.Length; i++) PresentObjective(i, default);
            if (holdComplete)
            {
                PresentObjective(_lastQuests.Length - 1, _completedQuest);
                slot++;
            }
            _side.text = snapshot.SidePrompt;
            _objectivesGroup.gameObject.SetActive(slot > 0 || !string.IsNullOrEmpty(snapshot.SidePrompt));
        }

        private void PresentObjective(int slot, PlayerObjectiveView objective)
        {
            _lastQuests[slot] = objective;
            _questComplete[slot] = objective.Complete;
            _questMarkers[slot].gameObject.SetActive(!objective.Complete && !string.IsNullOrEmpty(objective.Id));
            _questTitles[slot].text = objective.Complete ? "✓  " + objective.Title : objective.Title;
            _questText[slot].text = objective.Text;
        }

        internal void RejectCast() => _reticle.Reject();

        internal void Reset()
        {
            _snapshot = null;
            Array.Clear(_lastQuests, 0, _lastQuests.Length);
            _showCompleteUntil = 0;
            _chilled = false;
            _lastElement = null;
        }

        internal void Tick(float dt)
        {
            if (_snapshot == null) return;
            float now = Time.unscaledTime;
            bool orb = _snapshot.ScoutOrb?.Active == true;
            float visibility = orb ? 0 : 1;
            Fade(_vitalsGroup, visibility, dt, .15f);
            Fade(_objectivesGroup, visibility, dt, .15f);
            Fade(_barGroup, visibility, dt, .15f);
            Fade(_castGroup, now < _castActiveUntil ? 1 : .4f, dt, .18f);
            _barGroup.interactable = _barGroup.blocksRaycasts = !orb && !_snapshot.IsPaused && !_snapshot.Recovering;
            _health.Tick(dt);
            _mana.Tick(dt);
            _titan.Tick(dt);
            _mount.Tick(dt);
            _orb.Tick(dt);
            foreach (var meter in _needs) meter.Tick(dt, now);
            bool running = _snapshot.Panel == PlayerPanel.None && !_snapshot.IsPaused && !_snapshot.Recovering;
            foreach (var slot in _hotbar) slot.Tick(dt, running && Time.timeScale > 0);
            float completionPulse = now < _showCompleteUntil ? .5f + .5f * Mathf.Sin(now * 16) : 0;
            _questTitles[0].color = _ui.TextColor;
            _questTitles[1].color = _questComplete[1] ? Color.Lerp(_ui.TextColor, _ui.Pink, completionPulse) : _ui.TextColor;
            _reticle.Tick(dt);
            UpdatePrompt(dt, running && !orb);
            float health = _snapshot.MaxHealth > 0 ? _snapshot.Health / _snapshot.MaxHealth : 1;
            float danger = Mathf.Clamp01((.25f - health) / .25f);
            float cold = _snapshot.IsChilled ? Mathf.Clamp01(1 - _snapshot.Warmth / 100) : 0;
            float pulseStrength = .65f + .35f * Mathf.Sin(now * 5.2f);
            _vignette.color = PlayerUiFrame.WithAlpha(danger >= cold ? _ui.Pink : _cold,
                running && !orb ? Mathf.Max(danger, cold) * pulseStrength * .32f : 0);
        }

        private void UpdatePrompt(float dt, bool visible)
        {
            var data = _snapshot.InteractPrompt;
            bool show = visible && data.HasValue;
            if (show)
            {
                var target = data.Value;
                Vector2 position = new Vector2(0, -219);
                if (!target.ScreenAnchored)
                {
                    // Draw against the current camera transform even while snapshots are throttled.
                    var camera = UnityEngine.Camera.main;
                    if (!camera) show = false;
                    else
                    {
                        Vector3 screen = camera.WorldToScreenPoint(target.WorldPosition);
                        show = screen.z > 0 && RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, screen, _ui.Camera, out position);
                    }
                }
                if (show)
                {
                    var bounds = _root.rect;
                    position.x = Mathf.Clamp(position.x, bounds.xMin + 198, bounds.xMax - 198);
                    position.y = Mathf.Clamp(position.y + 43, bounds.yMin + 170, bounds.yMax - 60);
                    _prompt.anchoredPosition = position;
                    bool hasKey = !string.IsNullOrEmpty(target.KeyHint);
                    _targetKey.gameObject.SetActive(hasKey);
                    _targetKeyText.text = target.KeyHint;
                    _targetText.text = string.IsNullOrEmpty(target.SubHint) ? target.Label : target.Label + " · " + target.SubHint;
                    PlayerUiLayout.Place(_targetText.rectTransform, hasKey ? 72 : 12, 3, hasKey ? 280 : 338, 42);
                }
            }
            Fade(_promptGroup, show ? 1 : 0, dt, .1f);
        }

        internal static string Clock(float hour)
        {
            int minutes = Mathf.FloorToInt(Mathf.Repeat(hour, 24) * 60);
            return $"{minutes / 60:00}:{minutes % 60:00}";
        }

        private void ShowStatus(int index, bool value) => _status[index].transform.parent.gameObject.SetActive(value);

        private static void Fade(CanvasGroup group, float alpha, float dt, float seconds) =>
            group.alpha = Mathf.MoveTowards(group.alpha, alpha, dt / seconds);

        private static CanvasGroup Group(RectTransform root) => root.gameObject.AddComponent<CanvasGroup>();

        private static TextMeshProUGUI Pill(PlayerUiLayout ui, Transform parent, string name, string text, float x, float y, float w, float h)
        {
            var frame = ui.Frame(parent, name, x, y, w, h, cut: 8);
            return ui.Label(frame.transform, "Label", text, 8, 1, w - 16, h - 2, 15, TextAnchor.MiddleCenter, ui.Muted);
        }

        private static void SetPill(TextMeshProUGUI label, string text)
        {
            label.transform.parent.gameObject.SetActive(!string.IsNullOrWhiteSpace(text));
            label.text = text;
        }

        internal static void RenderVitals(PlayerUiBar health, PlayerUiBar mana, PlayerUiState state)
        {
            health.Meter(state.Health.Current, state.Health.Maximum);
            mana.Meter(state.Mana.Current, state.Mana.Maximum);
        }

        internal static PlayerUiBar[] BuildNeeds(PlayerUiLayout ui, Transform root, float x, float y, float w,
            float h, bool stacked)
        {
            string[] names = { "Hunger", "Thirst", "Rest", "Warmth" };
            string[] icons = { "need_hunger", "need_thirst", "need_rest", "need_warmth" };
            string[] glyphs = { "Ⅱ", "♢", "☾", "❄" };
            Color[] accents = { ui.Pink, ui.Cyan, ui.Violet, new Color32(152, 226, 249, 255) };
            var bars = new PlayerUiBar[names.Length];
            for (int i = 0; i < bars.Length; i++)
            {
                float bx = x + (stacked ? 0 : i % 2 * (w + 13));
                float by = y + (stacked ? i * (h + 1) : i / 2 * (h + 12));
                bars[i] = new PlayerUiBar(ui, root, names[i], icons[i], glyphs[i], bx, by, w, h, accents[i], !stacked);
            }
            return bars;
        }

        internal static void RenderNeeds(PlayerUiBar[] bars, PlayerUiNeedState[] needs)
        {
            for (int i = 0; i < bars.Length; i++)
            {
                float severity = 0;
                bool present = false;
                foreach (var need in needs)
                {
                    if ((int)need.Kind != i) continue;
                    severity = 1 - need.Severity;
                    present = true;
                    break;
                }
                bars[i].Render(present ? $"{severity:P0}" : "—", severity);
            }
        }
    }
}
