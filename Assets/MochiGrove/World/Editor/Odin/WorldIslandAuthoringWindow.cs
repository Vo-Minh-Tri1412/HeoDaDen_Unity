using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MochiGrove.World.Runtime;
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;
using UnityEditor;
using UnityEngine;

namespace MochiGrove.World.Editor.Odin
{
    public sealed class WorldIslandAuthoringWindow : OdinEditorWindow
    {
        [SerializeField, AssetsOnly, Required, LabelText("Thiết lập đảo"), OnValueChanged(nameof(Reload))]
        private WorldImportSettings settings;
        private TerrainSurfacePalette palette;
        private WorldCellCatalog catalog;
        private List<WorldSurfaceCard> surfaces = new List<WorldSurfaceCard>();
        private List<WorldCellSelectionRow> cells = new List<WorldCellSelectionRow>();
        private string message = "Chọn thiết lập đảo và làm mới danh sách.";
        private bool error;

        [ShowInInspector, TabGroup("Bề mặt"), ListDrawerSettings(IsReadOnly = true, Expanded = true), LabelText("Bề mặt dùng chung")]
        public List<WorldSurfaceCard> Surfaces => surfaces;

        [ShowInInspector, TabGroup("Ô địa hình"), TableList(IsReadOnly = true, ShowPaging = true, NumberOfItemsPerPage = 16), LabelText("Phạm vi cập nhật")]
        public List<WorldCellSelectionRow> Cells => cells;

        [ShowInInspector, TabGroup("Biến thể"), ValueDropdown(nameof(SurfaceIds)), LabelText("Sao chép từ")]
        public string SourceSurfaceId { get; set; }

        [ShowInInspector, TabGroup("Biến thể"), LabelText("ID biến thể mới"), Delayed]
        public string NewSurfaceId { get; set; }

        [ShowInInspector, TabGroup("Ô địa hình"), LabelText("Ô góc nhỏ"), PropertyOrder(-3)]
        public Vector2Int RangeMinimum { get; set; }

        [ShowInInspector, TabGroup("Ô địa hình"), LabelText("Ô góc lớn"), PropertyOrder(-2)]
        public Vector2Int RangeMaximum { get; set; } = new Vector2Int(7, 7);

        [MenuItem("MochiGrove/World Island/Authoring (Odin)", false, 0)]
        public static WorldIslandAuthoringWindow Open()
        {
            var window = GetWindow<WorldIslandAuthoringWindow>();
            window.titleContent = new GUIContent("World Island Authoring");
            window.minSize = new Vector2(760, 560);
            window.Show();
            return window;
        }

        protected override void Initialize()
        {
            base.Initialize();
            if (settings == null) settings = AssetDatabase.LoadAssetAtPath<WorldImportSettings>(WorldAssetFiles.DefaultSettingsPath);
            Reload();
        }

        [OnInspectorGUI, PropertyOrder(-100)]
        private void DrawStatus()
        {
            EditorGUILayout.HelpBox(message, error ? MessageType.Error : MessageType.Info);
            if (palette == null) return;
            try { palette.Validate(); }
            catch (Exception issue) { EditorGUILayout.HelpBox(issue.Message, MessageType.Error); }
            EditorGUILayout.HelpBox("Đổi texture ở đây sửa TerrainLayer mẫu. Áp dụng cho ô đã chọn để cập nhật terrain gần và proxy xa; paint/cao độ được giữ nguyên. Shader riêng vẫn cần baker tương ứng.", MessageType.None);
        }

        [Button("Làm mới / kiểm tra đầu vào", ButtonSizes.Medium), PropertyOrder(-20)]
        public void Reload()
        {
            var selected = new HashSet<Vector2Int>(cells.Where(cell => cell.Selected).Select(cell => cell.Coordinate));
            surfaces.Clear(); cells.Clear();
            try
            {
                if (settings == null) throw new InvalidOperationException("Chọn ImportSettings của đảo trước.");
                settings.Validate();
                palette = AssetDatabase.LoadAssetAtPath<TerrainSurfacePalette>(settings.AuthoringDirectory + "/SurfacePalette.asset");
                catalog = AssetDatabase.LoadAssetAtPath<WorldCellCatalog>(settings.GeneratedDirectory + "/CellCatalog.asset");
                if (palette == null || catalog == null) throw new InvalidOperationException("Đảo chưa có palette/catalog hoàn chỉnh.");
                foreach (var surface in palette.Surfaces) if (surface != null) surfaces.Add(new WorldSurfaceCard(surface));
                foreach (var entry in catalog.Cells)
                {
                    string state;
                    try { state = TerrainAuthoringState.IsChanged(settings, palette, entry.Coordinate) ? "Cần áp dụng / chưa có mốc" : "Đã đồng bộ"; }
                    catch (Exception issue) { state = "Lỗi: " + issue.Message; }
                    cells.Add(new WorldCellSelectionRow(entry.Coordinate, state) { Selected = selected.Contains(entry.Coordinate) });
                }
                palette.Validate();
                catalog.Validate();
                message = $"{settings.Revision}: {surfaces.Count} bề mặt, {cells.Count} ô. Chưa có mốc đồng bộ được hiển thị rõ, không tự coi là đã cập nhật.";
                error = false;
            }
            catch (Exception issue) { message = issue.Message; error = true; }
            Repaint();
        }

        [TabGroup("Ô địa hình"), Button("Chọn tất cả"), HorizontalGroup("Ô địa hình/Selection")]
        private void SelectAll() { foreach (var cell in cells) cell.Selected = true; }

        [TabGroup("Ô địa hình"), Button("Bỏ chọn"), HorizontalGroup("Ô địa hình/Selection")]
        private void ClearSelection() { foreach (var cell in cells) cell.Selected = false; }

        [TabGroup("Ô địa hình"), Button("Chọn ô cần áp dụng"), HorizontalGroup("Ô địa hình/Selection")]
        private void SelectChanged() { foreach (var cell in cells) cell.Selected = cell.Status != "Đã đồng bộ"; }

        [TabGroup("Ô địa hình"), Button("Chọn hình chữ nhật")]
        private void SelectRange()
        {
            foreach (var cell in cells)
                cell.Selected = cell.Coordinate.x >= RangeMinimum.x && cell.Coordinate.y >= RangeMinimum.y &&
                    cell.Coordinate.x <= RangeMaximum.x && cell.Coordinate.y <= RangeMaximum.y;
        }

        [TabGroup("Ô địa hình"), Button("Mở ô đã chọn để paint / sculpt")]
        private void OpenSelectedCell()
        {
            Execute(() =>
            {
                var selected = SelectedCoordinates();
                if (selected.Length != 1) throw new InvalidOperationException("Chọn đúng một ô để mở authoring.");
                Selection.activeObject = AssetDatabase.LoadAssetAtPath<SceneAsset>(TerrainCellBaker.ScenePath(settings, selected[0]));
                TerrainPaletteUpdater.OpenSelectedCell();
            }, "Đã mở Terrain. Lưu paint/sculpt trước khi cập nhật bề mặt.");
        }

        [TabGroup("Ô địa hình"), Button("Kiểm tra toàn bộ ô đã chọn")]
        public void ValidateSelected()
        {
            Execute(() =>
            {
                settings.Validate(); palette.Validate();
                foreach (var coordinate in SelectedCoordinates())
                {
                    using var scope = new WorldCellSceneScope(settings, coordinate);
                    TerrainPaletteUpdater.ValidateCell(settings, palette, scope.Cell, true);
                }
            }, "Phạm vi đã chọn hợp lệ; chưa ghi asset.");
        }

        [TabGroup("Ô địa hình"), Button("Áp dụng palette + dựng lại xa cho ô đã chọn", ButtonSizes.Large)]
        public void ApplySelected() => Execute(() =>
        {
            SaveSources();
            TerrainPaletteUpdater.UpdateCells(settings, SelectedCoordinates(), true);
        }, "Đã áp dụng đúng phạm vi đã chọn; giữ paint, cao độ và GUID.");

        [TabGroup("Ô địa hình"), Button("Chỉ dựng lại địa hình xa cho ô đã chọn")]
        private void RebakeSelected() => Execute(() => TerrainPaletteUpdater.UpdateCells(settings, SelectedCoordinates(), false),
            "Đã dựng lại proxy từ terrain hiện tại. Thao tác này không đánh dấu palette mới là đã áp dụng.");

        [TabGroup("Bề mặt"), Button("Mở palette gốc trong Inspector")]
        private void SelectPalette() => Selection.activeObject = palette;

        [TabGroup("Biến thể"), Button("Tạo biến thể bề mặt", ButtonSizes.Large)]
        private void CreateVariant() => Execute(() => WorldSurfaceVariants.Create(settings, palette, SourceSurfaceId, NewSurfaceId),
            "Đã tạo biến thể. Thêm TerrainLayer mới bằng Paint Texture tại nơi cần, rồi áp dụng các ô đó.");

        private IEnumerable<string> SurfaceIds() => palette == null ? Enumerable.Empty<string>() : palette.Surfaces.Where(surface => surface != null).Select(surface => surface.Id);

        private Vector2Int[] SelectedCoordinates()
        {
            var result = cells.Where(cell => cell.Selected).Select(cell => cell.Coordinate).ToArray();
            if (result.Length == 0) throw new InvalidOperationException("Chưa chọn ô nào.");
            return result;
        }

        private void SaveSources()
        {
            AssetDatabase.SaveAssetIfDirty(palette);
            AssetDatabase.SaveAssetIfDirty(palette.TerrainMaterial);
            foreach (var surface in palette.Surfaces) if (surface?.Template != null) AssetDatabase.SaveAssetIfDirty(surface.Template);
        }

        private void Execute(Action action, string success)
        {
            try
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                    throw new InvalidOperationException("Thoát Play Mode và chờ compile xong trước khi chỉnh map.");
                action(); Reload(); message = success; error = false;
            }
            catch (Exception issue) { message = issue.Message; error = true; }
            Repaint();
        }
    }
}
