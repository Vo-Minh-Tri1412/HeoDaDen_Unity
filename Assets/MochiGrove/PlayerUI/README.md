# Player Foundation UI

**UI/UX → Architect và QA.** Prefab `Assets/MochiGrove/PlayerUI/PlayerUi.prefab` có một `PlayerUiView` thực thi `IPlayerFoundationView`. Nếu cần tạo lại, chạy `MochiGrove.PlayerUI.Editor.PlayerUiAuthoring.Build` hoặc menu **MochiGrove > Player Foundation > Rebuild Player UI**. Các màn và widget uGUI được tạo trong vòng đời của view, bên dưới Canvas của prefab. Prefab dùng Canvas Scaler ở 1672 × 941 và có các trường Inspector cho font, wordmark, lớp sông và thời lượng chuyển cảnh.

## Gắn vào scene

- Instantiate prefab rồi gọi `Bind(session)`. Host giữ EventSystem, Input System UI Input Module, lease pause/input, phím gameplay, Esc và scene lifecycle. Gọi `Unbind()` khi tháo phiên. UI dùng cùng lệnh gameplay và chỉ đổi slot 0–7 sang 1–8 tại `PlayerUiView.Command`.
- Cho module input chuyển tiếp point, left click, move, submit và scroll. Right click cho waypoint nhanh và middle click cho reset avatar là lối tắt tùy binding. R và nút **Reset view** dùng được với binding cơ bản.
- Icon đi qua `ItemView.Icon`, `SpellView.Icon` và `Resources/PlayerUiArt`. Kiểm tra VFX Revision-02 theo GUID hiện có. `riverOverlay` lấy `Assets/MochiGrove/PlayerMap/Authoring/IslandV004Rivers.png`. Vùng được crop từ bản đồ thật. Texture avatar đến từ `IPlayerFoundation.EquipmentPreview`.
- Wordmark là chi tiết tách từ PNG Equipment do người dùng cung cấp, khung pixel x=25..237, y=5..47. Font giao diện lấy từ Inspector, mặc định LegacyRuntime. Khung vát, viền sáng, trạng thái và phần chữ còn lại dựng trực tiếp bằng uGUI.
- Đổi món dùng `PreviewEquipment(itemId)` và chỉ lấy hiệu số giữa hai snapshot. Chỉ báo Hunger/Thirst/Sleepiness/Cold là mức xấu, lần lượt lấy từ 100 trừ Hunger/Thirst/Rest/Warmth. Hai ô nhanh là món Food và Drink đầu tiên hiện có. Tên trường phép hiện tại là Utility vì contract chưa mang metadata school và các phép Foundation được trình bày trong cùng một nhánh theo prerequisite.

## Ca kiểm tích hợp

| Màn | Kiểm tra trạng thái và thao tác |
| --- | --- |
| HUD | Chạy trong thế giới, quan sát HP/MP và cả bốn nhu cầu. Bấm ô nhanh rồi hủy bằng thao tác gameplay. Chọn phép và cast thật, kiểm chọn, mana và hồi chiêu. Ô cuối khi trống giữ đúng vị trí. |
| Equipment | Chọn slot đang có món. Duyệt ứng viên khi có hai món cùng slot. Đối chiếu năm dòng compare với chỉ số sau equip, sau đó Unequip. Kéo hoặc dùng A/D để xoay, cuộn để zoom, bấm Reset view. |
| Inventory | Chọn vật phẩm và kiểm icon, số lượng, thông tin. Chọn đồ ăn/uống, dùng trong thế giới và kiểm lượng đồ khi hoàn tất hoặc hủy. Chọn món rồi nhấn 1–8 để gán hotbar. Nếu đủ dữ liệu, thử đổi trang và ô trống. |
| Spellbook | Mở từ K, thử school trống, đọc prerequisite và trạng thái khóa. Mở phép thật. Thử gán bằng kéo-thả và phím số, chọn Clear Slot, kiểm HUD đồng bộ. |
| World Map | Kiểm hướng +Z là bắc. Kéo, WASD, cuộn, +/−, G và lọc lớp sông/POI. Chọn landmark, đặt marker bằng R sau khi pan/zoom, kiểm chuyển tọa độ và Clear marker. |
| Vòng đời | Mở/đổi/đóng các màn liên tiếp khi transition đang chạy. Tab và Shift+Tab giữ focus trong màn chủ động. Esc trả quyền điều khiển qua host. Mở menu trong lúc vẽ phép rồi đóng. Bind hai lần cùng session và tháo/bind lại, kiểm một lần bấm phát một lệnh. |

Chụp **HUD, Spellbook, World Map, Equipment, UI Kit** ở **1920 × 1080**, sau khi chuyển cảnh ổn định. Chụp Inventory nếu cần thêm bằng chứng luồng dùng đồ. Trong Play Mode, menu **MochiGrove > Player Foundation > Toggle UI Kit (Play Mode)** mở hoặc đóng bảng kit. Kit dùng snapshot của phiên hiện tại và các widget thật, nhưng các thao tác kit chỉ đổi phần minh họa trong bảng. Chuẩn hóa PNG gốc và capture về cùng kích thước khi đo vị trí, đường viền, glow và phân cấp.

Mức khớp hình hiện chưa được duyệt qua Game View. Chữ, shader bề mặt và backdrop còn phải đối chiếu. Phiên bản hợp đồng hiện tại chưa có portrait/class/XP/currency, quest tracker, resistance/survival bonus chi tiết, ảnh vùng hay bộ nội dung Talents/Journal/Codex. HUD giữ khung Quests hiện trạng thái rỗng cho tới khi snapshot có mục tiêu thật. Các màn chỉ hiện giá trị có nguồn hoặc trạng thái trống. Các mục điều hướng ngoài Foundation hiện vô hiệu hóa.
