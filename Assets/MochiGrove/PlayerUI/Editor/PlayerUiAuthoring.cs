using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace MochiGrove.PlayerUI.Editor
{
    public static class PlayerUiAuthoring
    {
        public const string PrefabPath = "Assets/MochiGrove/PlayerUI/PlayerUi.prefab";

        [MenuItem("MochiGrove/Player Foundation/Toggle UI Kit (Play Mode)")]
        public static void ToggleKit()
        {
            var view = Object.FindFirstObjectByType<PlayerUiView>();
            if (EditorApplication.isPlaying && view != null) view.ToggleStyleGuide();
        }

        [MenuItem("MochiGrove/Player Foundation/Rebuild Player UI")]
        public static void Build()
        {
            var root = new GameObject("PlayerUi", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
                typeof(GraphicRaycaster), typeof(PlayerUiView));
            try
            {
                root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
                root.GetComponent<Canvas>().sortingOrder = 20;
                var scaler = root.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1672, 941);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
                var existing = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
                if (existing != null)
                {
                    var oldView = existing.GetComponent<PlayerUiView>();
                    if (oldView != null) EditorUtility.CopySerialized(oldView, root.GetComponent<PlayerUiView>());
                }
                var view = new SerializedObject(root.GetComponent<PlayerUiView>());
                var river = view.FindProperty("riverOverlay");
                if (river.objectReferenceValue == null)
                    river.objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>(
                        "Assets/MochiGrove/PlayerMap/Authoring/IslandV004Rivers.png");
                view.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
