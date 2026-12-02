using System;
using UnityEngine;
using UnityEngine.UI;

namespace MochiGrove.PlayerUI
{
    internal sealed class PlayerUiHud
    {
        private readonly PlayerUiBar _health;
        private readonly PlayerUiBar _mana;
        private readonly PlayerUiBar[] _needs;
        private readonly PlayerUiSlot[] _hotbar = new PlayerUiSlot[8];
        private readonly PlayerUiSlot[] _quick = new PlayerUiSlot[2];
        private readonly string[] _quickIds = new string[2];
        private readonly PlayerUiMinimap _map;
        private readonly Text _emptyQuests;
        private readonly RectTransform[] _questRows = new RectTransform[2];
        private readonly Text[] _questMarkers = new Text[2];
        private readonly Text[] _objectiveMarkers = new Text[2];
        private readonly Color _trackedQuest, _untrackedQuest;
        private readonly Text[] _questTitles = new Text[2];
        private readonly Text[] _questObjectives = new Text[2];
        private readonly Text _feedback;
        private readonly RectTransform _backpackHint;

        internal PlayerUiHud(PlayerUiLayout ui, RectTransform root, Action<PlayerUiCommand> command, Action showMap)
        {
            _health = new PlayerUiBar(ui, root, "HP", "stat_hp", "♥", 44, 27, 432, 50, ui.Pink);
            _mana = new PlayerUiBar(ui, root, "MP", "stat_mp", "◆", 44, 87, 432, 49, ui.Cyan);
            _needs = BuildNeeds(ui, root, 865, 25, 248, 43, false);
            _map = new PlayerUiMinimap(ui, root, 1415, 13, 236, true, showMap);
            var questPanel = ui.Frame(root, "QuestTracker", 1376, 274, 282, 222, true).rectTransform;
            _trackedQuest = ui.Pink;
            _untrackedQuest = ui.Muted;
            ui.Heading(questPanel, "Quests", 13, 3, 250, 17);
            PlayerUiLayout.Line(questPanel, 10, 36, 262, ui.Faint);
            _emptyQuests = ui.Label(questPanel, "EmptyState", "No tracked quests", 31, 52, 220, 35, 15,
                tint: ui.Muted);
            for (int i = 0; i < _questTitles.Length; i++)
            {
                float y = 36 + 89 * i;
                var row = _questRows[i] = PlayerUiLayout.Rect(questPanel, "QuestRow" + (i + 1), 10, y, 262, 89);
                if (i > 0) PlayerUiLayout.Line(row, 0, 0, 262, ui.Faint);
                _questMarkers[i] = ui.Label(row, "QuestMarker", "◇", 16, 8, 28, 27, 20, TextAnchor.MiddleCenter);
                _questTitles[i] = ui.Label(row, "QuestTitle", "", 51, 7, 205, 29, 17);
                _objectiveMarkers[i] = ui.Label(row, "ObjectiveMarker", "□", 16, 34, 28, 24, 18, TextAnchor.MiddleCenter);
                _questObjectives[i] = ui.Label(row, "Objective", "", 51, 35, 204, 48, 14, TextAnchor.UpperLeft, ui.Muted);
            }
            var tray = ui.Frame(root, "Hotbar", 496, 807, 682, 105, true, 15).rectTransform;
            for (int i = 0; i < _hotbar.Length; i++)
            {
                int slot = i;
                _hotbar[i] = new PlayerUiSlot(ui, tray, "Hotbar" + (i + 1), 13 + i * 82.6f, 14, 78, 76,
                    () => command(new PlayerUiCommand(PlayerUiCommandKind.ActivateHotbar, slot: slot)), (i + 1).ToString());
            }
            PlayerUiGlyph.Create(root, "HotbarFinial", 829, 897, 18, 23, PlayerUiGlyph.Shape.Diamond, ui.Pink);
            PlayerUiGlyph.Create(root, "HotbarFinialCenter", 832, 901, 12, 15, PlayerUiGlyph.Shape.Diamond, ui.TextColor);
            for (int i = 0; i < _quick.Length; i++)
            {
                int slot = i;
                _quick[i] = new PlayerUiSlot(ui, root, "QuickItem" + (i + 1), 42 + i * 82, 813, 74, 84,
                    () => command(new PlayerUiCommand(PlayerUiCommandKind.ActivateQuickItem, _quickIds[slot])));
            }
            _feedback = ui.Label(root, "ActionFeedback", "", 548, 753, 576, 36, 17, TextAnchor.MiddleCenter, bold: true);
            var shadow = _feedback.gameObject.AddComponent<Shadow>();
            shadow.effectColor = Color.black;

            var hintFrame = ui.Frame(root, "BackpackOffHint", 626, 715, 420, 30, cut: 8);
            hintFrame.Style(new Color32(24, 15, 31, 210), ui.Faint, Color.clear, 8);
            ui.Label(hintFrame.transform, "Text", "Backpack off — hold Tab for pockets", 10, 0, 400, 30, 14,
                TextAnchor.MiddleCenter, ui.Muted);
            _backpackHint = hintFrame.rectTransform;
            _backpackHint.gameObject.SetActive(false);
        }

        internal void Render(PlayerUiState state)
        {
            RenderVitals(_health, _mana, state);
            RenderNeeds(_needs, state.Needs);
            _map.Render(state.Map, overview: false);
            for (int i = 0; i < _hotbar.Length; i++)
            {
                var entry = i < state.Hotbar.Length ? state.Hotbar[i] : null;
                _hotbar[i].Render(entry, interactable: entry != null);
            }
            for (int i = 0; i < _quick.Length; i++)
            {
                var entry = i < state.QuickItems.Length ? state.QuickItems[i] : null;
                _quickIds[i] = entry?.Id;
                _quick[i].Render(entry, interactable: entry != null);
                _quick[i].Button.SetLitRim(entry != null);
            }
            _emptyQuests.enabled = state.Quests.Length == 0;
            for (int i = 0; i < _questTitles.Length; i++)
            {
                bool visible = i < state.Quests.Length;
                _questRows[i].gameObject.SetActive(visible);
                if (!visible) continue;
                var quest = state.Quests[i];
                _questMarkers[i].text = quest.Tracked ? "◆" : "◇";
                _questMarkers[i].color = quest.Tracked ? _trackedQuest : _untrackedQuest;
                _questTitles[i].text = quest.Title;
                _objectiveMarkers[i].text = quest.Complete ? "✓" : "□";
                _questObjectives[i].text = quest.Objective;
            }
            if (_feedback.text != state.Feedback) _feedback.text = state.Feedback;
            bool showBackpackHint = !state.BackpackWorn && !state.Recovering;
            if (_backpackHint.gameObject.activeSelf != showBackpackHint)
                _backpackHint.gameObject.SetActive(showBackpackHint);
        }

        internal static void RenderVitals(PlayerUiBar health, PlayerUiBar mana, PlayerUiState state)
        {
            health.Render(MeterText(state.Health), state.Health.Fraction);
            mana.Render(MeterText(state.Mana), state.Mana.Fraction);
        }

        private static string MeterText(PlayerUiMeter meter) => $"{meter.Current:N0} / {meter.Maximum:N0}";

        internal static PlayerUiBar[] BuildNeeds(PlayerUiLayout ui, Transform root, float x, float y, float w,
            float h, bool stacked)
        {
            string[] names = { "Hunger", "Thirst", "Sleepiness", "Cold" };
            string[] icons = { "need_hunger", "need_thirst", "need_sleepiness", "need_cold" };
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
                    severity = need.Severity;
                    present = true;
                    break;
                }
                bars[i].Render(present ? $"{severity:P0}" : "—", severity);
            }
        }
    }
}
