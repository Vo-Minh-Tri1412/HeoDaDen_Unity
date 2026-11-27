using MochiGrove.PlayerFoundation.Contracts;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    public sealed class TitanSandboxHud : MonoBehaviour
    {
        [SerializeField] private TitanMissionHost host;
        private GUIStyle text;

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || !host) return;
            text ??= new GUIStyle(GUI.skin.label) { fontSize = 17, wordWrap = true };
            if (!host.Ready)
            {
                Draw(new Rect(20, 20, 610, 58), string.IsNullOrEmpty(host.Message) ? "Đang tải v004…" : host.Message);
                return;
            }
            if (host.FoundationPanel != PlayerPanel.None) return;
            var sandbox = host.Sandbox;
            if (sandbox.Orb.Active)
                Draw(new Rect(18, Screen.height - 160, 780, 50),
                    $"Quả cầu trinh sát · {sandbox.Orb.RemainingSeconds:0}s    WASD · Space lên · Ctrl xuống · Esc về Tuxedo");
            else if (!host.IsPaused)
            {
                Draw(new Rect(18, Screen.height - 160, 574, 56),
                    "Z Tạo lửa · X Đặt thịt · G Đặt trứng · E Nhặt\nI Túi · M Bản đồ · R Nghỉ · F5 Lưu");
                GUI.Label(new Rect(Screen.width * .5f - 6, Screen.height * .5f - 12, 18, 25), "+", text);
            }
            if (host.CargoOpen) Draw(new Rect(Screen.width - 510, Screen.height - 288, 490, 58), "Kho ngựa · J Gửi da · K Lấy da");
            if (host.IsPaused) Draw(new Rect(Screen.width * .5f - 160, 134, 320, 39), "Tạm dừng · Esc để tiếp tục");
        }

        private void Draw(Rect rect, string value)
        {
            GUI.Box(rect, GUIContent.none);
            GUI.Label(new Rect(rect.x + 10, rect.y + 6, rect.width - 20, rect.height - 9), value, text);
        }
    }
}
