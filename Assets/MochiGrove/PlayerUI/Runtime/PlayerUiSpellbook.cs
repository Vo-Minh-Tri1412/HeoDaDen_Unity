using TMPro;
using System;
using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Localization;
using UnityEngine;
using UnityEngine.UI;

namespace MochiGrove.PlayerUI
{
    internal sealed class PlayerUiSpellbook
    {
        private const int FilterAll = 0;
        private const int FilterUnlocked = 1;
        private const int FilterLocked = 2;

        private readonly PlayerUiLayout _ui;
        private readonly Action<PlayerUiCommand> _command;
        private readonly RectTransform _tree, _links;
        private readonly TextMeshProUGUI _name, _category, _description, _cost, _points, _cooldown, _mana, _area;
        private readonly TextMeshProUGUI[] _effects, _requirements;
        private readonly Image _icon;
        private readonly PlayerUiControl _upgrade, _clear;
        private readonly TextMeshProUGUI _upgradeText;
        private readonly PlayerUiControl[] _filters = new PlayerUiControl[3];
        private readonly TextMeshProUGUI[] _filterTexts = new TextMeshProUGUI[3];
        private readonly PlayerUiSlot[] _hotbar = new PlayerUiSlot[8];
        private readonly List<Node> _nodes = new List<Node>();
        private readonly List<RectTransform> _lines = new List<RectTransform>();
        private PlayerUiState _state;
        private int _filter = FilterAll;
        private string _selection, _dragSkill;
        private int _selectedSlot = -1;

        private sealed class Node
        {
            internal PlayerUiSkill Skill;
            internal PlayerUiControl Button;
            internal RectTransform Rect;
            internal Image Icon;
            internal TextMeshProUGUI Name;
            internal TextMeshProUGUI Rank;
        }

        internal PlayerUiSpellbook(PlayerUiLayout ui, RectTransform root, Action<PlayerUiCommand> command)
        {
            _ui = ui;
            _command = command;
            ui.Heading(root, "SPELLBOOK & ELEMENTS", 48, 111, 460, 22);
            PlayerUiLayout.Image(root, "TitleDivider", 516, 119, 1, 26, ui.Edge);
            ui.Label(root, "Context", GameStrings.Get("hud.spellbook_context"),
                542, 111, 740, 36, 15, tint: ui.Muted);

            var summary = ui.Frame(root, "SpellSummary", 38, 167, 279, 250).transform;
            ui.Heading(summary, "OVERVIEW", 11, 6, 254, 15);
            _cost = ui.Label(summary, "SummaryValues", "", 18, 44, 244, 192, 15, TextAnchor.UpperLeft);

            var filters = ui.Frame(root, "Filters", 38, 432, 279, 352).transform;
            ui.Heading(filters, "FILTER", 11, 6, 254, 15);
            string[] filterNames = { "All Spells", "Unlocked", "Locked" };
            for (int i = 0; i < _filters.Length; i++)
            {
                int index = i;
                _filters[i] = ui.Button(filters, "Filter" + i, null, 13, 46 + 44 * i, 253, 38, () =>
                {
                    _filter = index;
                    _selection = null;
                    if (_state != null) Render(_state);
                });
                ui.Label(_filters[i].transform, "FilterName", filterNames[i], 14, 0, 175, 38, 15);
                _filterTexts[i] = ui.Label(_filters[i].transform, "Count", "", 190, 0, 50, 38, 15, TextAnchor.MiddleRight, ui.Pink);
            }
            ui.Label(filters, "Tip", "Spend Skill Points here to unlock additional abilities.", 16, 200, 246, 120, 14, TextAnchor.UpperLeft, ui.Muted);

            _tree = ui.Frame(root, "SkillTree", 337, 167, 804, 617).rectTransform;
            ui.Heading(_tree, "ELEMENTS & SKILLS", 15, 7, 560, 16);
            _points = ui.Label(_tree, "SkillPoints", "", 609, 6, 178, 33, 15, TextAnchor.MiddleRight);
            PlayerUiLayout.Line(_tree, 17, 41, 770, ui.Faint);
            _links = PlayerUiLayout.Rect(_tree, "DependencyLinks", 0, 0, 804, 617);

            var detail = ui.Frame(root, "SkillDetails", 1162, 167, 478, 617, true).transform;
            ui.Heading(detail, "SPELL DETAILS", 11, 6, 452, 15);
            var icon = ui.Frame(detail, "IconFrame", 23, 44, 90, 88, true);
            _icon = PlayerUiLayout.Image(icon.transform, "Icon", 5, 4, 80, 80, Color.white);
            _name = ui.Label(detail, "SkillName", "", 133, 43, 321, 39, 24, bold: true);
            _category = ui.Label(detail, "SkillCategory", "", 134, 83, 319, 29, 15, tint: ui.Muted);
            PlayerUiLayout.Line(detail, 131, 126, 322, ui.Edge);
            _description = ui.Label(detail, "Description", "", 23, 142, 431, 55, 15, TextAnchor.UpperLeft);
            _cooldown = Fact(detail, "Cooldown", 23);
            _mana = Fact(detail, "MP Cost", 174);
            _area = Fact(detail, "Range", 324);
            _effects = DetailRows(detail, "EFFECTS", 258, 3);
            _requirements = DetailRows(detail, "REQUIREMENTS", 395, 2);
            ui.Heading(detail, "UNLOCK", 21, 507, 430);
            _upgrade = ui.Button(detail, "Upgrade", null, 28, 548, 428, 43, () =>
                command(new PlayerUiCommand(PlayerUiCommandKind.UpgradeSkill, _selection)));
            _upgradeText = ui.Label(_upgrade.transform, "UpgradeLabel", "", 7, 0, 414, 43, 16, TextAnchor.MiddleCenter);

            var tray = ui.Frame(root, "HotbarAssignment", 44, 812, 1587, 100, true, 16).transform;
            ui.Heading(tray, "HOTBAR ( 1 – 8 )", 18, 20, 378, 15);
            ui.Label(tray, "Hint", "Slots 1–7 correspond to the seven core elements.", 47, 47, 348, 31, 14, tint: ui.Muted);
            for (int i = 0; i < _hotbar.Length; i++)
            {
                int slot = i;
                var cell = new PlayerUiSlot(ui, tray, "AssignSlot" + (i + 1), 426 + 122 * i, 14, 82, 72,
                    () => SelectSlot(slot), (i + 1).ToString());
                cell.Button.Drop = () =>
                {
                    if (_dragSkill != null) Assign(slot, _dragSkill);
                };
                _hotbar[i] = cell;
            }
            _clear = ui.Button(tray, "ClearSlot", "Clear", 1440, 34, 123, 32, () =>
            {
                if (_selectedSlot >= 0) command(new PlayerUiCommand(PlayerUiCommandKind.ClearHotbar, slot: _selectedSlot));
            });
        }

        private TextMeshProUGUI Fact(Transform root, string name, float x)
        {
            var box = _ui.Frame(root, name, x, 195, 132, 47, cut: 8).transform;
            _ui.Label(box, "Caption", name, 7, 0, 118, 21, 13, TextAnchor.MiddleCenter, _ui.Muted);
            return _ui.Label(box, "Value", "", 7, 20, 118, 25, 15, TextAnchor.MiddleCenter);
        }

        private TextMeshProUGUI[] DetailRows(Transform parent, string title, int y, int count)
        {
            _ui.Heading(parent, title, 21, y, 433);
            var rows = new TextMeshProUGUI[count];
            for (int i = 0; i < count; i++)
            {
                float rowY = y + 33 + i * 29;
                var row = _ui.Frame(parent, "DetailRow", 23, rowY, 432, 28, cut: 6);
                if (i == 0 && count == 3)
                    row.Style(PlayerUiFrame.WithAlpha(_ui.Violet * .23f, .9f), _ui.Edge, Color.clear, 6);
                rows[i] = _ui.Label(row.transform, "Value", "", 11, 0, 408, 28, 14);
            }
            return rows;
        }

        internal void Render(PlayerUiState state)
        {
            _state = state;
            int total = state.Skills.Length;
            int unlocked = 0;
            var filtered = new List<PlayerUiSkill>();
            foreach (var skill in state.Skills)
            {
                if (!skill.Locked) unlocked++;
                bool matches = _filter switch
                {
                    FilterUnlocked => !skill.Locked,
                    FilterLocked => skill.Locked,
                    _ => true
                };
                if (matches) filtered.Add(skill);
            }

            _cost.text = $"Total Spells: {total}\nUnlocked: {unlocked}\nSkill Points: {state.SkillPoints}\n\n" +
                         "Ice · Fire · Shadow · Earth · Wind · Light · Water\nEvery spell drives systemic world & creature reactions.";
            _points.text = $"Skill Points   ◆  {state.SkillPoints}";

            int[] counts = { total, unlocked, total - unlocked };
            for (int i = 0; i < _filters.Length; i++)
            {
                _filters[i].Present(i == _filter, _ui.Pink, null);
                _filterTexts[i].text = counts[i].ToString();
            }

            PlayerUiSkill selected = null;
            int used = 0;
            const int cols = 3;
            for (int i = 0; i < filtered.Count; i++)
            {
                var node = TakeNode(used++);
                node.Skill = filtered[i];
                int col = i % cols;
                int row = i / cols;
                PlayerUiLayout.Place(node.Rect, 24 + col * 256, 62 + row * 94, 240, 74);
                if (selected == null || node.Skill.Id == _selection) selected = node.Skill;
                node.Button.gameObject.SetActive(true);
                node.Name.text = node.Skill.Name;
                node.Icon.sprite = node.Skill.Icon;
                node.Icon.enabled = node.Skill.Icon != null;
                node.Icon.color = node.Skill.Locked ? new Color(.67f, .62f, .74f) : Color.white;
                node.Rank.text = node.Skill.Locked ? "Locked" : "Unlocked";
            }

            _selection = selected?.Id;
            for (int i = 0; i < _nodes.Count; i++)
            {
                var node = _nodes[i];
                if (i >= used)
                {
                    node.Button.gameObject.SetActive(false);
                    continue;
                }
                var skill = node.Skill;
                node.Button.Present(skill.Id == _selection, skill.Accent, skill.Name + "\n" + skill.Description, skill.Icon);
            }
            DrawLinks(used);
            RenderDetail(selected);
            RenderHotbar();
        }

        private Node TakeNode(int index)
        {
            if (index < _nodes.Count) return _nodes[index];
            var node = new Node();
            node.Button = _ui.Button(_tree, "Skill" + (index + 1), null, 0, 0, 240, 74, () =>
            {
                _selection = node.Skill.Id;
                Render(_state);
            });
            node.Rect = (RectTransform)node.Button.transform;
            node.Button.BeginDrag = () =>
            {
                if (node.Skill.CanAssign) _dragSkill = node.Skill.Id;
            };
            node.Button.EndDrag = () => _dragSkill = null;
            var cell = _ui.Frame(node.Rect, "SkillIconFrame", 4, 4, 66, 66, true, 8);
            node.Icon = PlayerUiLayout.Image(cell.transform, "SkillIcon", 4, 4, 58, 58, Color.white);
            node.Name = _ui.Label(node.Rect, "SkillName", "", 80, 6, 148, 38, 16, bold: true);
            node.Name.enableAutoSizing = true;
            node.Name.fontSizeMin = 12;
            node.Name.fontSizeMax = 16;
            node.Rank = _ui.Label(node.Rect, "SkillLevel", "", 80, 46, 148, 22, 13, tint: _ui.Muted);
            _nodes.Add(node);
            return node;
        }

        private void DrawLinks(int count)
        {
            int used = 0;
            for (int i = 0; i < count; i++)
            {
                var target = _nodes[i];
                foreach (string required in target.Skill.PrerequisiteIds)
                {
                    for (int j = 0; j < count; j++)
                    {
                        var source = _nodes[j];
                        if (source.Skill.Id != required) continue;
                        Vector2 a = source.Rect.anchoredPosition + new Vector2(120, -74);
                        Vector2 b = target.Rect.anchoredPosition + new Vector2(120, 0);
                        float middle = (a.y + b.y) / 2;
                        var tint = target.Skill.Locked ? _ui.Edge : _ui.Pink;
                        Segment(a, new Vector2(a.x, middle), tint, used++);
                        if (!Mathf.Approximately(a.x, b.x))
                            Segment(new Vector2(a.x, middle), new Vector2(b.x, middle), tint, used++);
                        Segment(new Vector2(b.x, middle), b, tint, used++);
                        break;
                    }
                }
            }
            for (int i = used; i < _lines.Count; i++) _lines[i].gameObject.SetActive(false);
        }

        private void Segment(Vector2 a, Vector2 b, Color tint, int index)
        {
            Image line;
            if (index == _lines.Count)
            {
                line = PlayerUiLayout.Image(_links, "Dependency", 0, 0, 2, 2, tint);
                _lines.Add(line.rectTransform);
            }
            else line = _lines[index].GetComponent<Image>();
            line.color = tint;
            float w = Mathf.Max(2, Mathf.Abs(a.x - b.x));
            float h = Mathf.Max(2, Mathf.Abs(a.y - b.y));
            PlayerUiLayout.Place(line.rectTransform, Mathf.Min(a.x, b.x), -Mathf.Max(a.y, b.y), w, h);
            line.gameObject.SetActive(true);
        }

        private void RenderDetail(PlayerUiSkill skill)
        {
            _icon.sprite = skill?.Icon;
            _icon.enabled = _icon.sprite != null;
            _name.text = skill?.Name ?? "No spell selected";
            _category.text = skill == null ? "" : $"{skill.Category}   ·   {(skill.Locked ? "Locked" : "Ready")}";
            _description.text = skill?.Description ?? "";
            _cooldown.text = skill?.Cooldown ?? "—";
            _mana.text = skill?.ManaCost ?? "—";
            _area.text = skill?.Area ?? "—";
            Fill(_effects, skill?.LevelEffects);
            Fill(_requirements, skill?.Prerequisites);
            _upgrade.interactable = skill?.CanUpgrade == true;
            _upgradeText.text = skill == null ? "Unavailable" : skill.CanUpgrade ? $"Unlock ({skill.UpgradeCost} pt)" :
                skill.Locked ? skill.DisabledReason ?? "Locked" : "Unlocked";
            _upgrade.Present(false, _ui.Pink, skill?.DisabledReason);
        }

        private static void Fill(TextMeshProUGUI[] rows, PlayerUiStat[] data)
        {
            for (int i = 0; i < rows.Length; i++)
                rows[i].text = data != null && i < data.Length ? data[i].Name + "    " + data[i].Value : i == 0 ? "—" : "";
        }

        private void RenderHotbar()
        {
            for (int i = 0; i < _hotbar.Length; i++)
            {
                var entry = i < _state.Hotbar.Length ? _state.Hotbar[i] : null;
                _hotbar[i].Render(entry, _selectedSlot == i);
            }
            _clear.interactable = _selectedSlot >= 0 && _selectedSlot < _state.Hotbar.Length && _state.Hotbar[_selectedSlot] != null;
        }

        private void SelectSlot(int slot)
        {
            if (_state == null) return;
            _selectedSlot = slot;
            RenderHotbar();
        }

        internal void Assign(int slot, string dragged = null)
        {
            if (_state == null) return;
            _selectedSlot = slot;
            string id = dragged ?? _selection;
            foreach (var skill in _state.Skills)
            {
                if (skill.Id != id || !skill.CanAssign) continue;
                _command(new PlayerUiCommand(PlayerUiCommandKind.AssignHotbar, id, slot));
                break;
            }
            RenderHotbar();
        }

        internal void CancelDrag() => _dragSkill = null;
    }
}
