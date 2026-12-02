using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MochiGrove.PlayerUI
{
    internal sealed class PlayerUiMinimap
    {
        private readonly RawImage _texture;
        private readonly RectTransform _player;
        private readonly RectTransform _extent;
        private readonly RectTransform _waypoint;
        private readonly RectTransform _crop;
        private readonly Color _poiTint;
        private readonly List<Image> _markers = new();
        private readonly PlayerUiLayout _ui;
        private readonly float _size;
        private readonly bool _round;

        internal PlayerUiMinimap(PlayerUiLayout ui, Transform parent, float x, float y, float size,
            bool round, Action open = null)
        {
            _ui = ui;
            _size = size;
            _round = round;
            var root = PlayerUiLayout.Rect(parent, "Minimap", x, y, size, size);
            var crop = PlayerUiLayout.Rect(root, "Crop", size * .06f, size * .06f, size * .88f, size * .88f);
            if (round)
            {
                var circle = PlayerUiGlyph.Create(crop, "Disc", 0, 0, size * .88f, size * .88f,
                    PlayerUiGlyph.Shape.Disc, ui.Cell);
                if (!circle.TryGetComponent<CanvasRenderer>(out _)) circle.gameObject.AddComponent<CanvasRenderer>();
                var mask = circle.gameObject.AddComponent<Mask>();
                circle.raycastTarget = false;
                mask.showMaskGraphic = true;
                crop = circle.rectTransform;
            }
            _crop = crop;
            _poiTint = ui.Pink;
            _texture = PlayerUiLayout.Raw(crop, "Terrain", 0, 0, size * .88f, size * .88f);
            _texture.material = ui.MinimapMaterial;
            if (round)
            {
                PlayerUiGlyph.Create(root, "Rim", 0, 0, size, size, PlayerUiGlyph.Shape.Ring,
                    Color.Lerp(ui.Pink, ui.TextColor, .61f));
                foreach (Vector2 p in new[] { new Vector2(.50f, .04f), new Vector2(.04f, .50f),
                             new Vector2(.96f, .50f), new Vector2(.50f, .96f) })
                    PlayerUiGlyph.Create(root, "Finial", size * p.x - 8, size * p.y - 8, 16, 16,
                        PlayerUiGlyph.Shape.Diamond, ui.TextColor);
                ui.Label(root, "North", "N", 0, 14, size, 26, 17, TextAnchor.MiddleCenter, bold: true);
            }
            else
            {
                var frame = ui.Frame(root, "ViewExtent", 0, 0, 1, 1, true, 0);
                frame.Style(new Color32(255, 79, 191, 15), Color.Lerp(ui.Pink, Color.white, .37f), ui.Pink, 0);
                _extent = frame.rectTransform;
            }
            _player = MapGlyph(ui, root, "Player", "map_player", size * .09f, size * .10f, PlayerUiGlyph.Shape.Arrow, ui.TextColor);
            _player.pivot = new Vector2(.5f, .5f);
            _waypoint = MapGlyph(ui, root, "Waypoint", "map_waypoint", 12, 16, PlayerUiGlyph.Shape.Diamond, ui.Pink);
            _waypoint.pivot = new Vector2(.5f, .5f);
            if (open == null) return;
            var hit = ui.Button(root, "OpenWorldMap", null, 0, 0, size, size, open);
            hit.UseTransparentFrame(root);
        }

        internal void Render(PlayerUiMap map, bool overview, Rect? visibleUv = null)
        {
            _texture.texture = map?.MinimapTexture ?? map?.Texture;
            _texture.enabled = _texture.texture != null;
            _player.gameObject.SetActive(map?.HasPlayerPosition == true);
            Vector2 position = map?.PlayerPosition ?? new Vector2(.5f, .5f);
            if (overview)
            {
                _texture.uvRect = new Rect(0, 0, 1, 1);
                _player.anchoredPosition = Point(position);
                if (_extent != null)
                {
                    _extent.gameObject.SetActive(visibleUv.HasValue && _texture.enabled);
                    if (visibleUv.HasValue)
                    {
                        Rect bounds = visibleUv.Value;
                        Vector2 topLeft = Point(new Vector2(bounds.xMin, bounds.yMax));
                        Vector2 bottomRight = Point(new Vector2(bounds.xMax, bounds.yMin));
                        PlayerUiLayout.Place(_extent, topLeft.x, -topLeft.y,
                            bottomRight.x - topLeft.x, topLeft.y - bottomRight.y);
                    }
                }
            }
            else
            {
                const float span = .23f;
                var focus = new Vector2(Mathf.Clamp(position.x, span / 2, 1 - span / 2),
                    Mathf.Clamp(position.y, span / 2, 1 - span / 2));
                _texture.uvRect = new Rect(focus.x - span / 2, focus.y - span / 2, span, span);
                var offset = Vector2.ClampMagnitude((position - focus) / span, .43f) * (_size * .88f);
                _player.anchoredPosition = new Vector2(_size / 2, -_size / 2) + offset;
            }
            _player.localEulerAngles = new Vector3(0, 0, -(map?.PlayerHeading ?? 0));
            RenderMarkers(map, overview);
            var waypoint = map?.Waypoint;
            _waypoint.gameObject.SetActive(false);
            if (waypoint.HasValue && _texture.enabled && _texture.uvRect.Contains(waypoint.Value))
            {
                var local = Rect.PointToNormalized(_texture.uvRect, waypoint.Value);
                if (!_round || (local - new Vector2(.5f, .5f)).sqrMagnitude <= .22f)
                {
                    _waypoint.anchoredPosition = Point(local);
                    _waypoint.gameObject.SetActive(true);
                }
            }
        }

        private void RenderMarkers(PlayerUiMap map, bool overview)
        {
            int count = 0;
            if (_texture.enabled && !overview)
            {
                var crop = _texture.uvRect;
                foreach (var marker in map.Markers)
                {
                    if (marker.Category != PlayerUiMapCategory.Settlement && marker.Category != PlayerUiMapCategory.Landmark) continue;
                    if (!crop.Contains(marker.Position)) continue;
                    var p = Rect.PointToNormalized(crop, marker.Position);
                    if ((p - new Vector2(.5f, .5f)).sqrMagnitude > .22f) continue;
                    if (count == _markers.Count)
                        _markers.Add(PlayerUiLayout.Image(_crop, "MapPoint", 0, 0, 16, 16, _poiTint));
                    var entry = _markers[count++];
                    entry.sprite = marker.Icon ?? _ui.Icon("map_waypoint") ?? _ui.WhiteSprite;
                    Color tint = marker.Observation ? _ui.Cyan : _poiTint;
                    entry.color = PlayerUiFrame.WithAlpha(tint, marker.Observation ? marker.Opacity : 1);
                    float width = _size * .88f;
                    PlayerUiLayout.Place(entry.rectTransform, p.x * width - 8, (1 - p.y) * width - 8, 16, 16);
                    entry.gameObject.SetActive(true);
                }
            }
            for (int i = count; i < _markers.Count; i++) _markers[i].gameObject.SetActive(false);
        }

        internal static RectTransform MapGlyph(PlayerUiLayout ui, Transform parent, string name, string key,
            float width, float height, PlayerUiGlyph.Shape fallback, Color tint)
        {
            var sprite = ui.Icon(key);
            if (!sprite) return PlayerUiGlyph.Create(parent, name, 0, 0, width, height, fallback, tint).rectTransform;
            var image = PlayerUiLayout.Image(parent, name, 0, 0, width, height, tint);
            image.sprite = sprite;
            return image.rectTransform;
        }

        private Vector2 Point(Vector2 p) => new Vector2(_size * (.06f + p.x * .88f),
            -_size * (.06f + (1 - p.y) * .88f));
    }
}
