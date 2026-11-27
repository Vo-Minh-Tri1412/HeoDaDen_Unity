using System.Linq;
using MochiGrove.TitanMission.Runtime;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    public sealed class MissionOverlay : MonoBehaviour
    {
        [SerializeField] private TitanMissionHost host;
        private GUIStyle label, title, wrap;

        private void OnGUI()
        {
            float scale = Mathf.Min(Screen.width / 1360f, Screen.height / 760f);
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1360 * scale) * .5f, 0), Quaternion.identity, new Vector3(scale, scale, 1));
            label ??= new GUIStyle(GUI.skin.label) { fontSize = 17 };
            title ??= new GUIStyle(label) { fontSize = 25, fontStyle = FontStyle.Bold };
            wrap ??= new GUIStyle(label) { wordWrap = true };
            if (!host.Ready)
            {
                GUI.Box(new Rect(24, 24, 930, 110), "");
                GUI.Label(new Rect(42, 40, 850, 80), "The Blue · " + host.Message, wrap);
                return;
            }
            var session = host.Session;
            var state = session.Data;
            var vitals = host.Vitals;
            Box(24, 20, 765, 164);
            GUI.Label(new Rect(40, 26, 700, 36), "HEODADEN · THE BLUE", title);
            Text(40, 62, 730, Goal(session, host.Field));
            Text(40, 93, 730, $"HP {vitals.Health:0}   MP {host.Actor.Mana:0}   No {vitals.Hunger:0}   Nước {vitals.Thirst:0}   Ấm {vitals.Warmth:0}   Nghỉ {vitals.Rest:0}");
            Text(40, 124, 730, $"Nhóm đã thấy {session.SeenGroups} · Đã báo {session.ReportedGroups} · Lính chết {session.Deaths}");
            Text(40, 153, 730, $"Dư luận {(session.PublicKnown ? "đã biết" : "chưa đủ tin")}     Tổng truy quét {(session.SearchActive ? "đã mở" : "chưa mở")}");
            if (host.Message.Length > 0)
            {
                Box(24, 196, 660, 74);
                GUI.Label(new Rect(40, 205, 630, 65), host.Message, wrap);
            }
            var nearby = host.NearestSite;
            if (nearby)
            {
                Box(24, 593, 650, 97);
                Text(40, 603, 610, "E · " + nearby.Title);
                GUI.Label(new Rect(40, 631, 612, 56), nearby.Description, wrap);
            }
            if (host.IsPaused) Text(820, 27, 495, "Đang tạm dừng · Esc chơi tiếp");
            if (!host.MapOpen && !host.InventoryOpen && !host.IsPaused)
                WorldLabels(session);
            if (host.Pending != null && !host.Field)
            {
                Box(819, 40, 514, 104);
                Text(833, 49, 480, "Lính canh đã thấy The Blue.");
                GUI.Label(new Rect(833, 77, 480, 65), "Đến gần · 1 Đối đầu rồi đánh / 2 Tha lính", wrap);
            }
            if (host.Field)
            {
                Text(827, 24, 505, host.Pending != null ? "Lính đã thấy · chờ họ thoát/báo" :
                    (session.PublicKnown || session.SearchActive ? "Đã ghi kết quả chặng · F5 lưu" : "Chặng v004 · M xem tuyến"));
                MissionSite nearest = null;
                float distance = float.PositiveInfinity;
                foreach (var site in host.Sites)
                {
                    if (site.Kind != MissionSiteKind.Egg) continue;
                    float candidate = (site.transform.position - host.Actor.transform.position).sqrMagnitude;
                    if (candidate >= distance) continue;
                    nearest = site;
                    distance = candidate;
                }
                if (nearest) Text(827, 54, 510, $"{nearest.Title} · {Mathf.Sqrt(distance):0} m");
            }
            if (host.MarketOpen && nearby && nearby.Kind == MissionSiteKind.Market)
                Text(40, 566, 780, "1 Sưởi  ·  2 Nấu và ăn  ·  3 Thử đóng băng");
            if (host.MapOpen) DrawMap(session);
            else if (host.InventoryOpen) DrawInventory();
            else if (host.CargoOpen) DrawCargo();
            if (session.IsField && session.Expedition != null)
            {
                Text(828, 612, 500, $"Balo: {BackpackLabel(host.Backpack)} · 4 Ăn thịt chín");
                if (host.NearHorse)
                    Text(828, 640, 500, "H Lên/xuống · B Cất/lấy balo · O Kho ngựa");
                Text(828, 668, 500, "Hạ thú kiếm ăn rồi đến gần nhấn E nhặt.");
            }
            Box(24, 716, 1310, 36);
            Text(39, 719, 1280, "WASD  Đi    Shift  Chạy    E  Tương tác    F  Trinh sát    M  Bản đồ    I  Túi    LMB  Đánh    RMB + Q  Vẽ phép    F5  Lưu");
        }

        private void DrawMap(MissionSession session)
        {
            var state = session.Data;
            Box(820, 154, 513, 450);
            Text(837, 163, 470, "Nhật ký tuyến · giờ kể từ khi rời hub");
            const float y = 220;
            GUI.Box(new Rect(858, y, 424, 24), "");
            Text(846, y - 27, 480, host.Field ? "Tuyết                       Lòng dẫn                        Đồng bằng" :
                "Tuyết                         Đồng bằng                         Tường");
            Marker(host.Actor.transform.position, y, "+");
            if (state.lastObservedAt >= 0)
                Marker(state.lastObserved, y + 22, "◉");
            string target = state.stage < MissionStage.Campaign ? "Điểm thử trinh sát" : "Quan sát Titan lần cuối";
            Text(837, 278, 480, state.lastObservedAt >= 0
                ? $"{target} · z {state.lastObserved.z:0} m · lúc {state.lastObservedAt:0.0} s"
                : target + " · Chưa rõ");
            var clues = state.clues.Where(c => !c.covered &&
                Vector3.Distance(host.Actor.transform.position, c.position) <= session.Tuning.scoutRange *
                    (c.kind == MissionClue.Scent ? 1 : session.LocalVisibility(c.position))).ToArray();
            Text(837, 309, 480, clues.Length > 0 ? "Dấu hiệu quanh mình · " +
                string.Join(", ", clues.Select(c => MissionWitnessView.ClueLabel(c.kind)).Distinct()) : "Dấu hiệu quanh mình · Chưa rõ");
            if (!state.knowsSchedules) Text(837, 342, 470, "Lịch ra vào thành · Chưa rõ");
            else
            {
                Text(837, 340, 470, "Nguồn                          Rời thành · Về dự kiến");
                int row = 0;
                foreach (var entry in session.Tuning.witnesses)
                    if (entry.role != WitnessRole.WallPublic && row < 9)
                        Text(837, 367 + row++ * 24, 477, $"{entry.label}     {entry.departure:0}s → {entry.departure + entry.fieldDuration + entry.transit * 2:0}s");
            }
        }

        private void DrawInventory()
        {
            Box(819, 210, 514, 320);
            Text(836, 222, 478, "Túi cá nhân · Đang đeo balo");
            int row = 0;
            foreach (var item in host.Inventory) Text(836, 254 + row++ * 25, 470, item.Key + "  ×" + item.Value);
        }

        private void DrawCargo()
        {
            Box(819, 210, 514, 320);
            Text(836, 222, 478, "Kho ngựa · J Gửi da thú · K Lấy da thú");
            int row = 0;
            foreach (var item in host.Cargo) Text(836, 254 + row++ * 25, 470, item.id + "  ×" + item.quantity);
            if (row == 0) Text(836, 254, 470, "Kho đang trống.");
        }

        private static string BackpackLabel(BackpackLocation location) => location switch
        {
            BackpackLocation.Mount => "trên ngựa",
            BackpackLocation.Camp => "ở trại",
            _ => "đang đeo"
        };

        private void WorldLabels(MissionSession mission)
        {
            var camera = host.View.Camera;
            foreach (var site in host.Sites)
            {
                Vector3 position = site.transform.position;
                if ((position.z >= 0) != (mission.Data.stage >= MissionStage.Campaign) ||
                    Vector3.Distance(host.Actor.transform.position, position) > 18) continue;
                Vector3 point = camera.WorldToViewportPoint(position + Vector3.up * 1.45f);
                if (point.z <= 0 || point.x < 0 || point.x > 1 || point.y < .20f || point.y > .72f) continue;
                float x = point.x * 1360 - 90, y = (1 - point.y) * 760;
                Box(x, y, 185, 27);
                Text(x + 6, y, 173, site.Title);
            }
        }

        private static string Goal(MissionSession session, bool field) => session.Data.stage switch
        {
            MissionStage.Hub => $"Học ba trạm rồi gặp Mèo mướp   {Lesson(session, MissionLesson.Freeze | MissionLesson.Warm | MissionLesson.Cook, "Chợ")}   {Lesson(session, MissionLesson.Cover, "Neon")}   {Lesson(session, MissionLesson.Library, "Thư viện")}",
            MissionStage.ScoutTrial => "Nhìn về dấu hiệu xanh, nhấn F trinh sát, mở M rồi nói chuyện với Mèo mướp.",
            MissionStage.Preparation => "Đến bàn briefing và nhấn E để đọc từng lời. Sau đó ra vùng tuyết.",
            MissionStage.Campaign => field ? "Giấu trứng và lùi xa. Chọn cầu băng hoặc lối vòng, rồi theo dõi người mang tin." :
                "Tiến qua các điểm giấu trứng. Quan sát từ xa. Băng mở đường qua sông.",
            MissionStage.Duel => $"Đấu Mèo mướp · HP đối thủ {session.Data.tabbyHp:0} · đánh hoặc dùng phép vẽ",
            MissionStage.Respawn => "Thua Mèo mướp · nhấn E để hồi sinh và thử lại",
            MissionStage.ReturnToKingdom => "Về cổng thành · E để cùng vương quốc đánh chặn. Dẫn The Blue đến khu chặn.",
            MissionStage.Intercept => $"Đánh chặn The Blue · HP Titan {session.Data.titanHp:0} · Lực lượng thành đang hỗ trợ",
            _ => "Đã ghi dữ kiện và phần thưởng phép triệu hồi. Hết phạm vi bản thử."
        };

        private static string Lesson(MissionSession session, MissionLesson lesson, string name) =>
            (session.Data.lessons & lesson) == lesson ? "✓ " + name : "□ " + name;
        private static void Box(float x, float y, float width, float height) => GUI.Box(new Rect(x, y, width, height), "");
        private void Text(float x, float y, float width, string text) => GUI.Label(new Rect(x, y, width, 29), text, label);
        private void Marker(Vector3 position, float y, string glyph)
        {
            float along = host.Field ? host.Field.Progress(position) : Mathf.InverseLerp(0, 140, position.z);
            Text(860 + along * 404, y - 3, 28, glyph);
        }
    }
}
