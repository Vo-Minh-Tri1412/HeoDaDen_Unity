using System;
using MochiGrove.PlayerMap.Runtime;
using MochiGrove.PlayerMap.Runtime.Knowledge;
using TMPro;
using UnityEngine;
using static MochiGrove.PlayerUI.PlayerUiKnowledgePresentation;

namespace MochiGrove.PlayerUI
{
    internal sealed class PlayerUiKnowledgeFilters
    {
        private readonly TMP_InputField search;
        internal KnowledgeMapFilter Filter { get; } = new();
        internal bool HasTextFocus => search.isFocused;

        internal PlayerUiKnowledgeFilters(PlayerUiLayout ui, RectTransform root, Action changed)
        {
            var frame = ui.Frame(root, "KnowledgeLayers", 26, 69, 343, 787, true);
            frame.Style(PlayerUiFrame.WithAlpha(ui.Panel, 1), ui.Edge, ui.Pink * .6f, 12);
            frame.raycastTarget = true;
            var panel = frame.transform;
            ui.Heading(panel, Copy("layers", "Knowledge layers"), 8, 13, 318);
            var field = ui.Frame(panel, "NpcSearch", 12, 56, 319, 42);
            field.raycastTarget = true;
            var textArea = PlayerUiLayout.Rect(field.transform, "TextArea", 10, 0, 299, 42);
            textArea.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
            var placeholder = ui.Label(textArea, "Placeholder", Copy("npc_search", "Find NPC by name or group"),
                0, 0, 299, 42, 16, tint: ui.Muted);
            var entry = ui.Label(textArea, "Query", "", 0, 0, 299, 42, 16);
            search = field.gameObject.AddComponent<TMP_InputField>();
            search.targetGraphic = field;
            search.textViewport = textArea;
            search.placeholder = placeholder;
            search.textComponent = entry;
            search.lineType = TMP_InputField.LineType.SingleLine;
            search.characterLimit = 80;
            search.onValueChanged.AddListener(query =>
            {
                Filter.Search = query;
                changed();
            });

            ui.Heading(panel, Copy("who", "Affiliation"), 8, 131, 318);
            int i = 0;
            foreach (MapAffiliation affiliation in Enum.GetValues(typeof(MapAffiliation)))
            {
                AddToggle(ui, panel, AffiliationLabel(affiliation), 12 + i % 2 * 160, 169 + i / 2 * 40,
                    AffiliationColor(affiliation), visible => Filter.SetAffiliationVisible(affiliation, visible), changed);
                i++;
            }

            ui.Heading(panel, Copy("sources", "Sources"), 8, 344, 318);
            i = 0;
            foreach (KnowledgeSource source in Enum.GetValues(typeof(KnowledgeSource)))
            {
                AddToggle(ui, panel, SourceLabel(source), 12 + i % 2 * 160, 382 + i / 2 * 40,
                    ui.Cyan, visible => Filter.SetSourceVisible(source, visible), changed);
                i++;
            }

            ui.Heading(panel, Copy("overlays", "Overlays"), 8, 558, 318);
            AddToggle(ui, panel, Copy("traces", "Traces"), 12, 596, ui.Violet,
                visible => Filter.ShowTraces = visible, changed);
            AddToggle(ui, panel, Copy("packets", "Orb packets"), 172, 596, ui.Violet,
                visible => Filter.ShowPackets = visible, changed);
            PlayerUiLayout.Line(panel, 12, 647, 319, ui.Edge);
            ui.Label(panel, "Certainty", Copy("legend",
                "Solid · direct sight\nDashed · schedule or plan\nDotted · estimate or rumour\n? · uncertain"), 12, 661, 319, 110,
                15, TextAnchor.UpperLeft, ui.Muted);
        }

        private static void AddToggle(PlayerUiLayout ui, Transform parent, string title, float x, float y,
            Color tint, Action<bool> set, Action changed)
        {
            bool visible = true;
            var button = ui.Button(parent, title, null, x, y, 153, 34, () =>
            {
                visible = !visible;
                set(visible);
                changed();
            });
            var label = ui.Label(button.transform, "Label", title, 27, 1, 123, 32, 14);
            var dot = PlayerUiGlyph.Create(button.transform, "Swatch", 10, 12, 9, 9,
                PlayerUiGlyph.Shape.Diamond, tint);
            button.onClick.AddListener(Paint);
            Paint();

            void Paint()
            {
                label.color = visible ? ui.TextColor : ui.Muted;
                dot.color = visible ? tint : ui.Faint;
                button.Present(visible, tint, title);
            }
        }
    }
}
