using System;
using MochiGrove.World.Runtime;
using Sirenix.OdinInspector.Editor;
using UnityEditor;
using UnityEngine;

namespace MochiGrove.World.Editor.Odin
{
    [CustomEditor(typeof(TerrainSurfacePalette))]
    public sealed class WorldPaletteOdinEditor : OdinEditor
    {
        public override void OnInspectorGUI()
        {
            try { ((TerrainSurfacePalette)target).Validate(); }
            catch (Exception issue) { EditorGUILayout.HelpBox(issue.Message, MessageType.Error); }
            if (GUILayout.Button("Mở World Island Authoring (Odin)")) WorldIslandAuthoringWindow.Open();
            EditorGUILayout.HelpBox("Thêm biến thể bằng cửa sổ authoring. Giữ ID của bề mặt đã được paint; thay texture trên TerrainLayer mẫu.", MessageType.Info);
            base.OnInspectorGUI();
        }
    }
}
