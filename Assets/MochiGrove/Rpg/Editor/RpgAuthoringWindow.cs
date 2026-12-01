using System;
using MochiGrove.Rpg.Runtime;
using MochiGrove.Rpg.Unity;
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MochiGrove.Rpg.Editor
{
    public sealed class RpgAuthoringWindow : OdinEditorWindow
    {
        [SerializeField, InlineEditor] private ItemCatalog catalog;
        [SerializeField, InlineEditor] private ItemDefinition item;
        [SerializeField, InlineEditor] private DeliveryQuest quest;
        [SerializeField, InlineEditor] private QuestDialogue dialogue;
        [SerializeField, ReadOnly] private string result;

        [MenuItem("MochiGrove/RPG/Authoring (Odin)")]
        private static void Open()
        {
            var window = GetWindow<RpgAuthoringWindow>("RPG Authoring");
            window.catalog = AssetDatabase.LoadAssetAtPath<ItemCatalog>(RpgMeadowBuilder.Root + "/Content/MeadowItems.asset");
            window.item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(RpgMeadowBuilder.Root + "/Content/Blessing.asset");
            window.quest = AssetDatabase.LoadAssetAtPath<DeliveryQuest>(RpgMeadowBuilder.Root + "/Content/KingDelivery.asset");
            window.dialogue = AssetDatabase.LoadAssetAtPath<QuestDialogue>(RpgMeadowBuilder.Root + "/Content/KingDialogue.asset");
            window.Show();
        }

        [Button("Kiểm tra vật phẩm, điểm nhặt và NPC trong scene")]
        private void ValidateScene()
        {
            result = "Hãy mở scene RPG để kiểm tra điểm nhặt.";
            try
            {
                if (catalog == null) throw new InvalidOperationException("Chọn danh mục vật phẩm.");
                catalog.BuildIndex();
                foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
                {
                    var entry = root.GetComponent<RpgEntry>();
                    if (!entry) continue;
                    entry.ValidateContent();
                    result = "Danh mục, điểm nhặt và nhiệm vụ NPC hợp lệ.";
                    break;
                }
            }
            catch (Exception error) { result = error.Message; }
        }

        [MenuItem("MochiGrove/RPG/Assign new pickup ID to selection")]
        private static void AssignPickupId()
        {
            var pickup = Selection.activeGameObject ? Selection.activeGameObject.GetComponent<ItemPickup>() : null;
            if (!pickup || EditorUtility.IsPersistent(pickup) || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!string.IsNullOrWhiteSpace(pickup.SourceId) && !EditorUtility.DisplayDialog("Đổi ID điểm nhặt?",
                "Chỉ dùng cho instance mới nhân bản. Đổi ID của điểm đã phát hành sẽ làm save cũ coi nó là điểm mới.",
                "Cấp ID mới", "Giữ ID")) return;
            Undo.RecordObject(pickup, "Assign RPG pickup ID");
            RpgMeadowBuilder.Set(pickup, fields => fields.FindProperty("sourceId").stringValue = "pickup." + Guid.NewGuid().ToString("N"));
            PrefabUtility.RecordPrefabInstancePropertyModifications(pickup);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(pickup.gameObject.scene);
        }
    }
}
