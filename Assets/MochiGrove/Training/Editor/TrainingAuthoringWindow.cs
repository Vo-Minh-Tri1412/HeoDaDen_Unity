using System;
using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.Gameplay.Runtime.Actions;
using MochiGrove.Gameplay.Runtime.Input;
using MochiGrove.Gameplay.Runtime.Interaction;
using MochiGrove.Gameplay.Runtime.Movement;
using MochiGrove.Gameplay.Runtime.Presentation;
using MochiGrove.Gameplay.Runtime.Trajectory;
using MochiGrove.Training.Runtime;
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;
using UnityEditor;
using UnityEngine;
namespace MochiGrove.Training.Editor
{
    public sealed class TrainingAuthoringWindow : OdinEditorWindow
    {
        [SerializeField, InlineEditor, AssetsOnly, TabGroup("Nội dung"), LabelText("Cấu hình sân tập")] private TrainingDefinition definition;
        [SerializeField, InlineEditor, AssetsOnly, TabGroup("Điều khiển"), LabelText("Input Actions / bindings")] private GameplayInputBindings input;
        [SerializeField, InlineEditor, AssetsOnly, TabGroup("Di chuyển"), LabelText("Di chuyển")] private CharacterMovementProfile movement;
        [SerializeField, InlineEditor, AssetsOnly, TabGroup("Cận chiến"), LabelText("Đòn đánh và timeline")] private MeleeDefinition melee;
        [SerializeField, InlineEditor, AssetsOnly, TabGroup("Ma pháp"), LabelText("Đạn / tài nguyên / cooldown")] private ProjectileAbilityDefinition ability;
        [SerializeField, InlineEditor, AssetsOnly, TabGroup("Ma pháp"), LabelText("Thao tác vẽ")] private DrawingProfile drawing;
        [SerializeField, InlineEditor, AssetsOnly, TabGroup("Ma pháp"), LabelText("Hình học quỹ đạo")] private TrajectoryProfile trajectory;
        [SerializeField, InlineEditor, AssetsOnly, TabGroup("Animation"), LabelText("Bộ clip có thể thay")] private CharacterClipSet clips;
        private string message = "Cấu hình mới áp dụng tại lần bắt đầu phiên/hành động tương ứng; runtime không ghi vào asset dùng chung.";
        [MenuItem("MochiGrove/Training/Authoring (Odin)", false, 0)]
        public static void Open()
        {
            var window = GetWindow<TrainingAuthoringWindow>(); window.titleContent = new GUIContent("Training Authoring");
            window.minSize = new Vector2(720, 500); window.Show();
        }
        protected override void Initialize()
        {
            base.Initialize();
            definition = Load<TrainingDefinition>("MeadowTraining"); input = Load<GameplayInputBindings>("InputBindings");
            movement = Load<CharacterMovementProfile>("Movement"); melee = Load<MeleeDefinition>("Melee");
            ability = Load<ProjectileAbilityDefinition>("IceAbility"); drawing = Load<DrawingProfile>("Drawing");
            trajectory = Load<TrajectoryProfile>("Trajectory"); clips = Load<CharacterClipSet>("CharacterClips");
        }
        private static T Load<T>(string name) where T : UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(TrainingAssetFiles.Authoring + "/" + name + ".asset");
        [OnInspectorGUI, PropertyOrder(-100)] private void Status() => EditorGUILayout.HelpBox(message, MessageType.Info);
        [Button("Kiểm tra cấu hình", ButtonSizes.Medium), PropertyOrder(-20)]
        public void ValidateContent()
        {
            try
            {
                if (definition == null || input == null || movement == null || melee == null || ability == null || drawing == null || trajectory == null || clips == null)
                    throw new InvalidOperationException("Dựng nội dung sân tập trước.");
                definition.Validate(); input.Validate(); movement.Snapshot(); melee.Snapshot(); ability.Snapshot(); drawing.Snapshot(); trajectory.Snapshot(); clips.Validate();
                message = "Cấu hình hợp lệ. Kiểm tra gameplay/Player vẫn phải chạy riêng.";
            }
            catch (Exception error) { message = error.Message; }
        }
        [Button("Mở scene sân tập"), PropertyOrder(-19)] public void OpenScene() => TrainingSceneBuilder.Open();
        [Button("Lưu assets"), PropertyOrder(-18)] public void SaveAssets() => AssetDatabase.SaveAssets();
        [Button("Đặt lại lượt đang chơi"), EnableIf("@UnityEditor.EditorApplication.isPlaying"), PropertyOrder(-17)]
        public void ResetRuntime()
        {
            var entries = UnityEngine.Object.FindObjectsByType<TrainingEntry>(FindObjectsSortMode.None);
            if (entries.Length != 1) { message = "Cần đúng một training host đang chạy."; return; }
            entries[0].RequestReset();
        }
    }
}
