using System.Collections.Generic;
using MochiGrove.NpcReaction.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MochiGrove.NpcReaction.Demo
{
    // Local input/clock and diagnostic UI for the reproducible greybox scene.
    public sealed class ReactionLab : MonoBehaviour
    {
        [SerializeField] private NpcReactionAgent civilian, scout;
        [SerializeField] private ReactionTarget smallTarget, tallTarget;
        [SerializeField] private GameObject lowWall, highWall, clueMarker;
        [SerializeField] private Text scenario, civilianState, scoutState, reports;
        private readonly Queue<string> history = new Queue<string>();
        private float refresh;
        private float markerSeconds;
        public double TimeSeconds { get; private set; }
        public NpcReactionAgent Civilian => civilian;
        public NpcReactionAgent Scout => scout;
        public ReactionTarget SmallTarget => smallTarget;
        public ReactionTarget TallTarget => tallTarget;

        private void OnEnable()
        {
            civilian.Notice += OnNotice;
            scout.Notice += OnNotice;
        }

        private void Start()
        {
            civilian.Initialize();
            scout.Initialize();
            SelectScenario(4);
        }

        private void OnDisable()
        {
            if (civilian) civilian.Notice -= OnNotice;
            if (scout) scout.Notice -= OnNotice;
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.digit1Key.wasPressedThisFrame) SelectScenario(1);
                else if (keyboard.digit2Key.wasPressedThisFrame) SelectScenario(2);
                else if (keyboard.digit3Key.wasPressedThisFrame) SelectScenario(3);
                else if (keyboard.digit4Key.wasPressedThisFrame) SelectScenario(4);
                if (keyboard.hKey.wasPressedThisFrame) Hide();
                if (keyboard.nKey.wasPressedThisFrame) MakeNoise();
                if (keyboard.rKey.wasPressedThisFrame) ResetLab();
            }
            Step(Time.deltaTime);
            if (markerSeconds > 0)
            {
                markerSeconds -= Time.deltaTime;
                if (markerSeconds <= 0) clueMarker.SetActive(false);
            }
            refresh -= Time.unscaledDeltaTime;
            if (refresh <= 0)
            {
                refresh = .1f;
                civilianState.text = Describe(civilian, "THƯỜNG DÂN");
                scoutState.text = Describe(scout, "TRINH SÁT");
            }
        }

        public void Step(float seconds)
        {
            TimeSeconds += seconds;
            civilian.Tick(TimeSeconds, seconds);
            scout.Tick(TimeSeconds, seconds);
        }

        public void SelectScenario(int number)
        {
            if (number < 1 || number > 4) return;
            lowWall.SetActive(number == 2 || number == 3);
            highWall.SetActive(number == 4);
            bool tall = number >= 3;
            smallTarget.gameObject.SetActive(!tall);
            tallTarget.gameObject.SetActive(tall);
            var target = tall ? tallTarget : smallTarget;
            civilian.Watch(target);
            scout.Watch(target);
            Physics.SyncTransforms();
            scenario.text = number switch
            {
                1 => "1   Lối thoáng · mục tiêu nhỏ",
                2 => "2   Vách thấp · mục tiêu nhỏ",
                3 => "3   Vách thấp · mục tiêu cao",
                _ => "4   Vách cao · mục tiêu cao"
            };
        }

        public void Hide()
        {
            smallTarget.gameObject.SetActive(false);
            tallTarget.gameObject.SetActive(false);
            scenario.text = "H   Mục tiêu đã biến mất · quan sát bộ nhớ hết hạn";
        }

        public void MakeNoise()
        {
            var cue = new ReactionClue(clueMarker.transform.position, 15f);
            civilian.Hear(cue, TimeSeconds);
            scout.Hear(cue, TimeSeconds);
            clueMarker.SetActive(true);
            markerSeconds = .8f;
        }

        public void ResetLab()
        {
            civilian.ResetSession();
            scout.ResetSession();
            TimeSeconds = 0;
            history.Clear();
            reports.text = "Chưa có báo cáo";
            markerSeconds = 0;
            clueMarker.SetActive(false);
            SelectScenario(4);
        }

        private void OnNotice(ReactionNotice notice)
        {
            string who = notice.Observer == civilian ? "Dân" : "Trinh sát";
            string kind = notice.Kind switch
            {
                ReactionNoticeKind.VisuallyConfirmed => "Xác nhận bằng mắt",
                ReactionNoticeKind.PublicWarning => "Cảnh báo công khai",
                _ => "Báo nội bộ"
            };
            history.Enqueue($"{notice.At:0.00}s   {who} · {kind} · {notice.Identity}");
            while (history.Count > 4) history.Dequeue();
            reports.text = string.Join("\n", history);
        }

        private static string Describe(NpcReactionAgent agent, string label)
        {
            var memory = agent.Memory;
            string sight = memory.ConfirmedIdentity != null ? "Xác nhận · " + memory.ConfirmedIdentity :
                memory.Visible ? "Đang nhìn · chưa nhận diện" : memory.HasLastSeen ? "Nhớ điểm nhìn cuối" : "Không thấy";
            string clue = memory.HasClue ? "Có dấu hiệu · vị trí ước lượng" : "Không có dấu hiệu";
            string action = agent.CurrentAction switch
            {
                ReactionAction.Stand => "Chờ",
                ReactionAction.Patrol => "Tuần tra",
                ReactionAction.Withdraw => "Lùi tránh",
                ReactionAction.PublicWarning => "Cảnh báo và lùi",
                ReactionAction.InternalReport => "Theo dõi và báo nội bộ",
                ReactionAction.Investigate => "Điều tra dấu hiệu",
                ReactionAction.Track => "Tìm tại điểm nhìn cuối",
                _ => "Quan sát"
            };
            return label + "\n" + sight + "\n" + clue + "\n" + action;
        }
    }
}
