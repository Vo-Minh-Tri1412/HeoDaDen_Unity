using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MochiGrove.PlayerUI
{
    internal sealed class PlayerUiItemDetails
    {
        private readonly PlayerUiLayout _ui;
        private readonly Image _icon;
        private readonly TextMeshProUGUI _title, _category, _description;
        private readonly TextMeshProUGUI[] _names = new TextMeshProUGUI[5];
        private readonly TextMeshProUGUI[] _values = new TextMeshProUGUI[5];
        private readonly TextMeshProUGUI[] _deltas = new TextMeshProUGUI[5];

        internal PlayerUiItemDetails(PlayerUiLayout ui, Transform parent, string name, float x, float y, float w, float h)
        {
            _ui = ui;
            var root = ui.Frame(parent, name, x, y, w, h, true).transform;
            float size = h > 285 ? 78 : 54;
            var iconFrame = ui.Frame(root, "IconFrame", 13, 11, size, size, true, 8);
            _icon = PlayerUiLayout.Image(iconFrame.transform, "Icon", 3, 3, size - 6, size - 6, Color.white);
            _title = ui.Label(root, "Title", "", size + 28, 10, w - size - 41, 38, 19, bold: true);
            _title.enableAutoSizing = true;
            _title.fontSizeMin = 14;
            _title.fontSizeMax = 19;
            _category = ui.Label(root, "Category", "", size + 28, 48, w - size - 41, 24, 14, tint: ui.Muted);
            float rowTop = size + 22;
            for (int i = 0; i < _names.Length; i++)
            {
                float row = rowTop + 23 * i;
                PlayerUiLayout.Line(root, 14, row, w - 28, ui.Faint);
                _names[i] = ui.Label(root, "Stat", "", 20, row + 1, w - 177, 21, 15);
                _values[i] = ui.Label(root, "Value", "", w - 160, row + 1, 67, 21, 15, TextAnchor.MiddleRight);
                _deltas[i] = ui.Label(root, "Delta", "", w - 86, row + 1, 66, 21, 15, TextAnchor.MiddleRight);
            }
            _description = ui.Label(root, "Description", "", 18, rowTop + 120, w - 36,
                Mathf.Max(25, h - rowTop - 145), 14, TextAnchor.UpperLeft, ui.Muted);
        }

        internal void Render(PlayerUiEntry entry, string empty, PlayerUiStat[] preview = null)
        {
            _icon.sprite = entry?.Icon;
            _icon.enabled = _icon.sprite != null;
            _title.text = entry?.Name ?? empty;
            _category.text = entry?.Category ?? "";
            _description.text = entry?.Description ?? "";
            var stats = preview ?? entry?.Stats;
            for (int i = 0; i < _names.Length; i++)
            {
                var stat = stats != null && i < stats.Length ? stats[i] : default;
                _names[i].text = stat.Name ?? "";
                _values[i].text = stat.Value ?? "";
                _deltas[i].text = stat.Delta ?? "";
                _deltas[i].color = stat.DeltaDirection > 0 ? new Color32(128, 242, 147, 255) :
                    stat.DeltaDirection < 0 ? new Color32(255, 111, 135, 255) : _ui.Muted;
            }
        }
    }
}
