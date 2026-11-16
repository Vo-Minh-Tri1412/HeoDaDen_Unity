# Sân tập đồng cỏ

Đây là mốc gameplay độc lập để nối vào Opening sau. Sân tập không đánh dấu hoàn thành Opening, không có bài tập bắt buộc và không lưu tiến độ ra đĩa.

## Mở và chơi

1. Mở project bằng Unity **6000.6.9f1**.
2. Chọn **MochiGrove → Training → Open training scene**.
3. Nhấn Play, chờ Terrain/collider và sàn nhà sẵn sàng. Nhân vật xuất hiện trong nhà tại vùng Meadow, ô (4,3).
4. Đi qua cửa phía trước để tới dummy ở sân.

| Thao tác mặc định | Hành vi |
|---|---|
| WASD / Shift / Space | Di chuyển / chạy / nhảy |
| Chuột | Xoay camera góc nhìn thứ ba |
| LMB | Một đòn cận chiến |
| Giữ RMB | Ngắm |
| Giữ RMB rồi giữ Q | Khóa camera và điều khiển con trỏ vẽ ảo bằng mouse delta |
| Thả Q | Bắn đường hợp lệ; đường lỗi không mất mana |
| Esc | Hủy gesture và mở menu; khi đang tải thì hủy vào sân |

Đường xanh là phần dự kiến đi được; đường đỏ nằm sau vật cản. Đạn vẫn va chạm lại trong lúc bay. Vẽ hết thời gian sẽ hủy, không tự bắn. Khi ma pháp cooldown, người chơi vẫn có thể di chuyển, ngắm và đánh cận chiến.

Menu cho phép tiếp tục, reset hoặc thoát. Reset trả actor về sàn an toàn, xóa đạn/gesture/thống kê và hồi dummy. Đi ra ngoài phạm vi sân dùng quy trình trả về an toàn; không phải mở khóa khu vực truyện.

## Chỉnh dữ liệu với Unity/Odin

Mở **MochiGrove → Training → Authoring (Odin)**. Asset mặc định nằm tại `Assets/MochiGrove/Training/Authoring`:

- `MeadowTraining`: tọa độ địa điểm và prefab nội dung/player/dummy.
- `Movement`: tốc độ, tăng tốc, trọng lực, nhảy và xoay.
- `Melee`: cửa sổ damage, motion duration, exit blend, tầm đánh và damage.
- `IceAbility`: mana, cooldown, thời gian release/blend, tốc độ/radius/lifetime và prefab chỉ báo đạn.
- `Drawing` / `Trajectory`: slow motion, hạn vẽ, độ nhạy, mật độ mẫu, tầm, chiều dài và giới hạn cong.
- `InputBindings` / `TrainingControls.inputactions`: phím và các references theo action ID. Không sửa controller để đổi phím. Nhãn hướng dẫn trên HUD cũng là text có thể author.
- `CharacterClips`: sáu clip presentation. Logic/timeline không dùng Animation Events để gây damage.

Cấu hình phiên được chụp khi bắt đầu phiên; cấu hình hành động được chụp khi bắt đầu hành động. Đổi Movement/prefab trong Play Mode cần thoát rồi vào lại; đừng coi việc sửa asset giữa một hành động là thay đổi timeline của hành động đó.

Gameplay chạy bằng tick cố định **60 Hz**. Các giá trị thời gian được quy đổi sang tick; motion và exit blend cùng quyết định thời điểm mở khóa hành động.

## Thay model và nội dung

- Chỉnh hoặc tạo prefab player riêng, giữ `GameplayActor`, motor/controller và các bindings presentation/interaction hợp lệ.
- Thay visual/Animator và bộ clip tương thích với skeleton. Không có cam kết clip Generic tự retarget sang mọi skeleton khác.
- Casting socket là marker author riêng, không bị animation làm trôi trong khi vẽ.
- Prefab projectile chỉ chứa presentation; không bật collider vật lý vì collision thuộc sphere sweep.
- `PlayerAlternate` và `MeadowTrainingAlternate` là biến thể nội dung để kiểm tra việc thay prefab, không sửa Gameplay Core.
- Không sửa vị trí/scale của Terrain hoặc tái sinh toàn đảo để đổi sân tập. Nhà/sân là prefab riêng.

## Audio và VFX

`AudioPalette` giữ các clip CC0 từ Patch và nhóm mixer Music/SFX. Phiên triển khai không hỗ trợ nghe audio đầu vào, vì vậy `Approved For Runtime` mặc định tắt. Nghe preview từng clip và kiểm tra vòng nối trong Unity trước khi bật; thoát/vào sân lại để áp dụng. Đây là trạng thái chờ duyệt, không phải mất binding.

VFX và SFX phép/tiếng vung đòn chưa có mẫu phù hợp được xác nhận; các đường/sphere hiện tại chỉ là gameplay indicators. Nguồn, license, credits và receipt nằm trong `SourceArt/TrainingSources`, `SourceArt/Vendor` và `.game-dev`.

## Tái tạo và build

Lệnh dựng chỉ tạo assets chưa tồn tại, giữ GUID và chặn ghi đè scene đã author. Mở scene hiện có để chỉnh thay vì chạy lại dựng toàn bộ. Build Windows dùng profile `MeadowTraining_Windows`; lệnh build tự động yêu cầu thư mục đầu ra ngoài project. Hồ sơ kiểm chứng ghi rõ các lượt đã chạy và những phần chưa được kiểm thử.
