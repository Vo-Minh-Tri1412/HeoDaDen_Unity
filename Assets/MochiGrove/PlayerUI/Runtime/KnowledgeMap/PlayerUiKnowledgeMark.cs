using System;
using MochiGrove.PlayerMap.Runtime;
using MochiGrove.PlayerMap.Runtime.Knowledge;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MochiGrove.PlayerUI
{
    internal sealed class PlayerUiKnowledgeMark
    {
        private readonly PlayerUiLayout ui;
        private readonly RectTransform root;
        private readonly PlayerUiKnowledgeStroke ink;
        private readonly Image image;
        private readonly TextMeshProUGUI symbol, question;
        private readonly PlayerUiGlyph heading;
        private readonly Vector2 size;
        private readonly Func<string, Vector3, Vector2?> pointAt;
        private readonly Func<string, Rect?> regionAt;

        internal string Tooltip { get; private set; }

        internal PlayerUiKnowledgeMark(PlayerUiLayout ui, RectTransform parent, Vector2 size,
            Func<string, Vector3, Vector2?> pointAt, Func<string, Rect?> regionAt)
        {
            this.ui = ui;
            this.size = size;
            this.pointAt = pointAt;
            this.regionAt = regionAt;
            root = PlayerUiLayout.Rect(parent, "KnowledgeMark", 0, 0, size.x, size.y);
            ink = root.gameObject.AddComponent<PlayerUiKnowledgeStroke>();
            ink.raycastTarget = false;
            image = PlayerUiLayout.Image(root, "Icon", 0, 0, 21, 21, Color.white);
            symbol = ui.Label(root, "Symbol", "", 0, 0, 26, 28, 18, TextAnchor.MiddleCenter, bold: true);
            question = ui.Label(root, "Uncertain", "?", 0, 0, 18, 22, 16, TextAnchor.MiddleCenter, bold: true);
            heading = PlayerUiGlyph.Create(root, "Heading", 0, 0, 10, 17, PlayerUiGlyph.Shape.Arrow, ui.TextColor);
        }

        internal void Present(in KnowledgeMapMarker marker)
        {
            root.gameObject.SetActive(true);
            ink.Clear();
            var area = marker.Area;
            var tint = PlayerUiFrame.WithAlpha(PlayerUiKnowledgePresentation.AffiliationColor(marker.Affiliation),
                PlayerUiKnowledgePresentation.Opacity(marker));
            Vector2? anchor;
            if (area.LocalPointMeters is Vector3 local)
            {
                anchor = pointAt(area.RegionId, local);
                if (anchor.HasValue) AddArea(marker, anchor.Value, local);
            }
            else
            {
                anchor = AddRegion(area.RegionId);
            }

            if (marker.Route != null)
            {
                ink.SetRoute(marker.Route.Points, point => pointAt(area.RegionId, point));
                // A disclosed route may have geometry even when no point is disclosed.
                if (!anchor.HasValue)
                    foreach (var point in marker.Route.Points)
                    {
                        anchor = pointAt(area.RegionId, point);
                        if (anchor.HasValue) break;
                    }
            }

            // A region-only result may hide the subject's exact type and position.
            string iconId = marker.Source == KnowledgeSource.Rumour ? null : marker.IconId;
            ApplyIcon(anchor, iconId, PlayerUiKnowledgePresentation.IconSymbol(marker.Icon), tint, marker.QuestionMark);
            PaintHeading(marker, anchor, tint);
            ink.Present(tint, marker.LineStyle);
            Tooltip = PlayerUiKnowledgePresentation.MarkerTooltip(marker);
        }

        internal void Present(in ScoutOrbPacketView packet, string text)
        {
            root.gameObject.SetActive(true);
            ink.Clear();
            var area = packet.Position;
            var anchor = area?.LocalPointMeters is Vector3 point ? pointAt(area.Value.RegionId, point) : null;
            string glyph = packet.Status switch
            {
                ScoutOrbPacketStatus.InTransit => "●",
                ScoutOrbPacketStatus.Delivered => "✓",
                _ => "×"
            };
            var tint = PlayerUiKnowledgePresentation.AffiliationColor(packet.Affiliation);
            ApplyIcon(anchor, null, glyph, tint, false);
            heading.enabled = false;
            var line = packet.Status == ScoutOrbPacketStatus.Lost ? MapLineStyle.Dotted : MapLineStyle.Solid;
            ink.Present(tint, line);
            Tooltip = text;
        }

        internal float HitDistance(Vector2 cursor) =>
            root.gameObject.activeSelf ? ink.HitDistance(cursor) : float.PositiveInfinity;

        internal void Hide() => root.gameObject.SetActive(false);

        private void ApplyIcon(Vector2? anchor, string iconId, string glyph, Color tint, bool uncertain)
        {
            if (anchor.HasValue) ink.SetPoint(anchor.Value);
            bool visible = anchor is Vector2 p && p.x > -20 && p.y > -20 &&
                p.x < size.x + 20 && p.y < size.y + 20;
            var sprite = visible && !string.IsNullOrWhiteSpace(iconId) ? ui.Icon(iconId) : null;
            image.enabled = visible && sprite != null;
            symbol.enabled = visible && sprite == null;
            question.enabled = visible && uncertain;
            if (!visible) return;

            var pixel = anchor.Value;
            image.sprite = sprite;
            image.color = tint;
            symbol.text = glyph;
            symbol.color = question.color = tint;
            PlayerUiLayout.Place(image.rectTransform, pixel.x - 10.5f, pixel.y - 10.5f, 21, 21);
            PlayerUiLayout.Place(symbol.rectTransform, pixel.x - 13, pixel.y - 14, 26, 28);
            PlayerUiLayout.Place(question.rectTransform, pixel.x + 11, pixel.y - 20, 18, 22);
        }

        private void AddArea(in KnowledgeMapMarker marker, Vector2 origin, Vector3 local)
        {
            if (marker.FanDegrees is float fan && marker.Area.HeadingDegrees is float direction &&
                marker.RangeMeters is float range && AddArc(marker.Area.RegionId, local, range, direction - fan / 2, fan, origin))
                return;
            if (marker.Area.RadiusMeters > 0)
                AddArc(marker.Area.RegionId, local, marker.Area.RadiusMeters, 0, 360, origin);
        }

        private bool AddArc(string region, Vector3 local, float radius, float start, float sweep, Vector2? origin)
        {
            const int steps = 24;
            bool sector = origin.HasValue && sweep < 360;
            if (sector) ink.AddOutline(origin.Value);
            for (int i = 0; i <= steps; i++)
            {
                float theta = (start + sweep * i / steps) * Mathf.Deg2Rad;
                var offset = new Vector3(Mathf.Sin(theta), 0, Mathf.Cos(theta)) * radius;
                var pixel = pointAt(region, local + offset);
                // Missing coordinate mapping cannot be used to connect opposite sides of an undisclosed gap.
                if (!pixel.HasValue) { ink.Clear(); return false; }
                ink.AddOutline(pixel.Value);
            }

            if (origin.HasValue)
            {
                if (sector) ink.AddOutline(origin.Value);
                ink.SetFill(origin.Value);
            }
            return true;
        }
        private Vector2? AddRegion(string region)
        {
            if (regionAt(region) is not Rect rect) return null;
            var topRight = new Vector2(rect.xMax, rect.yMin);
            var bottomLeft = new Vector2(rect.xMin, rect.yMax);
            ink.AddOutline(rect.min);
            ink.AddOutline(topRight);
            ink.AddOutline(rect.max);
            ink.AddOutline(bottomLeft);
            ink.AddOutline(rect.min);
            ink.SetFill(rect.center);
            return rect.center;
        }

        private void PaintHeading(in KnowledgeMapMarker marker, Vector2? anchor, Color tint)
        {
            heading.enabled = false;
            if (!anchor.HasValue || !marker.ArrivalTicksRemaining.HasValue ||
                marker.Area.HeadingDegrees is not float degrees || marker.Area.LocalPointMeters is not Vector3 local)
                return;
            float angle = degrees * Mathf.Deg2Rad;
            var step = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
            var projected = pointAt(marker.Area.RegionId, local + step);
            if (!projected.HasValue) return;
            var direction = (projected.Value - anchor.Value).normalized;
            if (direction == Vector2.zero) return;
            var tip = anchor.Value + 24 * direction;
            PlayerUiLayout.Place(heading.rectTransform, tip.x - 5, tip.y - 8.5f, 10, 17);
            heading.rectTransform.pivot = new Vector2(.5f, .5f);
            heading.rectTransform.localEulerAngles = new Vector3(0, 0,
                Mathf.Atan2(-direction.x, -direction.y) * Mathf.Rad2Deg);
            heading.color = tint;
            heading.enabled = true;
        }

    }
}
