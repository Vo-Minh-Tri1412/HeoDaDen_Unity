using TMPro;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MochiGrove.PlayerUI
{
    internal sealed class PlayerUiWorldMap
    {
        private const float MapSize = 808;
        private static readonly string[] FilterNames =
        {
            "Settlements", "Landmarks", "Rivers & Water", "Regions", "Routes (Discovered)", "Undiscovered POI"
        };
        private readonly PlayerUiLayout _ui;
        internal PlayerUiKnowledgeMap Knowledge { get; private set; }
        private readonly RectTransform _root;
        private readonly Action<PlayerUiCommand> _command;
        private readonly RectTransform _viewport, _content, _player, _waypoint, _points;
        private readonly RawImage _terrain, _featureImage, _water;
        private readonly TextMeshProUGUI _regionName, _regionContext, _coordinates, _scale, _empty;
        private readonly RectTransform _zoomThumb;
        private readonly TextMeshProUGUI[] _facts = new TextMeshProUGUI[4];
        private readonly PlayerUiControl _clear;
        private readonly PlayerUiMinimap _overview;
        private readonly bool[] _filters = { true, true, true, true, true, false };
        private readonly PlayerUiControl[] _filterButtons = new PlayerUiControl[6];
        private readonly TextMeshProUGUI[] _filterLabels = new TextMeshProUGUI[6];
        private readonly List<MapControl> _markers = new List<MapControl>();
        private readonly List<MapControl> _list = new List<MapControl>();
        private PlayerUiMap _map;
        private string _selected;
        private Vector2 _center = new Vector2(.5f, .5f);
        private Vector2? _point;
        private float _zoom = 1;

        private sealed class MapControl
        {
            internal PlayerUiControl Button;
            internal TextMeshProUGUI Text;
            internal Image Icon;
            internal PlayerUiMapMarker Marker;
        }

        internal PlayerUiWorldMap(PlayerUiLayout ui, RectTransform root, Action<PlayerUiCommand> command)
        {
            _ui = ui;
            _root = root;
            _command = command;
            ui.Heading(root, "MAP FILTERS", 26, 69, 338);
            var filters = ui.Frame(root, "MapFilters", 26, 104, 343, 250).transform;
            for (int i = 0; i < _filters.Length; i++)
            {
                int index = i;
                var button = ui.Button(filters, "Filter" + i, null, 12, 9 + 39 * i, 319, 34, () =>
                {
                    _filters[index] = !_filters[index];
                    PaintFilter(index);
                    LayoutMap();
                });
                _filterButtons[i] = button;
                _filterLabels[i] = ui.Label(button.transform, "Label", "", 11, 0, 297, 34, 15);
                PaintFilter(i);
            }
            ui.Heading(root, "LEGEND", 26, 376, 338);
            Legend(ui.Frame(root, "Legend", 26, 412, 343, 231, true).transform);

            _viewport = PlayerUiLayout.Rect(root, "MapViewport", 393, 59, 903, 822);
            _viewport.gameObject.AddComponent<RectMask2D>();
            _viewport.gameObject.AddComponent<Image>().color = new Color32(11, 22, 35, 245);
            var input = _viewport.gameObject.AddComponent<PlayerUiMapInput>();
            input.Drag = Drag;
            input.Scroll = data =>
            {
                if (!Local(data.position, data.enterEventCamera, out var local)) return;
                Zoom(Mathf.Pow(1.18f, PlayerUiLayout.ScrollSteps(data.scrollDelta.y)), local);
                _point = _center + local / (MapSize * _zoom);
            };
            input.Click = data =>
            {
                if (!Local(data.position, data.pressEventCamera, out var local)) return;
                _point = _center + local / (MapSize * _zoom);
                _selected = null;
                if (data.button == PointerEventData.InputButton.Right) SetWaypoint();
                LayoutMap();
            };
            _content = PlayerUiLayout.Rect(_viewport, "MapContent", 0, 0, MapSize, MapSize);
            _terrain = PlayerUiLayout.Raw(_content, "Terrain", 0, 0, MapSize, MapSize);
            _water = PlayerUiLayout.Raw(_content, "RiverOverlay", 0, 0, MapSize, MapSize);
            _player = PlayerUiMinimap.MapGlyph(ui, _viewport, "Player", "map_player", 26, 32,
                PlayerUiGlyph.Shape.Arrow, ui.TextColor);
            _player.pivot = new Vector2(.5f, .5f);
            _waypoint = PlayerUiMinimap.MapGlyph(ui, _viewport, "Waypoint", "map_waypoint", 20, 28,
                PlayerUiGlyph.Shape.Diamond, ui.Pink);
            _waypoint.pivot = new Vector2(.5f, .5f);
            _empty = ui.Label(_viewport, "MapUnavailable", "Map unavailable", 224, 376, 450, 44, 19, TextAnchor.MiddleCenter);
            ui.Label(root, "North", "N", 407, 767, 49, 22, 15, TextAnchor.MiddleCenter);
            PlayerUiGlyph.Create(root, "CompassFrame", 407, 790, 49, 49, PlayerUiGlyph.Shape.Ring, ui.Edge);
            PlayerUiGlyph.Create(root, "CompassArrow", 423, 801, 17, 24, PlayerUiGlyph.Shape.Arrow, ui.Pink);
            var coords = ui.Frame(root, "Coordinates", 404, 847, 218, 30).transform;
            _coordinates = ui.Label(coords, "Value", "", 8, 0, 202, 30, 14, TextAnchor.MiddleCenter);
            _scale = ui.Label(root, "MapScale", "", 1014, 838, 184, 21, 12, TextAnchor.MiddleCenter);
            PlayerUiLayout.Line(root, 1015, 864, 180, ui.TextColor);
            for (int i = 0; i < 4; i++)
                PlayerUiLayout.Image(root, "ScaleTick", 1015 + i * 60, 857, 1.5f, 8, ui.TextColor);
            ui.Button(root, "ZoomIn", "+", 1240, 657, 41, 42, () => Zoom(1.25f));
            var rail = ui.Frame(root, "ZoomRail", 1240, 699, 41, 49, cut: 0);
            PlayerUiLayout.Image(rail.transform, "Track", 19, 6, 3, 37, ui.Edge);
            _zoomThumb = PlayerUiGlyph.Create(rail.transform, "ZoomThumb", 14, 37, 13, 12,
                PlayerUiGlyph.Shape.Disc, ui.Pink).rectTransform;
            ui.Button(root, "ZoomOut", "−", 1240, 748, 41, 42, () => Zoom(.8f));
            var recenter = ui.Button(root, "CenterOnPlayer", null, 1240, 802, 41, 38, Recenter);
            PlayerUiGlyph.Create(recenter.transform, "TargetRing", 14, 13, 13, 13, PlayerUiGlyph.Shape.Ring, ui.TextColor);
            PlayerUiLayout.Line(recenter.transform, 11, 19, 19, ui.TextColor);
            PlayerUiLayout.Image(recenter.transform, "VerticalTick", 20, 10, 1, 19, ui.TextColor);

            ui.Heading(root, "MINIMAP ( ISLAND )", 1315, 68, 319);
            var overview = ui.Frame(root, "IslandOverview", 1317, 95, 334, 195, true);
            _overview = new PlayerUiMinimap(ui, overview.transform, 72, 1, 190, false);
            ui.Heading(root, "REGION INFORMATION", 1310, 306, 349);
            var region = ui.Frame(root, "RegionInformation", 1310, 334, 348, 352, true).transform;
            _featureImage = PlayerUiLayout.Raw(region, "RegionImage", 10, 9, 328, 148);
            _regionName = ui.Label(region, "RegionName", "", 17, 162, 313, 42, 19, bold: true);
            _regionName.enableAutoSizing = true;
            _regionName.fontSizeMin = 15;
            _regionName.fontSizeMax = 19;
            _regionContext = ui.Label(region, "RegionContext", "", 17, 206, 313, 29, 14, tint: ui.Muted);
            PlayerUiLayout.Line(region, 15, 236, 318, ui.Edge);
            for (int i = 0; i < _facts.Length; i++)
            {
                PlayerUiLayout.Line(region, 15, 243 + i * 24, 318, ui.Faint);
                _facts[i] = ui.Label(region, "RegionFact", "", 17, 244 + i * 24, 314, 23, 14);
            }
            ui.Heading(root, "POINTS OF INTEREST", 1316, 696, 339);
            _points = ui.Frame(root, "RegionPoints", 1316, 723, 341, 126).rectTransform;
            _clear = ui.Button(root, "ClearWaypoint", "Clear marker", 1516, 852, 140, 24,
                () => command(new PlayerUiCommand(PlayerUiCommandKind.ClearWaypoint)));
            PlayerUiLayout.Line(root, 16, 889, 1640, ui.Edge);
            ui.Label(root, "Controls", "WASD Pan    Scroll Zoom    Drag Move    R Set marker    F Filters    G Center on player",
                30, 891, 1612, 48, 14, TextAnchor.MiddleCenter);
        }

        internal void BindKnowledge(MochiGrove.PlayerMap.Runtime.Knowledge.PlayerKnowledgeMap knowledge,
            MochiGrove.PlayerMap.Runtime.Knowledge.ScoutOrbMap orbs, Func<string, Vector3, Vector2?> toUv,
            Func<long, string> timestamp, Func<string, PlayerUiOrbLetter> readLetter)
        {
            ClearKnowledge();
            Knowledge = new PlayerUiKnowledgeMap(_ui, _root, _viewport, knowledge, orbs, Position, toUv,
                _ => new Rect(0, 0, 1, 1), timestamp, readLetter: readLetter);
        }

        internal void RefreshKnowledgeLayer() => RenderMarkers();

        internal void ClearKnowledge()
        {
            Knowledge?.Dispose();
            Knowledge = null;
        }

        private void Legend(Transform root)
        {
            string[] biomes = { "Snow", "Arid", "Forest", "Meadow", "Sand", "Tundra", "Rock" };
            Color32[] colors = { new Color32(217, 232, 244, 255), new Color32(166, 117, 70, 255),
                new Color32(32, 103, 60, 255), new Color32(130, 166, 68, 255), new Color32(210, 197, 169, 255),
                new Color32(161, 150, 122, 255), new Color32(99, 90, 88, 255) };
            string[] markerKeys = { "map_player", "map_camp", "map_waypoint" };
            string[] layers = { "Player", "Settlement", "Landmark", "Region border", "River", "Contour (major)", "Contour (minor)" };
            for (int i = 0; i < biomes.Length; i++)
            {
                float y = 10 + 30 * i;
                PlayerUiLayout.Image(root, "BiomeColor", 18, y + 6, 38, 16, colors[i]);
                _ui.Label(root, "Biome", biomes[i], 70, y, 86, 27, 14);
                if (i < markerKeys.Length)
                {
                    var mark = PlayerUiMinimap.MapGlyph(_ui, root, "LegendIcon", markerKeys[i], 17, 17,
                        PlayerUiGlyph.Shape.Diamond, _ui.TextColor);
                    PlayerUiLayout.Place(mark, 181, y + 4, 17, 17);
                }
                else if (i == 3 || i == 5)
                    PlayerUiGlyph.Create(root, "LegendOutline", 183, y + 6, 14, 14, PlayerUiGlyph.Shape.Ring, _ui.TextColor);
                else
                    PlayerUiLayout.Line(root, 182, y + 13, 16, i == 4 ? _ui.Cyan : _ui.Muted);
                _ui.Label(root, "LegendLabel", layers[i], 214, y, 125, 27, 13);
            }
        }

        internal void Render(PlayerUiState state)
        {
            _map = state.Map;
            _terrain.texture = _map?.Texture;
            _terrain.enabled = _terrain.texture != null;
            _water.texture = _map?.WaterOverlay;
            _empty.enabled = !_terrain.enabled;
            LayoutMap();
        }

        internal void UpdateInput(PlayerUiActionBindings input)
        {
            if (Knowledge?.BlocksMapShortcuts == true) return;
            if (_map?.Texture == null) return;
            if (input.CenterMap.WasPressedThisFrame()) Recenter();
            if (input.MapWaypoint.WasPressedThisFrame())
            {
                Vector2 pointer = input.Point.ReadValue<Vector2>();
                if (_selected == null && input.Point.activeControl != null && RectTransformUtility.RectangleContainsScreenPoint(_viewport, pointer, _ui.Camera) &&
                    Local(pointer, _ui.Camera, out var local))
                    _point = _center + local / (MapSize * _zoom);
                SetWaypoint();
            }
            if (input.MapFilters.WasPressedThisFrame()) EventSystem.current?.SetSelectedGameObject(_filterButtons[0].gameObject);
            var axis = input.Navigate.ReadValue<Vector2>();
            if (axis.sqrMagnitude == 0) return;
            _center += axis.normalized * (Time.unscaledDeltaTime * .46f / _zoom);
            Clamp();
            LayoutMap();
        }

        private void PaintFilter(int index)
        {
            _filterLabels[index].text = (_filters[index] ? "☑     " : "□     ") + FilterNames[index];
            _filterButtons[index].Present(_filters[index], _ui.Pink, null);
        }

        private void Recenter()
        {
            _center = _map?.HasPlayerPosition == true ? _map.PlayerPosition : new Vector2(.5f, .5f);
            _point = null;
            Clamp();
            LayoutMap();
        }

        private void Drag(PointerEventData data)
        {
            if (_map?.Texture == null || !Local(data.position, data.pressEventCamera, out var next) ||
                !Local(data.position - data.delta, data.pressEventCamera, out var previous)) return;
            _center -= (next - previous) / (MapSize * _zoom);
            Clamp();
            _point = _center + next / (MapSize * _zoom);
            LayoutMap();
        }

        private bool Local(Vector2 screen, Camera camera, out Vector2 point)
        {
            bool valid = RectTransformUtility.ScreenPointToLocalPointInRectangle(_viewport, screen, camera, out point);
            point -= _viewport.rect.center;
            return valid;
        }

        private void SetWaypoint()
        {
            var point = _point ?? _center;
            if (_map?.Texture != null && IsMapPoint(point))
                _command(new PlayerUiCommand(PlayerUiCommandKind.SetWaypoint, mapPosition: point));
        }

        private static bool IsMapPoint(Vector2 p) => p.x >= 0 && p.x <= 1 && p.y >= 0 && p.y <= 1;

        private void Zoom(float factor, Vector2 cursorOffset = default)
        {
            if (_map?.Texture == null) return;
            float next = Mathf.Clamp(_zoom * factor, 1, 6);
            _center += cursorOffset / MapSize * (1 / _zoom - 1 / next);
            _zoom = next;
            Clamp();
            LayoutMap();
        }

        private void Clamp()
        {
            float limit = .42f / _zoom;
            _center = new Vector2(Mathf.Clamp(_center.x, limit, 1 - limit), Mathf.Clamp(_center.y, limit, 1 - limit));
        }

        private Vector2 Position(Vector2 uv)
        {
            var offset = (uv - _center) * (MapSize * _zoom);
            return new Vector2(_viewport.rect.width / 2 + offset.x, _viewport.rect.height / 2 - offset.y);
        }

        private void LayoutMap()
        {
            var topLeft = Position(Vector2.up);
            float size = MapSize * _zoom;
            PlayerUiLayout.Place(_content, topLeft.x, topLeft.y, size, size);
            PlayerUiLayout.Place(_terrain.rectTransform, 0, 0, size, size);
            PlayerUiLayout.Place(_water.rectTransform, 0, 0, size, size);
            _water.enabled = _water.texture != null && _filters[(int)PlayerUiMapCategory.Water];
            bool showPlayer = _map?.HasPlayerPosition == true && IsMapPoint(_map.PlayerPosition);
            _player.gameObject.SetActive(showPlayer);
            if (showPlayer)
            {
                var p = Position(_map.PlayerPosition);
                _player.anchoredPosition = new Vector2(p.x, -p.y);
                _player.localEulerAngles = new Vector3(0, 0, -_map.PlayerHeading);
            }
            var waypoint = _map?.Waypoint;
            _waypoint.gameObject.SetActive(waypoint.HasValue);
            _clear.gameObject.SetActive(waypoint.HasValue);
            if (waypoint.HasValue)
            {
                var p = Position(waypoint.Value);
                _waypoint.anchoredPosition = new Vector2(p.x, -p.y);
            }
            _coordinates.text = _map?.Coordinates ?? "";
            float distance = _map?.WidthMetres / (MapSize * _zoom) * 180 ?? 0;
            _scale.text = distance <= 0 ? "" : $"0       {distance / 3:N0}       {distance * 2 / 3:N0}      {distance:N0} m";
            PlayerUiLayout.Place(_zoomThumb, 14, Mathf.Lerp(35, 3, (_zoom - 1) / 5), 13, 12);
            Vector2 halfView = _viewport.rect.size / (2 * size);
            Vector2 min = Vector2.Max(Vector2.zero, _center - halfView);
            Vector2 max = Vector2.Min(Vector2.one, _center + halfView);
            _overview.Render(_map, true, Rect.MinMaxRect(min.x, min.y, max.x, max.y));
            RenderMarkers();
            Knowledge?.LayoutChanged();
        }

        private void RenderMarkers()
        {
            var region = _map?.Region;
            PlayerUiMapMarker selection = null;
            int count = 0, listCount = 0;
            if (_map != null)
            {
                foreach (var marker in _map.Markers)
                {
                    if (marker == null || (Knowledge?.KnowledgeMode == true && marker.Observation) ||
                        !_filters[(int)marker.Category] || !IsMapPoint(marker.Position)) continue;
                    bool picked = marker.Id == _selected;
                    if (picked)
                    {
                        selection = marker;
                        if (marker.Region != null) region = marker.Region;
                    }
                    var p = Position(marker.Position);
                    bool visible = p.x >= 18 && p.y >= 18 && p.x <= _viewport.rect.width - 18 && p.y <= _viewport.rect.height - 18;
                    if (visible) Bind(Take(_markers, count++, _viewport, false), marker, p.x - 18, p.y - 18, picked, false);
                    if (listCount < 3 && (marker.Category == PlayerUiMapCategory.Settlement || marker.Category == PlayerUiMapCategory.Landmark))
                    {
                        Bind(Take(_list, listCount, _points, true), marker, 8, 7 + 37 * listCount, picked, true);
                        listCount++;
                    }
                }
            }
            for (int i = count; i < _markers.Count; i++) _markers[i].Button.gameObject.SetActive(false);
            for (int i = listCount; i < _list.Count; i++) _list[i].Button.gameObject.SetActive(false);
            _featureImage.texture = region?.Image;
            _featureImage.enabled = _featureImage.texture != null;
            if (region != null) _featureImage.uvRect = region.ImageCrop;
            _regionName.text = string.IsNullOrWhiteSpace(region?.Name) ? "Region unknown" : region.Name;
            RenderRegionFacts(region, selection);
        }

        private void RenderRegionFacts(PlayerUiMapRegion region, PlayerUiMapMarker selection)
        {
            bool known = !string.IsNullOrWhiteSpace(region?.Name);
            PlayerUiMapMarker closest = null;
            int settlements = 0, landmarks = 0;
            if (known)
            {
                foreach (var marker in _map.Markers)
                {
                    if (marker.Region?.Name != region.Name) continue;
                    if (marker.Category == PlayerUiMapCategory.Settlement) settlements++;
                    else if (marker.Category == PlayerUiMapCategory.Landmark) landmarks++;
                    else continue;
                    if (closest == null || marker.DistanceMetres < closest.DistanceMetres) closest = marker;
                }
            }
            _regionContext.text = selection != null ? selection.Name + "    " + selection.Distance :
                known ? "Current player region" : "";
            _facts[0].text = region?.Coordinates ?? "";
            _facts[1].text = known ? $"Mapped settlements     {settlements}" : "";
            _facts[2].text = known ? $"Mapped landmarks       {landmarks}" : "";
            _facts[3].text = closest != null ? "Nearest POI   " + closest.Distance : "";
        }

        private MapControl Take(List<MapControl> pool, int index, Transform parent, bool list)
        {
            if (index < pool.Count) return pool[index];
            var row = new MapControl();
            row.Button = _ui.Button(parent, "MapPoint", null, 0, 0, list ? 325 : 36, 35, () =>
            {
                _selected = row.Marker.Id;
                _point = row.Marker.Position;
                if (list)
                {
                    _center = row.Marker.Position;
                    Clamp();
                }
                LayoutMap();
            });
            row.Icon = PlayerUiLayout.Image(row.Button.transform, "Icon", 6, 5, 24, 24, Color.white);
            row.Text = _ui.Label(row.Button.transform, "Label", "", list ? 41 : 1, 0, list ? 272 : 34,
                35, list ? 14 : 20, list ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter);
            pool.Add(row);
            return row;
        }

        private void Bind(MapControl row, PlayerUiMapMarker owner, float x, float y, bool picked, bool list)
        {
            row.Marker = owner;
            row.Button.gameObject.SetActive(true);
            PlayerUiLayout.Place((RectTransform)row.Button.transform, x, y, list ? 325 : 36, 35);
            row.Icon.sprite = owner.Icon;
            row.Icon.color = PlayerUiFrame.WithAlpha(Color.white, owner.Opacity);
            row.Icon.enabled = owner.Icon != null;
            row.Text.text = list ? $"{owner.Name}   {owner.Distance}" : "";
            if (!list && owner.Icon == null)
            {
                row.Icon.sprite = _ui.Icon("map_waypoint");
                row.Icon.enabled = row.Icon.sprite != null;
            }
            row.Button.Present(picked, _ui.Pink, owner.Name + (string.IsNullOrWhiteSpace(owner.Description) ? "" : "\n" + owner.Description), owner.Icon);
        }
    }
}
