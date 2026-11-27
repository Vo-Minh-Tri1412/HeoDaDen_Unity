using System;
using MochiGrove.Environment.Integration;
using MochiGrove.Environment.Runtime;
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MochiGrove.Environment.Editor
{
    public sealed class EnvironmentAuthoringWindow : OdinEditorWindow
    {
        [SerializeField, InlineEditor, AssetsOnly, TabGroup("Mô phỏng")] private EnvironmentalSimulationProfile simulation;
        [SerializeField, InlineEditor, AssetsOnly, TabGroup("Vật chất")] private EnvironmentalMaterialDefinition material;
        [SerializeField, InlineEditor, AssetsOnly, TabGroup("Nguồn")] private ThermalSourceProfile source;
        [SerializeField, InlineEditor, AssetsOnly, TabGroup("Terrain")] private TerrainMaterialBinding terrainMapping;
        [SerializeField, SceneObjectsOnly, TabGroup("Quan sát")] private EnvironmentWorldHost runtime;
        private string message = "Dữ liệu hiệu chỉnh thử nghiệm. Runtime state nằm trên world instance; không nằm trong các asset này.";
        [ShowInInspector, ReadOnly, TabGroup("Quan sát")] private int ActiveNodes => runtime != null && runtime.Ready ? runtime.Simulation.ActiveNodeCount : 0;
        [ShowInInspector, ReadOnly, TabGroup("Quan sát")] private int SourceLeases => runtime != null && runtime.Ready ? runtime.Simulation.ActiveSourceCount : 0;
        [ShowInInspector, ReadOnly, TabGroup("Quan sát")] private long StateBytesEstimate => runtime != null && runtime.Ready ? runtime.Simulation.EstimatedStateBytes : 0;
        [MenuItem("MochiGrove/Environment/Authoring (Odin)")]
        public static void Open() { var window = GetWindow<EnvironmentAuthoringWindow>(); window.titleContent = new GUIContent("Environment Authoring"); window.minSize = new Vector2(720, 500); window.Show(); }
        protected override void Initialize()
        {
            base.Initialize(); simulation = AssetDatabase.LoadAssetAtPath<EnvironmentalSimulationProfile>(EnvironmentAssetFiles.Authoring + "/Simulation.asset");
            material = EnvironmentCalibrationAssets.LoadMaterial("TestWater"); source = AssetDatabase.LoadAssetAtPath<ThermalSourceProfile>(EnvironmentAssetFiles.Authoring + "/Sources/DrawnCold.asset");
            terrainMapping = AssetDatabase.LoadAssetAtPath<TerrainMaterialBinding>(EnvironmentAssetFiles.Authoring + "/TerrainPhysicalMapping.asset");
        }
        [OnInspectorGUI, PropertyOrder(-100)] private void Status() => EditorGUILayout.HelpBox(message, MessageType.Info);
        [Button("Kiểm tra cấu hình và coverage scene")]
        public void ValidateContent()
        {
            try
            {
                if (simulation == null || material == null || source == null || terrainMapping == null) throw new InvalidOperationException("Chọn đầy đủ các asset môi trường.");
                simulation.Snapshot(); material.Snapshot(); source.Snapshot(); terrainMapping.Validate();
                foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects()) EnvironmentCoverage.ValidateMatterHierarchy(root.transform);
                message = "Cấu hình/coverage hợp lệ. Chạy test và Player riêng để nghiệm thu hành vi.";
            }
            catch (Exception error) { message = error.Message; }
        }
        [Button("Mở scene kiểm chứng")] public void OpenScene() => EnvironmentSceneBuilder.Open();
        [Button("Lưu asset")] public void Save() => AssetDatabase.SaveAssets();
        [Button("Khôi phục nhiệt world sở hữu"), EnableIf("@runtime != null && runtime.CanResetWorld")]
        public void ResetOwnedWorld() { if (runtime != null) runtime.ResetOwnedWorld(); }
        [Button("Cấp GUID cho body đang chọn thiếu GUID")]
        public void AssignSelectedId()
        {
            if (Selection.activeGameObject == null || !Selection.activeGameObject.TryGetComponent<EnvironmentBody>(out var body)) { message = "Chọn GameObject có EnvironmentBody."; return; }
            var serialized = new SerializedObject(body); var id = serialized.FindProperty("localBodyGuid");
            if (!string.IsNullOrEmpty(id.stringValue)) { message = "GUID đã tồn tại; không tự thay định danh."; return; }
            Undo.RecordObject(body, "Assign environment body GUID"); id.stringValue = Guid.NewGuid().ToString("D"); serialized.ApplyModifiedProperties();
        }
    }
}
