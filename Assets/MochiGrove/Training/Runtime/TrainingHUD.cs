using System;
using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Input;
using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.Gameplay.Runtime.Trajectory;
using MochiGrove.Gameplay.Runtime.Actor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
namespace MochiGrove.Training.Runtime
{
    public sealed class TrainingHUD : MonoBehaviour
    {
        [SerializeField] private UnityEngine.UI.Text status;
        [SerializeField] private UnityEngine.UI.Text mana;
        [SerializeField] private UnityEngine.UI.Text statistics;
        [SerializeField] private UnityEngine.UI.Text timer;
        [SerializeField] private UnityEngine.UI.Slider targetHealth;
        [SerializeField] private RectTransform drawingCursor;
        [SerializeField] private UnityEngine.UI.Text drawingFeedback;
        [SerializeField] private GameObject drawingFeedbackPanel;
        [SerializeField] private string drawReadyMessage = "Đường hợp lệ — thả Q để phóng phép";
        [SerializeField] private string castMessage = "Đã phóng phép băng";
        [SerializeField] private string cancelMessage = "Đã hủy nét vẽ. Giữ chuột phải đến khi thả Q.";
        [SerializeField] private string drawHint = "Giữ chuột phải → giữ Q → vẽ một nét mềm → thả Q";
        private GameplayActor feedbackActor;
        private bool wasDrawing;
        private string releasedFeedback;
        private double releasedUntil;
        [SerializeField] private GameObject menu;
        [SerializeField] private GameObject lobby;
        [SerializeField] private GameObject loading;
        [SerializeField] private UnityEngine.UI.Button start, resume, reset, exit;
        [SerializeField] private InputSystemUIInputModule uiInput;
        [SerializeField] private string manaFormat = "Ma lực: {0:0}/{1:0}";
        [SerializeField] private string statisticsFormat = "Cận chiến: {0}  •  Phép: {1}  •  Sát thương: {2:0}";
        [SerializeField] private string timerFormat = "Vẽ phép: {0:0.0}s";
        [SerializeField] private string[] abilityFeedback =
        {
            "", "Đang thực hiện hành động khác.", "Phép đang hồi chiêu.", "Không đủ ma lực.",
            "Khung nhìn hoặc điều kiện thi triển đã thay đổi. Hãy thử lại.", "Lần thi triển này đã bị hủy.",
            "Đường vẽ chưa hợp lệ.", "Điểm phát phép bị vật cản che.", "Đang có quá nhiều đạn hoạt động.",
            "", "Hết thời gian vẽ. Giữ ngắm rồi nhấn Q để thử lại."
        };
        [SerializeField] private string[] trajectoryFeedback =
        {
            "", "Nét vẽ không hợp lệ.", "Di chuyển chuột để vẽ đường dài hơn.", "Nét vẽ có quá nhiều điểm. Hãy vẽ ngắn hơn.",
            "Hãy ngắm về phía trước điểm phát phép.", "Đường vẽ vượt tầm phép.", "Đường bay quá dài.",
            "Đường bay có quá nhiều mẫu.", "Đường cong quá gấp. Hãy vẽ mềm hơn."
        };
        [SerializeField] private string generalFailure = "Chưa thể thi triển. Hãy thử lại.";
        private readonly List<InputActionReference> ownedReferences = new List<InputActionReference>();
        private int lastMana = -1, lastMelee = -1, lastSpell = -1, lastDamage = -1, lastTimer = -1;
        public event Action StartRequested, ResumeRequested, ResetRequested, ExitRequested;
        public bool MenuVisible => menu != null && menu.activeSelf;
        private void OnEnable()
        {
            if (start != null) start.onClick.AddListener(OnStart);
            if (resume != null) resume.onClick.AddListener(OnResume);
            if (reset != null) reset.onClick.AddListener(OnReset);
            if (exit != null) exit.onClick.AddListener(OnExit);
        }
        private void OnDisable()
        {
            if (start != null) start.onClick.RemoveListener(OnStart);
            if (resume != null) resume.onClick.RemoveListener(OnResume);
            if (reset != null) reset.onClick.RemoveListener(OnReset);
            if (exit != null) exit.onClick.RemoveListener(OnExit);
        }
        public void Validate()
        {
            if (status == null || mana == null || statistics == null || timer == null || targetHealth == null || drawingCursor == null ||
                menu == null || lobby == null || loading == null || start == null || resume == null || reset == null || exit == null || uiInput == null)
                throw new InvalidOperationException("Training HUD bindings missing.");
        }
        public void BindControls(InputActionAsset actions)
        {
            Validate(); UnbindControls();
            uiInput.actionsAsset = actions;
            uiInput.point = Reference(actions, "UI/Point");
            uiInput.leftClick = Reference(actions, "UI/Click");
            uiInput.move = Reference(actions, "UI/Navigate");
            uiInput.submit = Reference(actions, "UI/Submit");
            uiInput.cancel = Reference(actions, "UI/Cancel");
            uiInput.enabled = true;
        }
        private InputActionReference Reference(InputActionAsset actions, string contract)
        {
            var reference = InputActionReference.Create(actions.FindAction(contract, true));
            ownedReferences.Add(reference); return reference;
        }
        public void UnbindControls()
        {
            if (uiInput != null) uiInput.enabled = false;
            foreach (var reference in ownedReferences) if (reference != null) UnityEngine.Object.Destroy(reference);
            ownedReferences.Clear();
        }
        public void ShowMenu(bool visible)
        {
            // Validate reports missing bindings. Partial initialization must still be safe to close.
            if (menu != null) menu.SetActive(visible);
        }
        public void Refresh(TrainingSession session, bool operation)
        {
            var actor = session?.Actor;
            bool stopped = session == null || session.Phase == TrainingPhase.Stopped;
            lobby.SetActive(stopped && !operation); loading.SetActive(operation || session?.Phase == TrainingPhase.Loading);
            resume.interactable = session?.Phase == TrainingPhase.Paused;
            reset.interactable = session?.Phase == TrainingPhase.Paused || session?.Phase == TrainingPhase.Active;
            exit.interactable = session != null && session.Phase != TrainingPhase.Stopped;
            if (session?.Error != null) status.text = "Không thể tiếp tục sân tập. Chi tiết đã được ghi trong Console.";
            else status.text = Feedback(session) ?? (stopped ? "Sân tập tự do" : "Luyện tập tự do • Không có nhiệm vụ bắt buộc");
            int value = actor == null ? 0 : Mathf.CeilToInt(actor.Mana);
            if (value != lastMana) { lastMana = value; mana.text = string.Format(manaFormat, value, actor?.MaximumMana ?? 100); }
            if (session != null && (lastMelee != session.MeleeHits || lastSpell != session.SpellHits || lastDamage != Mathf.RoundToInt(session.Damage)))
            {
                lastMelee = session.MeleeHits; lastSpell = session.SpellHits; lastDamage = Mathf.RoundToInt(session.Damage);
                statistics.text = string.Format(statisticsFormat, lastMelee, lastSpell, session.Damage);
            }
            if (session?.Dummy != null) targetHealth.value = session.Dummy.Health.CurrentHealth / session.Dummy.Health.MaximumHealth;
            bool drawing = actor != null && actor.Interaction.IsCapturing;
            RefreshDrawingFeedback(actor, drawing, stopped || operation);
            drawingCursor.gameObject.SetActive(drawing); timer.gameObject.SetActive(drawing);
            if (drawing)
            {
                drawingCursor.anchorMin = drawingCursor.anchorMax = actor.Interaction.Cursor;
                drawingCursor.anchoredPosition = Vector2.zero;
                int tenth = Mathf.CeilToInt(actor.Interaction.RemainingSeconds * 10);
                if (tenth != lastTimer) { lastTimer = tenth; timer.text = string.Format(timerFormat, tenth * 0.1f); }
            }
        }
        private void RefreshDrawingFeedback(GameplayActor actor, bool drawing, bool hidden)
        {
            if (drawingFeedback == null) return;
            if (feedbackActor != actor) { feedbackActor = actor; wasDrawing = false; releasedUntil = 0; }
            if (wasDrawing && !drawing && actor != null)
            {
                var failure = actor.Interaction.LastFailure;
                releasedFeedback = failure == AbilityFailure.None ? castMessage : failure == AbilityFailure.Cancelled ? cancelMessage : null;
                releasedUntil = Time.unscaledTimeAsDouble + 2;
            }
            wasDrawing = drawing;
            if (drawingFeedbackPanel != null) drawingFeedbackPanel.SetActive(!hidden && actor != null && !MenuVisible);
            else drawingFeedback.gameObject.SetActive(!hidden && actor != null && !MenuVisible);
            if (hidden || actor == null) return;
            string message = null;
            if (drawing) message = actor.Interaction.LastTrajectoryError == TrajectoryError.None ? drawReadyMessage : Label(trajectoryFeedback, (int)actor.Interaction.LastTrajectoryError);
            else if (Time.unscaledTimeAsDouble < releasedUntil) message = releasedFeedback;
            if (string.IsNullOrEmpty(message) && actor.Interaction.LastFailure != AbilityFailure.None && actor.Interaction.LastFailure != AbilityFailure.Cancelled)
                message = actor.Interaction.LastFailure == AbilityFailure.InvalidTrajectory ? Label(trajectoryFeedback, (int)actor.Interaction.LastTrajectoryError) : Label(abilityFeedback, (int)actor.Interaction.LastFailure);
            drawingFeedback.text = string.IsNullOrEmpty(message) ? drawHint : message;
            drawingFeedback.color = drawing && actor.Interaction.LastTrajectoryError != TrajectoryError.None ? new Color(1, 0.8f, 0.35f) : new Color(0.72f, 0.96f, 1);
        }
        private string Feedback(TrainingSession session)
        {
            var interaction = session?.Actor?.Interaction;
            if (interaction == null) return null;
            var geometry = interaction.LastTrajectoryError;
            if (geometry != TrajectoryError.None && (interaction.IsCapturing || interaction.LastFailure == AbilityFailure.InvalidTrajectory))
                return Label(trajectoryFeedback, (int)geometry);
            var failure = interaction.LastFailure;
            return failure != AbilityFailure.None && failure != AbilityFailure.Cancelled ? Label(abilityFeedback, (int)failure) : null;
        }
        private string Label(string[] labels, int index) => labels != null && index >= 0 && index < labels.Length && !string.IsNullOrEmpty(labels[index])
            ? labels[index] : generalFailure;
        private void OnStart() => StartRequested?.Invoke();
        private void OnResume() => ResumeRequested?.Invoke();
        private void OnReset() => ResetRequested?.Invoke();
        private void OnExit() => ExitRequested?.Invoke();
    }
}
