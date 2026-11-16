# Bàn giao sân tập Meadow

Scene: `Assets/MochiGrove/Training/Scenes/MeadowTraining.unity`. Hướng dẫn thao tác: [HUONG_DAN_SAN_TAP.md](HUONG_DAN_SAN_TAP.md).

## Thay đổi và điểm mở rộng

- `Gameplay.Runtime`: motor, action slot/timeline, damage, ability budget/execution, trajectory, input modes, time leases và presentation. Không phụ thuộc Training/Opening/World; cấu hình native ScriptableObject, trạng thái trên instance.
- `Training.Runtime`: Begin/Reset/Stop/Ended, dummy/thống kê, host độc lập, bridge mượn World focus, HUD và audio bindings. Thay TrainingDefinition/area/player/clip set bằng assets; hai biến thể có integration tests.
- `Training.Editor`: dựng asset/scene/prefab bằng Unity API, cửa sổ Odin, validation, import model, audio/mixer và Windows build. Lệnh CreateOnce giữ GUID và không ghi đè nội dung đã author.
- `World`: sửa kiểm tra Terrain shader ở cold Editor bằng tag khai báo, giữ `shader.isSupported`; thêm render probe và regression test. Dùng chung build helper để tránh nhân đôi Addressables/build policy. Không sửa TerrainData, SourceArt đảo hoặc 64 scene ô.
- Dependencies: Cinemachine Core 6.6.0 và glTFast 6.21.0 được UPM resolve trên Editor chính xác. Assets runtime đã import, không tải từ mạng khi chơi.

## Giá trị cố định có chủ đích

Tick gameplay 60 Hz, giao thức vai trò input/UI và tên API/assembly là hợp đồng code. Tọa độ sân, tầm/damage/cooldown/mana, mẫu quỹ đạo, prefab, clip, sockets, mixer và phím nằm trong authoring assets. Editor dùng đường dẫn asset mặc định để tạo bộ nội dung đầu tiên; đó không phải bảng dispatch gameplay theo tên nội dung. Đổi skeleton cần clip tương thích.

## Kiểm chứng và nguồn

Evidence ngoài project: `D:/Starter Game/TrainingEvidence/20261115T195032Z`. `DeliveryValidation` ghi source HEAD, candidate tree, task fingerprint, protected manifests, lệnh compile/tests/build và Windows Player run. Các lượt diagnostic trước: EditMode 43/43, PlayMode 13/13; Windows 20 vòng với melee/spell và resource balance. Receipt cuối là nguồn kết quả chính xác, không suy diễn từ việc code compile.

Model knight từ Patch là placeholder CC0, có sửa tangent bằng glTF Transform và kiểm tra bảo toàn animation/joints. Nguồn gốc, license, hash, credits, conversion receipt nằm trong `SourceArt/TrainingSources`, `SourceArt/Vendor`, `.game-dev/vendor-lock.json`. Audio chưa duyệt nghe, VFX còn chờ: xem [TrainingDebt.md](TrainingDebt.md).

## Review, serialization và dọn dẹp

Đã self-review ownership, dependency, cancellation, input/time cleanup và simplification giữ hành vi. Chưa có independent review; không công bố chứng nhận production toàn hệ thống. Native `.meta` giữ cùng assets; audit GUID và byte nguồn đảo có evidence. Shared ScriptableObjects không giữ state phiên. Không đổi save format.

Evidence, source package và checkout candidate được giữ có chủ đích để phục hồi/đối chiếu. Build, log, ảnh và script kiểm chứng nằm ngoài Assets/repo. Các file tạm do task tạo được dọn từng mốc; không dùng git clean/reset để dọn công việc người dùng. Cần chạy lại validation sau khi thay model, clip, collision hoặc gameplay configuration.
