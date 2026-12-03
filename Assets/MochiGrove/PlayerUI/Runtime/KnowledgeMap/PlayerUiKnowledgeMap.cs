using System;
using System.Collections.Generic;
using System.Text;
using MochiGrove.PlayerMap.Runtime;
using MochiGrove.PlayerMap.Runtime.Knowledge;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using static MochiGrove.PlayerUI.PlayerUiKnowledgePresentation;

namespace MochiGrove.PlayerUI
{
    /// <summary>Session-scoped extension of PlayerUiWorldMap. Geometry uses the existing pan/zoom transform.</summary>
    internal sealed class PlayerUiKnowledgeMap : IDisposable
    {
        private readonly PlayerUiLayout ui;
        private readonly PlayerKnowledgeMap knowledge;
        private readonly ScoutOrbMap orbs;
        private readonly Func<long, string> timestamp;
        private readonly Func<KnowledgeEntry, string> sourceName;
        private readonly Func<string, PlayerUiOrbLetter> readLetter;
        private readonly Func<string, Vector3, Vector2?> regionPointToUv;
        private readonly Func<string, Rect?> regionBoundsUv;
        private readonly Func<Vector2, Vector2> uvToPixel;
        private const int JournalPageSize = 12;
        private readonly RectTransform controls, panels, viewport, overlay, tooltip;
        private readonly TextMeshProUGUI tooltipText, journalText, packetsEmpty;
        private readonly TextMeshProUGUI pageText;
        private readonly PlayerUiControl previous, next, mode;
        private readonly PlayerUiKnowledgeScroll journal, packets;
        private readonly PlayerUiKnowledgeFilters filters;
        private readonly PlayerUiKnowledgeTimeline timeline;
        private readonly PlayerUiKnowledgeHover hover;
        private readonly PlayerUiOrbLetterPanel letter;
        private readonly List<KnowledgeMapMarker> markers = new();
        private readonly List<KnowledgeRead> entries = new();
        private readonly List<ScoutOrbPacketView> packetViews = new();
        private readonly List<string> packetText = new();
        private readonly List<PlayerUiKnowledgeMark> marks = new();
        private readonly List<PlayerUiKnowledgePacketRow> packetRows = new();
        private readonly StringBuilder journalBuilder = new();
        private Vector2? pointer;
        private int journalPage;
        private string openReportId;
        private bool dirty = true, visible, knowledgeMode = true;

        internal bool KnowledgeMode => knowledgeMode;
        internal bool LetterOpen => letter.IsOpen;
        internal bool BlocksMapShortcuts => filters.HasTextFocus || LetterOpen;

        // This tree is generated once to match the existing procedural PlayerUI screen.
        internal PlayerUiKnowledgeMap(PlayerUiLayout ui, RectTransform mapBody, RectTransform viewport,
            PlayerKnowledgeMap knowledge, ScoutOrbMap orbs, Func<Vector2, Vector2> uvToPixel,
            Func<string, Vector3, Vector2?> regionPointToUv, Func<string, Rect?> regionBoundsUv,
            Func<long, string> timestamp, Func<KnowledgeEntry, string> sourceName = null,
            Func<string, PlayerUiOrbLetter> readLetter = null)
        {
            this.ui = ui;
            this.viewport = viewport;
            this.knowledge = knowledge ?? throw new ArgumentNullException(nameof(knowledge));
            this.orbs = orbs ?? throw new ArgumentNullException(nameof(orbs));
            this.uvToPixel = uvToPixel ?? throw new ArgumentNullException(nameof(uvToPixel));
            this.regionPointToUv = regionPointToUv ?? throw new ArgumentNullException(nameof(regionPointToUv));
            this.regionBoundsUv = regionBoundsUv ?? throw new ArgumentNullException(nameof(regionBoundsUv));
            this.timestamp = timestamp ?? throw new ArgumentNullException(nameof(timestamp));
            this.sourceName = sourceName;
            this.readLetter = readLetter;

            controls = PlayerUiLayout.Rect(mapBody, "PlayerKnowledge", 0, 0, PlayerUiLayout.Width, PlayerUiLayout.Height);
            panels = PlayerUiLayout.Rect(controls, "Panels", 0, 0, PlayerUiLayout.Width, PlayerUiLayout.Height);
            overlay = PlayerUiLayout.Rect(viewport, "KnowledgeOverlay", 0, 0, viewport.rect.width, viewport.rect.height);
            filters = new PlayerUiKnowledgeFilters(ui, panels, Invalidate);
            timeline = new PlayerUiKnowledgeTimeline(ui, panels, Invalidate);
            mode = ui.Button(controls, "KnowledgeMode", Copy("knowledge_mode", "Knowledge layers"), 26, 857, 343, 31,
                () => SetKnowledgeMode(!knowledgeMode));
            var frame = ui.Frame(panels, "KnowledgeJournal", 1310, 68, 348, 788, true);
            frame.Style(PlayerUiFrame.WithAlpha(ui.Panel, 1), ui.Edge, ui.Pink * .6f, 12);
            frame.raycastTarget = true;
            ui.Heading(frame.transform, Copy("journal", "Journal"), 8, 12, 316);
            journal = new PlayerUiKnowledgeScroll(frame.transform, "JournalEntries", 12, 55, 324, 371);
            journalText = ui.Label(journal.Content, "Entries", "", 10, 0, 304, 371, 16, TextAnchor.UpperLeft);
            previous = ui.Button(frame.transform, "PreviousPage", "‹", 12, 435, 46, 34, () => ChangePage(-1));
            next = ui.Button(frame.transform, "NextPage", "›", 290, 435, 46, 34, () => ChangePage(1));
            pageText = ui.Label(frame.transform, "Page", "", 66, 435, 216, 34, 15, TextAnchor.MiddleCenter);
            PlayerUiLayout.Line(frame.transform, 12, 478, 324, ui.Edge);
            ui.Heading(frame.transform, Copy("packets", "Orb packets"), 8, 488, 316);
            packets = new PlayerUiKnowledgeScroll(frame.transform, "OrbPackets", 12, 535, 324, 240);
            packetsEmpty = ui.Label(packets.Content, "Empty", "", 10, 0, 304, 48, 15, tint: ui.Muted);
            letter = new PlayerUiOrbLetterPanel(ui, controls);
            tooltip = ui.Frame(overlay, "KnowledgeTooltip", 0, 0, 344, 130, true).rectTransform;
            tooltipText = ui.Label(tooltip, "Text", "", 14, 8, 316, 114, 16, TextAnchor.UpperLeft);
            hover = viewport.gameObject.AddComponent<PlayerUiKnowledgeHover>();
            hover.Move = PointerMoved;
            hover.Exit = HideHover;
            SetKnowledgeMode(true);
            SetVisible(false);
        }

        internal void SetVisible(bool show)
        {
            bool wasVisible = visible;
            visible = show;
            controls.gameObject.SetActive(show);
            overlay.gameObject.SetActive(show && knowledgeMode);
            if (show)
            {
                dirty |= !wasVisible;
                return;
            }

            CloseLetter();
            HideHover();
        }

        internal bool CloseLetter()
        {
            openReportId = null;
            return letter.Close();
        }

        private void Invalidate() => dirty = true;

        private void SetKnowledgeMode(bool show)
        {
            knowledgeMode = show;
            panels.gameObject.SetActive(show);
            overlay.gameObject.SetActive(show && visible);
            mode.Present(show, ui.Pink, null);
            CloseLetter();
            HideHover();
            Invalidate();
        }

        // Call for a new coherent read or NeedsRefresh. The latter also applies while simulation is paused.
        internal void Render(long tick, int minuteOfDay, IReadOnlyDictionary<string, KnowledgeSightSample> currentSight,
            IReadOnlyList<ScoutOrbPacket> disclosedPackets)
        {
            dirty = false;
            if (!visible || !knowledgeMode) return;
            timeline.Render(minuteOfDay);
            knowledge.CollectWorldMap(tick, filters.Filter, timeline.PreviewMinute, currentSight, markers);
            knowledge.CollectJournal(tick, entries);
            packetViews.Clear();
            packetText.Clear();
            if (disclosedPackets != null)
                foreach (var packet in disclosedPackets)
                    if (orbs.TryProject(packet, tick, filters.Filter, out var view))
                    {
                        packetViews.Add(view);
                        packetText.Add(PacketText(view, timestamp));
                    }

            if (LetterOpen && !packetViews.Exists(view => view.ReportId == openReportId && CanReadLetter(view)))
                CloseLetter();
            RenderJournal();
            RenderPackets();
            LayoutChanged();
            dirty = false;
        }

        internal bool NeedsRefresh => visible && dirty;

        // The base map calls this at the end of LayoutMap, including after drag and zoom.
        internal void LayoutChanged()
        {
            if (!visible || !knowledgeMode) return;
            int index = 0;
            foreach (var marker in markers)
                TakeMark(index++).Present(marker);

            for (int i = 0; i < packetViews.Count; i++)
                if (packetViews[i].Position?.LocalPointMeters != null)
                    TakeMark(index++).Present(packetViews[i], packetText[i]);

            for (; index < marks.Count; index++)
                marks[index].Hide();
            ShowHover();
        }

        private PlayerUiKnowledgeMark TakeMark(int index)
        {
            if (index == marks.Count)
                marks.Add(new PlayerUiKnowledgeMark(ui, overlay, viewport.rect.size, PointAt, RegionAt));
            return marks[index];
        }

        private Vector2? PointAt(string region, Vector3 point)
        {
            if (regionPointToUv(region, point) is not Vector2 uv || !float.IsFinite(uv.x) || !float.IsFinite(uv.y))
                return null;
            var pixel = uvToPixel(uv);
            return float.IsFinite(pixel.x) && float.IsFinite(pixel.y) ? pixel : null;
        }

        private Rect? RegionAt(string region)
        {
            if (regionBoundsUv(region) is not Rect bounds || bounds.width <= 0 || bounds.height <= 0)
                return null;
            var a = uvToPixel(bounds.min);
            var b = uvToPixel(bounds.max);
            if (!float.IsFinite(a.x) || !float.IsFinite(a.y) || !float.IsFinite(b.x) || !float.IsFinite(b.y))
                return null;
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }

        private void PointerMoved(PointerEventData data)
        {
            if (!visible || !knowledgeMode || letter.IsOpen || data.dragging ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(viewport, data.position,
                    data.enterEventCamera, out var local))
            {
                HideHover();
                return;
            }
            pointer = new Vector2(local.x - viewport.rect.xMin, viewport.rect.yMax - local.y);
            ShowHover();
        }

        private void HideHover()
        {
            pointer = null;
            tooltip.gameObject.SetActive(false);
        }

        private void ShowHover()
        {
            if (pointer is not Vector2 position || letter.IsOpen) return;
            string best = null;
            float distance = 15 * 15;
            for (int i = marks.Count - 1; i >= 0; i--)
            {
                float next = marks[i].HitDistance(position);
                if (next >= distance) continue;
                distance = next;
                best = marks[i].Tooltip;
            }

            tooltip.gameObject.SetActive(best != null);
            if (best == null) return;
            tooltip.SetAsLastSibling();
            tooltipText.text = best;
            float height = Mathf.Clamp(tooltipText.preferredHeight + 16, 44, 130);
            float x = Mathf.Clamp(position.x + 19, 0, viewport.rect.width - 344);
            float y = position.y + 23;
            if (y + height > viewport.rect.height) y = Mathf.Max(0, position.y - height - 13);
            PlayerUiLayout.Place(tooltip, x, y, 344, height);
        }

        private void RenderJournal()
        {
            int lastPage = Math.Max(0, (entries.Count - 1) / JournalPageSize);
            journalPage = Math.Min(journalPage, lastPage);
            previous.interactable = journalPage > 0;
            next.interactable = journalPage < lastPage;
            pageText.text = lastPage > 0 ? Copy("journal_page", "Page {0} of {1}", journalPage + 1, lastPage + 1) : "";
            journalBuilder.Clear();
            int start = journalPage * JournalPageSize;
            int end = Math.Min(entries.Count, start + JournalPageSize);
            for (int i = start; i < end; i++)
            {
                var row = entries[i];
                if (journalBuilder.Length > 0) journalBuilder.Append("\n\n");
                journalBuilder.Append(JournalText(row.Entry, knowledge.NameKey(row.Entry), timestamp, sourceName?.Invoke(row.Entry)));
            }
            journal.SetText(journalText, entries.Count == 0 ? Copy("journal_empty", "No knowledge recorded") :
                journalBuilder.ToString());
        }

        private void ChangePage(int offset)
        {
            journalPage += offset;
            RenderJournal();
            journal.Rewind();
        }

        private void RenderPackets()
        {
            bool visibleLayer = filters.Filter.ShowPackets &&
                filters.Filter.Includes(MapAffiliation.Ally, KnowledgeSource.DeliveredReport);
            packetsEmpty.gameObject.SetActive(packetViews.Count == 0);
            packetsEmpty.text = visibleLayer ? Copy("orb_empty", "No orb packets") : Copy("orb_layer_hidden", "Orb packet layer hidden");
            for (int i = 0; i < packetViews.Count; i++)
            {
                if (i == packetRows.Count)
                    packetRows.Add(new PlayerUiKnowledgePacketRow(ui, packets.Content, packets.Width));
                var view = packetViews[i];
                var payload = CanReadLetter(view) ? readLetter?.Invoke(view.ReportId) : null;
                packetRows[i].Show(i, packetText[i], payload == null ? null : () =>
                {
                    HideHover();
                    letter.Show(payload);
                    openReportId = view.ReportId;
                });
            }

            for (int i = packetViews.Count; i < packetRows.Count; i++)
                packetRows[i].Hide();
            packets.SetHeight(packetViews.Count * 62);
        }

        public void Dispose()
        {
            SetVisible(false);
            hover.Move = null;
            hover.Exit = null;
            UnityEngine.Object.Destroy(hover);
            UnityEngine.Object.Destroy(controls.gameObject);
            UnityEngine.Object.Destroy(overlay.gameObject);
        }
    }
}
