# Tuxedo · Bản dựng nhân vật chính

Mẫu dùng thân Meshy không đuôi cao 1,70 m. Bản dựng giữ tư thế nghỉ, tỷ lệ, mảng lông và mặt của GLB đã duyệt. Phần lông nhô nhỏ sau hông có sẵn trên GLB no-tail, được giữ trong bản đối chiếu. Rig không có xương đuôi.

## Ảnh đối chiếu và tư thế

Ba cột dùng chung camera trực giao, đèn và AgX trong Blender. Thứ tự từ trái sang phải là GLB gốc, remesh Meshy trước khi sửa và bản bàn giao. GLB gốc được tịnh tiến để hai thân trùng hệ tọa độ. Kích thước khung và ánh sáng giống nhau trong mỗi hàng.

| Góc nhìn | Đối chiếu |
| --- | --- |
| Chính diện | [Ảnh](Renders/compare-front.png) |
| Nghiêng | [Ảnh](Renders/compare-side.png) |
| Sau lưng | [Ảnh](Renders/compare-back.png) |
| Cận mặt | [Ảnh](Renders/compare-face.png) |

| Tư thế | Quan sát |
| --- | --- |
| [Giơ tay](Renders/pose-arms-up.png) | Xương vai cùng xoay để đưa tay qua đầu. Vùng nách còn bị ép ở biên độ lớn. |
| [Xổm](Renders/pose-squat.png) | Hai gối gập sâu. Vẫn có nếp gấp gắt ở gối và phần lông nhô sau hông. |
| [Sải chạy](Renders/pose-run.png) | Frame 7 của clip Run Meshy. Thân được hạ cho điểm thấp nhất chạm sàn trong ảnh. |
| [Ra phép](Renders/pose-cast.png) | Tư thế kiểm thân và bàn tay tạo bằng tay trong Blender. |
| [Quay đầu](Renders/pose-head-turn.png) | Xoay cổ 22° và đầu 37°. |
| [Nắm tay phải](Renders/pose-grip.png) | Bốn chuỗi ngón khép lại trong tư thế kiểm. Cần kiểm tiếp với đạo cụ và tay trái. |
| [Chớp mắt](Renders/pose-blink.png) | Hai shape key ở giá trị 1 trên LOD0. Còn khe sáng nhỏ ở mép mí. |
| [Hạ hàm](Renders/pose-jaw.png) | Kiểm biến dạng lông vùng mõm với xương Jaw. Miệng và mắt vẫn nằm trên lưới thân chung. |

## Vật liệu và lưới

Chiếu lại ba ảnh 2.048 × 2.048 từ GLB gốc bằng điểm gần nhất trên bề mặt, sau khi căn hai thân. Đổi hướng normal từ hệ tiếp tuyến của GLB sang hệ tiếp tuyến của UV remesh. Khoảng cách chiếu trung vị 0,43 mm, phân vị 99 là 2,98 mm. Dải đen trên tay phải và phần lớn chấm nhiễu ở tay, ống chân đã hết trong ảnh. Cận mặt vẫn thấy vài chỗ gãy nhỏ ở gờ hình học quanh ria và thái dương.

| Ảnh | Cấu hình |
| --- | --- |
| `Tuxedo_BaseColor.png` | Base Map, sRGB |
| `Tuxedo_Normal.png` | Tangent-space normal, Normal Map trong Unity |
| `Tuxedo_MetalSmooth.png` | Linear, R = metallic, A = 1 − roughness, G/B = 0 |
| `Tuxedo.mat` | URP Lit, dùng chung cho ba LOD |

| LOD | Tam giác | Shape key |
| --- | ---: | --- |
| LOD0 | 55.502 | `Blink_L`, `Blink_R` |
| LOD1 | 25.000 | |
| LOD2 | 10.000 | |

Làm mượt trọng số quanh vai, nách, hông, gối, cổ và cổ tay. Dùng kết nối mặt lưới dưới nách để bỏ ảnh hưởng sai giữa tay và thân. Chuyển trọng số ngón và biến dạng chớp mắt từ Refined. Mỗi đỉnh có tối đa bốn ảnh hưởng xương ở cả ba LOD. Hai LOD giảm lưới giữ UV, skeleton và vật liệu chung.

## Xương

Giữ 24 xương nguồn. Bổ sung 29 xương, tổng cộng 53.

| Vùng | Tên xương |
| --- | --- |
| Thân | `Hips → Spine02 → Spine01 → Spine → neck → Head`. Humanoid đọc `Spine02`, `Spine01`, `Spine` lần lượt là Spine, Chest, UpperChest. |
| Đầu | `head_end`, `headfront`, `Ear_L`, `Ear_R`, `LeftEye`, `RightEye`, `Jaw`. Hai xương mắt làm mốc kỹ thuật, chưa điều khiển nhãn cầu độc lập. |
| Hai tay | Tiền tố `Left` / `Right` với `Shoulder → Arm → ForeArm → Hand`. |
| Ngón tay | Mỗi bên có `Thumb`, `Middle`, `Ring`, `Little`, mỗi ngón có `Proximal`, `Intermediate`, `Distal`. Ví dụ `RightThumbProximal`. |
| Hai chân | Tiền tố `Left` / `Right` với `UpLeg → Leg → Foot → ToeBase`. |

## Body plan B2 và điểm gắn

`TuxedoBodyPlan.asset` giữ ID và quan hệ cha–con. `AvatarBodyBindings` trên prefab liên kết 16 vùng, 9 socket và 14 collider. Các vùng cảm giác dùng anchor theo xương. Collider vùng trúng ở dạng trigger và tắt mặc định cho tới khi được hệ combat kích hoạt. Tạm đặt hệ số trúng 1. Khối lượng, diện tích hở và cách nhiệt cần dữ liệu cân chỉnh trước khi dùng trong mô phỏng.

| Part ID | Cha | Xương hoặc mốc |
| --- | --- | --- |
| `body` | | Hips, ID dự phòng của B2 |
| `torso` | `body` | Hips tới cổ |
| `head` | `torso` | Head |
| `eye.l`, `eye.r` | `head` | LeftEye, RightEye |
| `ear.l`, `ear.r` | `head` | Ear_L, Ear_R |
| `nose` | `head` | Mốc nose |
| `arm.l`, `arm.r` | `torso` | Arm và ForeArm từng bên |
| `hand.l`, `hand.r` | `arm.l`, `arm.r` | Hand từng bên |
| `leg.l`, `leg.r` | `torso` | UpLeg và Leg từng bên |
| `foot.l`, `foot.r` | `leg.l`, `leg.r` | Foot từng bên |

| Socket ID | Part ID | Dùng cho |
| --- | --- | --- |
| `back` | `torso` | Balo sau lưng, hướng ra sau. |
| `hand_R`, `hand_L` | `hand.r`, `hand.l` | Mốc bàn tay và đạo cụ. Dùng đối chiếu Hands, MainHand và OffHand khi tích hợp. |
| `head` | `head` | Mũ, slot Head. |
| `hips` | `torso` | Thắt lưng. |
| `chest` | `torso` | Mốc slot Body. |
| `accessory` | `head` | Phụ kiện cổ. Tên mốc tương ứng slot Accessory. |
| `foot_R`, `foot_L` | `foot.r`, `foot.l` | Mốc bàn chân cho Feet. |

## Xuất lại trong Blender

- Mở [Tuxedo.blend](Tuxedo.blend) trong Blender 5.2.1 LTS. Ba texture đã đóng gói trong file. Scene dùng mét, 30 FPS. Tuxedo nhìn trục −Y, đầu hướng +Z. Gốc ở sàn giữa hai chân.
- FBX model xuất bằng [export_unity_rig.py](export_unity_rig.py). Chạy Blender 5.2 với `--background Tuxedo.blend --python-exit-code 1 --python export_unity_rig.py -- <đường dẫn đến Model/Tuxedo.fbx>`. Script dựng tư thế bind chữ T từ bản sculpt, áp dụng lên ba LOD và các shape key, rồi xoay chung lưới, xương và socket để mặt nhìn +Z trong Unity. Gốc ở sàn. Script chỉ xuất model và rig.
- Với từng FBX clip, chọn rig, gán Action trong Action Editor và khớp khoảng frame. Idle lấy thế nghỉ từ frame 1–31. Walk lấy 1–32, Run lấy 1–20 từ hai clip Meshy. Bật **Bake Animation**, tắt **NLA Strips** và **All Actions**, đặt **Simplify** về 0. Giữ scale và trục giống model.
- Unity 6000.6.9f1 import Humanoid, bật **Bake Axis Conversion**, dùng ánh xạ xương đã lưu và giới hạn cơ mặc định. Prefab đặt model con với góc xoay 0°. Mặt nhìn +Z, socket balo nằm phía −Z. Motor sở hữu dịch chuyển của người chơi. Giữ GUID trong các file `.meta` khi xuất lại.

## Thử trong Unity và điều kiện bật trong sandbox

Asset nằm trong `Assets/MochiGrove/PlayerAvatar/Tuxedo/`. `Tuxedo.prefab` chứa rig đã ráp và có thể đặt vào scene thử. Ba clip nằm trong `Animations/`, dùng chung bản đồ xương Humanoid của model. Cảnh sandbox hiện dùng avatar cũ.

`TitanMissionHost` tạo `GameplayActor` từ prefab người chơi. `CharacterPresentation` chạy Playables với một `CharacterClipSet` bắt buộc có Idle, Walk, Run, Jump, Melee và Cast. Unity xác nhận ba clip hành động hiện là Generic và mỗi clip có 0/22 đường dẫn xương khớp Tuxedo. Cần chuyển ba clip sang rig Tuxedo, đấu lại casting socket và xác minh nhịp chân trong graph hiện có trước khi cấu hình công tắc prefab ở host. Các tư thế ảnh chưa kiểm tiếp xúc chân với dốc hoặc chuyển trạng thái trong sandbox.

Khi đủ clip, ráp một biến thể prefab người chơi sử dụng Animator của `Tuxedo.prefab`, bộ clip tương ứng và mốc phát phép trên bàn tay. Kiểm cả profile tiếp đất dành riêng cho bộ clip mới. Công tắc trong `TitanMissionHost` sẽ chọn biến thể này lúc spawn và mặc định dùng prefab đang có.

Unity kiểm tra Avatar hợp lệ với 49 xương được ánh xạ Humanoid. Khi phát riêng từng clip bằng Playables, bàn chân trái đi được tối đa 0,388 m trong Walk và 0,466 m trong Run so với mẫu đầu. Root giữ nguyên tại gốc ở cả ba clip. Idle là tư thế nghỉ giữ trong một giây.

Toàn bộ test trên bản sao Unity cùng phiên bản qua 316/316 EditMode và 50/50 PlayMode theo XML. Các ca này dùng cấu hình sandbox hiện hành. Kiểm tra Idle, Walk và Run của Tuxedo được chạy riêng trên prefab.

Việc còn mở gồm lớp lông và ria nhìn gần, mắt tách lưới và chớp mắt kín, biểu cảm và lưới bên trong miệng, chuyển động phụ của tai, IK tay/chân, fit đồ cầm và balo, clip hành động/cưỡi. Chưa đo hiệu năng URP trong gameplay.
