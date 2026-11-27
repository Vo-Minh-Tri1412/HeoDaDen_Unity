using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MochiGrove.PlayerUI
{
    internal sealed class PlayerUiSpellbook
    {
        private readonly PlayerUiLayout _ui;
        private readonly Action<PlayerUiCommand> _command;
        private readonly RectTransform _tree, _links;
        private readonly Text _name, _category, _description, _summary, _points, _treeTitle, _cost, _cooldown, _mana, _area, _pageText;
        private readonly Text[] _effects, _requirements;
        private readonly Image _icon, _portrait;
        private readonly PlayerUiBar _experience;
        private readonly PlayerUiControl _upgrade, _clear, _previousPage, _nextPage;
        private readonly PlayerUiControl[] _tabs = new PlayerUiControl[5];
        private readonly PlayerUiControl[] _filters = new PlayerUiControl[5];
        private readonly Text[] _filterTexts = new Text[5];
        private readonly PlayerUiSlot[] _hotbar = new PlayerUiSlot[8];
        private readonly List<Node> _nodes = new List<Node>();
        private readonly List<RectTransform> _lines = new List<RectTransform>();
        private PlayerUiState _state;
        private PlayerUiSkillSchool _school;
        private string _selection, _dragSkill;
        private int _selectedSlot = -1;
        private int _page;
        private bool _hasSchool;

        private static readonly string[] Schools = { "Earth", "Light", "Shadow", "Utility", "Survival" };
        private static readonly string[] Glyphs = { "▲", "☼", "☾", "✣", "❧" };
        private static readonly Color32[] SchoolColors =
        {
            new Color32(255, 142, 222, 255), new Color32(255, 220, 135, 255),
            new Color32(231, 151, 255, 255), new Color32(118, 230, 250, 255),
            new Color32(157, 226, 126, 255)
        };

        private sealed class Node
        {
            internal PlayerUiSkill Skill;
            internal PlayerUiControl Button;
            internal RectTransform Rect;
            internal Image Icon;
            internal Text Name;
            internal Text Rank;
        }

        internal PlayerUiSpellbook(PlayerUiLayout ui, RectTransform root, Action<PlayerUiCommand> command)
        {
            _ui = ui;
            _command = command;
            ui.Heading(root, "S K I L L S   &   S P E L L B O O K", 48, 111, 395, 23);
            PlayerUiLayout.Image(root, "TitleDivider", 429, 119, 1, 26, ui.Edge);
            ui.Label(root, "Context", "Learn abilities and assign them to the hotbar.", 458, 111, 614, 36, 15, tint: ui.Muted);

            var profile = ui.Frame(root, "Character", 38, 167, 279, 344).transform;
            ui.Heading(profile, "C H A R A C T E R", 11, 3, 254, 15);
            _portrait = PlayerUiLayout.Image(profile, "Portrait", 8, 36, 116, 115, Color.white);
            _summary = ui.Label(profile, "CharacterSummary", "", 138, 39, 131, 72, 17, TextAnchor.MiddleLeft);
            _experience = new PlayerUiBar(ui, profile, "XP", "status_unlock", "◇", 122, 97, 145, 40, ui.Pink, false);
            PlayerUiLayout.Line(profile, 10, 155, 255, ui.Edge);
            ui.Heading(profile, "S K I L L   S U M M A R Y", 11, 164, 254, 15);
            _cost = ui.Label(profile, "SummaryValues", "", 22, 195, 245, 134, 16, TextAnchor.UpperLeft);

            var filters = ui.Frame(root, "Filters", 38, 525, 279, 259).transform;
            ui.Heading(filters, "F I L T E R S", 11, 4, 254, 15);
            for (int i = 0; i < Schools.Length; i++)
            {
                int school = i;
                _tabs[i] = ui.Button(root, Schools[i] + "Tab", null, 340 + i * 154,
                    170, 166, 37, () => SelectSchool(school), true);
                ui.Label(_tabs[i].transform, "SchoolGlyph", Glyphs[i], 24, 0, 34, 37, 24, TextAnchor.MiddleCenter, SchoolColors[i]);
                ui.Label(_tabs[i].transform, "SchoolName", Schools[i], 62, 0, 83, 37, 15);
                _filters[i] = ui.Button(filters, Schools[i] + "Filter", null, 13, 42 + 41 * i, 253, 36, () => SelectSchool(school));
                ui.Label(_filters[i].transform, "SchoolGlyph", Glyphs[i], 12, 0, 35, 36, 25, TextAnchor.MiddleCenter, SchoolColors[i]);
                ui.Label(_filters[i].transform, "SchoolName", Schools[i], 52, 0, 113, 36, 16);
                _filterTexts[i] = ui.Label(_filters[i].transform, "Count", "", 173, 0, 64, 36, 15, TextAnchor.MiddleRight, SchoolColors[i]);
            }

            _tree = ui.Frame(root, "SkillTree", 337, 219, 804, 565).rectTransform;
            _treeTitle = ui.Label(_tree, "Title", "", 33, 6, 600, 33, 16);
            ui.Heading(_tree, "", 15, 7, 24);
            _points = ui.Label(_tree, "SkillPoints", "", 609, 6, 178, 33, 15, TextAnchor.MiddleRight);
            PlayerUiLayout.Line(_tree, 17, 41, 770, ui.Faint);
            _links = PlayerUiLayout.Rect(_tree, "DependencyLinks", 0, 0, 804, 565);
            string[] tiers = { "I", "II", "III", "IV", "V" };
            for (int i = 0; i < tiers.Length; i++)
            {
                float y = 69 + i * 102;
                var diamond = PlayerUiGlyph.Create(_tree, "Tier" + tiers[i], 20, y, 48, 40,
                    PlayerUiGlyph.Shape.Diamond, PlayerUiFrame.WithAlpha(ui.Violet, .57f));
                ui.Label(diamond.transform, "TierNumber", tiers[i], 0, 0, 48, 40, 16, TextAnchor.MiddleCenter, bold: true);
                PlayerUiLayout.Line(_tree, 69, y + 20, 62, ui.Faint);
            }
            _previousPage = ui.Button(_tree, "PreviousPage", "‹", 14, 526, 27, 24, () => Page(-1));
            _nextPage = ui.Button(_tree, "NextPage", "›", 88, 526, 27, 24, () => Page(1));
            _pageText = ui.Label(_tree, "Page", "", 42, 526, 45, 24, 13, TextAnchor.MiddleCenter);

            var detail = ui.Frame(root, "SkillDetails", 1162, 170, 478, 613, true).transform;
            ui.Heading(detail, "S K I L L   D E T A I L S", 11, 3, 452, 15);
            var icon = ui.Frame(detail, "IconFrame", 23, 40, 90, 88, true);
            _icon = PlayerUiLayout.Image(icon.transform, "Icon", 5, 4, 80, 80, Color.white);
            _name = ui.Label(detail, "SkillName", "", 133, 39, 321, 39, 24, bold: true);
            _category = ui.Label(detail, "SkillCategory", "", 134, 79, 319, 29, 15, tint: ui.Muted);
            PlayerUiLayout.Line(detail, 131, 122, 322, ui.Edge);
            _description = ui.Label(detail, "Description", "", 23, 138, 431, 55, 15, TextAnchor.UpperLeft);
            _cooldown = Fact(detail, "Cooldown", 23);
            _mana = Fact(detail, "MP Cost", 174);
            _area = Fact(detail, "Area", 324);
            _effects = DetailRows(detail, "L E V E L - U P   E F F E C T S", 254, 3);
            _requirements = DetailRows(detail, "P R E R E Q U I S I T E S", 391, 2);
            ui.Heading(detail, "U P G R A D E", 21, 503, 430);
            _upgrade = ui.Button(detail, "Upgrade", null, 28, 544, 428, 43, () =>
                command(new PlayerUiCommand(PlayerUiCommandKind.UpgradeSkill, _selection)));
            _upgradeText = ui.Label(_upgrade.transform, "UpgradeLabel", "", 7, 0, 414, 43, 16,
                TextAnchor.MiddleCenter);

            var tray = ui.Frame(root, "HotbarAssignment", 44, 812, 1587, 100, true, 16).transform;
            ui.Heading(tray, "H O T B A R   A S S I G N M E N T   ( 1 – 8 )", 18, 20, 378, 15);
            ui.Label(tray, "Hint", "Drag a skill here or select a skill and press 1–8.", 47, 47, 348, 31, 14, tint: ui.Muted);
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
            _clear = ui.Button(tray, "ClearSlot", "Clear Slot", 1440, 34, 123, 32, () =>
            {
                if (_selectedSlot >= 0) command(new PlayerUiCommand(PlayerUiCommandKind.ClearHotbar, slot: _selectedSlot));
            });
        }

        private readonly Text _upgradeText;

        private Text Fact(Transform root, string name, float x)
        {
            var box = _ui.Frame(root, name, x, 191, 132, 47, cut: 8).transform;
            _ui.Label(box, "Caption", name, 7, 3, 118, 17, 13, TextAnchor.MiddleCenter, _ui.Muted);
            return _ui.Label(box, "Value", "", 7, 18, 118, 25, 15, TextAnchor.MiddleCenter);
        }

        private Text[] DetailRows(Transform parent, string title, int y, int count)
        {
            _ui.Heading(parent, title, 21, y, 433);
            var rows = new Text[count];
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

        private void SelectSchool(int value)
        {
            _school = (PlayerUiSkillSchool)value;
            _hasSchool = true;
            _selection = null;
            _page = 0;
            if (_state != null) Render(_state);
        }

        private void Page(int delta)
        {
            _page += delta;
            _selection = null;
            Render(_state);
        }

        internal void Render(PlayerUiState state)
        {
            _state = state;
            if (!_hasSchool && state.Skills.Length > 0)
            {
                _school = state.Skills[0].School;
                _hasSchool = true;
            }

            _portrait.sprite = state.Portrait;
            _portrait.enabled = state.Portrait != null;
            _summary.text = string.Join("\n", state.CharacterName ?? "Character", state.CharacterLevel, state.CharacterClass).TrimEnd();
            _experience.SetVisible(!string.IsNullOrEmpty(state.CharacterLevel));
            _experience.Render($"{state.Experience:P0}", state.Experience);
            int learned = 0;
            int[] totals = new int[Schools.Length];
            int[] unlocked = new int[Schools.Length];
            var filtered = new List<PlayerUiSkill>();
            foreach (var skill in state.Skills)
            {
                int school = (int)skill.School;
                totals[school]++;
                if (!skill.Locked)
                {
                    unlocked[school]++;
                    learned++;
                }
                if (skill.School == _school) filtered.Add(skill);
            }
            _cost.text = $"Learned skills    {learned} / {state.Skills.Length}\n\nSkill points       {state.SkillPoints}";
            for (int i = 0; i < Schools.Length; i++)
            {
                bool picked = i == (int)_school;
                _tabs[i].Present(picked, _ui.Pink, null);
                _filters[i].Present(picked, _ui.Pink, null);
                _filterTexts[i].text = $"{unlocked[i]} / {totals[i]}";
            }
            _treeTitle.text = Schools[(int)_school].ToUpperInvariant() + "   S K I L L   T R E E";
            _points.text = $"Skill Points    ◆  {state.SkillPoints}";
            var tiers = new List<PlayerUiSkill>[5];
            for (int i = 0; i < tiers.Length; i++) tiers[i] = new List<PlayerUiSkill>();
            foreach (var skill in filtered) tiers[Mathf.Clamp(skill.Tier, 0, 4)].Add(skill);
            int pages = 1;
            foreach (var tier in tiers) pages = Mathf.Max(pages, Mathf.CeilToInt(tier.Count / 3f));
            _page = Mathf.Clamp(_page, 0, pages - 1);
            _pageText.text = pages > 1 ? $"{_page + 1}/{pages}" : "";
            _previousPage.gameObject.SetActive(_page > 0);
            _nextPage.gameObject.SetActive(_page + 1 < pages);

            PlayerUiSkill selected = null;
            int used = 0;
            for (int row = 0; row < tiers.Length; row++)
            {
                int start = _page * 3;
                int cols = Mathf.Min(3, tiers[row].Count - start);
                for (int col = 0; col < cols; col++)
                {
                    var node = TakeNode(used++);
                    node.Skill = tiers[row][start + col];
                    PlayerUiLayout.Place(node.Rect, 142 + (3 - cols) * 104 + 208 * col, 63 + row * 102, 196, 66);
                    if (selected == null || node.Skill.Id == _selection) selected = node.Skill;
                    node.Button.gameObject.SetActive(true);
                    node.Name.text = node.Skill.Name;
                    node.Icon.sprite = node.Skill.Icon;
                    node.Icon.enabled = node.Skill.Icon != null;
                    node.Icon.color = node.Skill.Locked ? new Color(.67f, .62f, .74f) : Color.white;
                    node.Rank.text = node.Skill.Locked ? "Locked" : $"Lv. {node.Skill.Level}/{node.Skill.MaxLevel}";
                }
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
            node.Button = _ui.Button(_tree, "Skill" + (index + 1), null, 0, 0, 196, 66, () =>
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
            var cell = _ui.Frame(node.Rect, "SkillIconFrame", 3, 3, 61, 60, true, 8);
            node.Icon = PlayerUiLayout.Image(cell.transform, "SkillIcon", 3, 3, 55, 54, Color.white);
            node.Name = _ui.Label(node.Rect, "SkillName", "", 74, 5, 113, 37, 15, bold: true);
            node.Name.resizeTextForBestFit = true;
            node.Name.resizeTextMinSize = 12;
            node.Name.resizeTextMaxSize = 15;
            node.Rank = _ui.Label(node.Rect, "SkillLevel", "", 74, 43, 113, 19, 13, tint: _ui.Muted);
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
                        Vector2 a = source.Rect.anchoredPosition + new Vector2(98, -66);
                        Vector2 b = target.Rect.anchoredPosition + new Vector2(98, 0);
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
            _name.text = skill?.Name ?? "No skills in this school";
            _category.text = skill == null ? "" : $"{skill.School}   ·   {skill.Category}   ·   Lv. {skill.Level} / {skill.MaxLevel}";
            _description.text = skill?.Description ?? "";
            _cooldown.text = skill?.Cooldown ?? "—";
            _mana.text = skill?.ManaCost ?? "—";
            _area.text = skill?.Area ?? "—";
            Fill(_effects, skill?.LevelEffects);
            Fill(_requirements, skill?.Prerequisites);
            _upgrade.interactable = skill?.CanUpgrade == true;
            _upgradeText.text = skill == null ? "Unavailable" : skill.CanUpgrade ? $"Unlock ({skill.UpgradeCost} SP)" :
                skill.Locked ? skill.DisabledReason ?? "Locked" : "Learned";
            _upgrade.Present(false, _ui.Pink, skill?.DisabledReason);
        }

        private static void Fill(Text[] rows, PlayerUiStat[] data)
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
