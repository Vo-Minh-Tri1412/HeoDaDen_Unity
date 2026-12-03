# Rà soát trải nghiệm bản chơi (Lead tự đọc code · 04/12/2026)

Lead tự đọc code, không giao agent, đối chiếu với lần chơi thử của tác giả. Mỗi dòng ghi **vấn đề → nguyên nhân tìm thấy trong code → hướng sửa**. Cột "Ai quyết" cho biết đây là lỗi kỹ thuật Lead sửa được ngay, hay là thiết kế UX tác giả muốn tự làm lại.

## A. Vì sao "hay chết mà không biết lý do" và "vào lửa không ấm"

| ID | Vấn đề | Nguyên nhân trong code | Hướng sửa | Ai quyết |
| --- | --- | --- | --- | --- |
| A1 | Chết không rõ lý do | Ở vùng tuyết, **độ ấm tụt về 0 trong khoảng 43 giây** (mất 3 × 0,64 = 1,9 điểm/giây), sau đó **máu mất 1 điểm/giây** cho tới chết. Tổng cộng khoảng **2 phút đứng ở tuyết là chết**. Khát về 0 sau khoảng 4,5 phút, đói khoảng 7,5 phút, cũng trừ máu như vậy. Không có thông báo nguyên nhân chết. (`PlayerFoundation/Runtime/FoundationVitals.cs:28-39`, `Content/Sandbox/Catalog.asset`, `TitanV004Field.cs:22`) | Hạ tốc độ mất ấm, đói, khát xuống mức hợp với sandbox; cảnh báo rõ trước khi bắt đầu mất máu; màn hình chết ghi nguyên nhân. Số cụ thể là số thử | Lead thử số, tác giả duyệt cảm giác |
| A2 | Đứng trong lửa trại không ấm lên | Game chỉ coi là "được sưởi" khi **thân nhiệt trong mô phỏng ≥ 27°C** (`TitanSandbox.cs:55, 523`). Ngoài tuyết, lửa trại gần như không kéo được thân nhiệt lên tới mức đó, nên độ ấm vẫn tụt | Đổi luật: ở trong bán kính sưởi của lửa thì được sưởi, không đòi thân nhiệt lên 27°C | Lead |
| A3 | Nhảy vào lửa còn bị mất máu | Thân nhiệt vượt điểm bắt lửa (38°C) thì Tuxedo **bốc cháy, mất 6 máu/giây** (`ElementalActorState.cs:19, 149, 179`). Người chơi không được báo đây là lý do | Giữ luật cháy (thật), nhưng phải báo rõ "đang cháy" và nguyên nhân khi chết | Lead |
| A4 | Lạnh làm đi chậm | Thân nhiệt ≤ 8°C thì tốc độ còn 80% (`TitanSandbox.cs:57, 524`). Không có giải thích trên màn hình | Báo trạng thái "lạnh cóng" rõ ràng | Lead |

## B. Điều khiển: phím trùng nhau và khó nhớ

Game đang dùng **ba bộ phím khác nhau cùng lúc** (`TrainingControls`, `FoundationControls`, `MissionControls`), nên nhiều phím trùng chức năng:

| ID | Phím | Đang làm cùng lúc |
| --- | --- | --- |
| B1 | Ctrl trái | Né (Dodge) **và** Hạ thấp (Descend) |
| B2 | Space | Nhảy **và** Bay lên (Rise) |
| B3 | G | Đặt trứng **và** Thả đồ tiếp tế **và** (trong bản đồ) Về vị trí mình |
| B4 | E | Tương tác **và** Nghỉ (một bộ phím khác dùng X cho Nghỉ) |
| B5 | C | Điều khiển vật chất **và** Trang bị |
| B6 | F | Quả cầu trinh sát **và** (trong túi) Tháo đồ, (trong bản đồ) Bộ lọc |
| B7 | Shift + Q + E (phóng tỏa) | Shift là chạy, Q là vẽ, E là tương tác: rất dễ bấm nhầm |
| B8 | J, Y, U | Siết, Trói, Dọa: phím xa tay, không có gợi ý trên màn hình |
| B9 | K, I, M, B, V, Z, X, Tab, F2, 1–8, cuộn chuột | Quá nhiều phím cho người mới; phần lớn không có nhắc trên màn hình |

**Hướng sửa:** gộp về **một bộ phím duy nhất**, bỏ mọi chỗ trùng, nhóm theo tay (tay trái di chuyển và phép, chuột ngắm và đánh), hiện gợi ý theo ngữ cảnh. **Tác giả nói sẽ thiết kế lại UX**, nên Lead chỉ đề xuất sơ đồ, tác giả chốt.

## C. Bản đồ 2D: chưa dành cho người chơi

| ID | Vấn đề | Nguyên nhân | Hướng sửa |
| --- | --- | --- | --- |
| C1 | Bấm chuột trái lên bản đồ không đánh dấu | Chuột trái chỉ chọn điểm; **chuột phải** hoặc phím **R** mới đặt mốc (`PlayerUiWorldMap.cs:82-89, 205`) | Chuột trái đặt mốc (thói quen của người chơi) |
| C2 | Không zoom được đủ để thấy gì | Bản đồ 808 px cho cả đảo vài km, zoom tối đa chỉ **6 lần** (`:264`). Nút zoom trên bàn phím **chưa gán phím nào** | Zoom sâu hơn nhiều, gán phím, zoom quanh con trỏ |
| C3 | Không biết trứng ở đâu | Trứng chỉ hiện như "điểm quan sát", mà **lớp kiến thức đang bật mặc định thì ẩn hết điểm quan sát** (`PlayerUiWorldMap.cs:328`, `KnowledgeMap/PlayerUiKnowledgeMap.cs:95`). Kết quả: trứng không bao giờ hiện | Trứng luôn hiện khi Tuxedo biết nó ở đâu (M5, màu tím) |
| C4 | Giống bản đồ địa lý hơn bản đồ game | Chú thích sinh cảnh (Snow, Arid, Forest…), đường đồng mức, tọa độ, thước tỷ lệ, "Mapped settlements 3" (`:105-143, 165-170, 373-376`) | Bỏ phần kỹ thuật, chỉ giữ thứ người chơi cần: mình, trứng, Mèo mướp, lính đã biết, mốc, vùng đồn |
| C5 | Quá nhiều chữ | Dải hướng dẫn phím dài dưới đáy, panel thông tin vùng, nhật ký đè lên panel vùng ở cùng vị trí (`KnowledgeMap/PlayerUiKnowledgeMap.cs:76`) | Ít chữ, biểu tượng rõ, chú thích gọn |

**Ai quyết:** C1, C2, C3 là lỗi, Lead sửa ngay được. C4, C5 là thiết kế lại, tác giả nói sẽ làm UX.

## D. Không phân biệt được ai là ai

| ID | Vấn đề | Nguyên nhân | Hướng sửa |
| --- | --- | --- | --- |
| D1 | Không biết NPC là dân hay lính | Hầu hết NPC trong scene là **khối viên nang (capsule) tạm** — 13 capsule trong `TheBlueSandbox.unity`. Mèo mướp cũng là capsule (`TitanMissionHost.Tabby.cs:44`). Chỉ có một lính trinh sát có model người | Cần model thật: lính có giáp, vũ khí; dân có quần áo thường; Mèo mướp là con mèo. Tác giả chọn nguồn |
| D2 | Ném phép thì NPC bỏ chạy nhưng không biết vì sao | Phản ứng có trong hệ thống nhưng không có động tác, câu nói hay biểu tượng nào nhìn thấy được trên khối capsule | Có model rồi thì thêm động tác và câu nói ngắn; cung chỉ báo rõ hơn |

## E. Hiển thị trạng thái

| ID | Vấn đề | Nguyên nhân | Hướng sửa |
| --- | --- | --- | --- |
| E1 | Biểu tượng đói, khát, lạnh, mệt nhỏ, khó để ý | Bốn ô nhỏ trong khối máu và mana, hiện số %, không nổi bật khi nguy (`PlayerUiHud.cs:58-63`) | To hơn, có ngưỡng cảnh báo, nhấp nháy khi nguy |
| E2 | Màu đói trùng màu máu | Đói dùng màu hồng giống thanh máu (`PlayerUiHud.cs:59`) | Mỗi nhu cầu một màu riêng, không trùng máu và mana |

## F. Hiệu năng và tính nhất quán

| ID | Vấn đề | Ghi chú | Hướng sửa |
| --- | --- | --- | --- |
| F1 | Phép lửa, băng làm tụt FPS | Cần đo trong Unity. Hai nghi vấn: hệ nhiệt cấp phát bộ nhớ mỗi bước (`Environment/Runtime/ThermalWorld.cs:126`), và Unity đang biên dịch Burst lần đầu (log có báo timeout) | Đo, làm thô hệ nhiệt, ưu tiên hiệu năng (đã ghi trong B1) |
| F2 | Cây lúc đốt được, lúc không | Nhãn vật liệu cháy được gán không đều cho các cây | Gán nhất quán (đã ghi trong B1) |
| F3 | Lần chơi sau bị khóa điều khiển | Play Mode đang tắt nạp lại code, trạng thái cũ còn sót | Sửa code cho an toàn (đã ghi trong B1) |

## G. Vấn đề người chơi sẽ gặp tiếp theo (dự đoán)

| ID | Vấn đề sẽ đến | Vì sao | Đề xuất |
| --- | --- | --- | --- |
| G1 | Người chơi không biết mục tiêu phải làm gì | Chưa có phần dạy chơi; nhiệm vụ dẫn Titan bằng trứng rất lạ với người mới | Phần dạy dần trong Chương 2 (đã chốt hướng, cần thiết kế cùng tác giả) |
| G2 | Đợt 5 (bị bắt, truy nã, Rich man) sẽ càng khó hiểu nếu nối vào lúc này | Thêm luật mà người chơi chưa đọc được luật cũ | Làm bản chơi dễ đọc trước, nối Đợt 5 sau |
| G3 | Không biết The Blue đang ở đâu, đang làm gì | Titan 25 m nhưng không có dấu hiệu từ xa (bước chân, bụi, tiếng) | VFX bước chân và âm thanh Titan (VX34, VX36) |
| G4 | Không biết thông tin của mình đã cũ hay mới | Hệ kiến thức có độ cũ, nhưng nếu biểu tượng không rõ thì vô nghĩa | Độ mờ và giờ quan sát phải nhìn thấy được |
| G5 | Lưu và tải lại gây khó hiểu | Nhiều hệ có trạng thái giữa chừng (quả cầu bay, phép duy trì) | Kiểm tra trên bản chơi khi nối |
| G6 | Mèo mướp làm gì người chơi không thấy | Cô ở xa, chỉ báo qua quả cầu | Thư và biểu tượng của cô trên bản đồ phải rõ |
| G7 | Ngày đêm, thời tiết làm khó nhìn | Đêm tối và bão tuyết giảm tầm nhìn cả người chơi | Kiểm tra độ đọc ban đêm (ảnh 06) |

## Đề xuất thứ tự

1. **Lead sửa ngay (lỗi rõ ràng, không đụng thiết kế):** A1–A4 (luật sinh tồn và nguyên nhân chết), C1–C3 (chuột trái đặt mốc, zoom, trứng hiện), B1–B4 (bỏ phím trùng tạm thời), E2, cùng các lỗi trong B1 (mất điều khiển, FPS, cây cháy).
2. **Tác giả thiết kế lại:** sơ đồ phím (B), bản đồ (C4–C5), HUD (E1). Lead đưa bản phác để tác giả chỉnh.
3. **Cần tác giả chọn asset:** model lính, dân, Mèo mướp (D1).
4. Sau đó mới nối Đợt 5.
