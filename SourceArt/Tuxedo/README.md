# Mèo Tuxedo — bàn giao cho Unity

## File hiện có

- `tuxedo-body.glb`: bản nguồn Meshy 7.5, A-pose, chỉ có thân phủ lông; quần áo và balo sẽ là trang bị riêng. File cao 1,70 m tới đỉnh tai, Y-up, chân tại Y=0; 472.076 tam giác. Có base color, normal và metallic/roughness nhúng. Đã xem hình ở bốn góc, chưa import thử trong Unity.
- Đây là **mesh nguồn**, chưa có skeleton, Humanoid Avatar hay clip. Không đặt bản nặng này vào scene gameplay hoặc thay prefab người chơi bằng nó. Không bắt buộc xử lý rig đuôi ở lượt này.

## Vị trí asset runtime khi sẵn sàng

Giữ bản nguồn và tài liệu tại `SourceArt/Tuxedo/`. Đặt bản tối ưu, rigged FBX và material tại `Assets/MochiGrove/PlayerAvatar/Tuxedo/Model/`; clip tại `Assets/MochiGrove/PlayerAvatar/Tuxedo/Animations/`. Các thư mục runtime này là **đường dẫn đề xuất**, chưa có asset. Phần outfit nên dùng cùng skeleton cho các món cần biến dạng; đồ cầm tay có thể gắn vào điểm gắn riêng. Không thay scene, prefab hoặc Animator hiện tại cho đến khi thử Avatar và clip trên Tuxedo.

## Clip cần chuẩn bị

| Nhóm | Ưu tiên | Clip cần có | Ghi chú cho tích hợp |
|---|---|---|---|
| Di chuyển | Đầu tiên | Idle, Walk, Run, Sprint, Jump, Fall, Land | Ưu tiên clip in-place nếu controller điều khiển vị trí, để tránh di chuyển hai lần. |
| Cưỡi ngựa | Đầu tiên | Mount, Dismount, Mounted Idle, Mounted Walk/Trot/Canter/Gallop | Đây là clip **người cưỡi**, không phải clip của ngựa. Đồng bộ người–ngựa theo yên và nhịp bước. Thư viện đã tra chưa có bộ người cưỡi phù hợp; cần nguồn khác hoặc tự tạo. |
| Chiến đấu mặt đất | Đầu tiên | Combat Idle, Melee, Dodge, Hit React; sau đó thêm Block, Combo, Down/Get Up | Kiếm tập là asset riêng. Không đưa chiến đấu cưỡi ngựa vào gói nền. |
| Phép vẽ | Đầu tiên | Draw Start/Loop, Cast Release, Cancel; thêm Charge/Release cho phép tụ lực | Dùng chung chuyển động khi hợp lý; thời điểm xuất phép theo gameplay, không lấy clip làm nguồn quyết định. |
| Sinh tồn và tương tác | Tiếp theo | Eat, Drink, Pick Up/Place, Interact, Sit/Rest, Sleep/Wake | Gắn đạo cụ rời theo bàn tay. Ăn và uống là hai hành động khác nhau; kiểm tra khớp đạo cụ với miệng. |

## Tài nguyên hiện có để đối chiếu

`Assets/MochiGrove/Training/Authoring/Clips/` có `jump.anim`, `melee.anim` và `cast.anim`. Kiểm tra trực tiếp thấy `cast.anim` trỏ theo hierarchy của rig cũ (`rig/pelvis/...`), không thể coi là clip Humanoid dùng trực tiếp trên rig mới. Giữ nguyên các clip này để tham chiếu; cần kiểm tra binding từng clip và chuyển sang skeleton mới hoặc thay clip trước khi gắn. Không có clip mới nào đi cùng GLB nguồn.

Khi có FBX đã rig: kiểm tra Unity Avatar hợp lệ, hướng nhìn và gốc chân; chạy thử ít nhất Idle/Walk/Jump/Melee/Cast trước khi thay model trong prefab. Kiểm tra tư thế ăn/uống với đạo cụ và toàn bộ clip cưỡi với ngựa thực tế khi chúng sẵn sàng.

Tham chiếu phạm vi: `Docs/HeoDaDen/PlayerIntegration.md`, `Docs/HeoDaDen/CreativeDirection/WORLD_AND_MISSION.md` và `Docs/HeoDaDen/CreativeDirection/sources/HeoDaDen_Gameplay_Agent_Handoff.docx`.
