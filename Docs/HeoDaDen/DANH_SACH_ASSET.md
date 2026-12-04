# Danh sách asset cần lấy cho Chương 2 (Lead · 04/12/2026)

Mục tiêu: một khu chơi thống nhất "như game thật" (xem [UX audit](UX_AUDIT_04-12.md) và GDD). Nguồn tìm ngang hàng nhau: Unity Asset Store, Fab/Megascans, Sketchfab, Poly Haven, AmbientCG và kho có sẵn trong `SourceArt/Vendor/` (quy tắc trong `.agents/ASSET_MCP.md`). **Mỗi gói cần bạn đồng ý trước khi tải** (và trước khi "Add to My Assets").

**Yêu cầu chung cho mọi model:** realistic PBR, chạy được URP 17, giấy phép cho phép dùng trong game; nhân vật phải có rig **Humanoid** (để dùng chung clip động tác) hoặc rig riêng có clip đi kèm; có LOD hoặc đủ nhẹ cho máy tham chiếu RTX 3050.

**Trạng thái 04/12/2026:** bảng ứng viên do agent tìm (`Docs/HeoDaDen/AssetBoard/`) **không được duyệt**: tác giả thấy không phù hợp. Tác giả sẽ **tự tìm asset**. Danh sách dưới đây chỉ còn là danh sách nhu cầu; agent không tự tìm hay đề xuất asset cụ thể nữa trừ khi tác giả yêu cầu.

**Ưu tiên:** P1 cần cho khu chơi đầu tiên · P2 cần cho bản nộp · P3 để sau.

## Câu cần bạn trả lời trước khi tìm

| ID | Câu hỏi | Vì sao quan trọng |
| --- | --- | --- |
| Q1 | Lính và dân của Vương Quốc Ánh Sáng là **người** hay là **con vật** (như Tuxedo, Mèo mướp, Heo đen)? Vault có nói về "con người" và các loài khác. | Quyết định toàn bộ nhóm nhân vật: tìm model người mặc giáp, hay model thú hình người. |
| Q2 | Mèo mướp và ông mèo trắng già: dáng giống Tuxedo (mèo đứng hai chân, rig Humanoid) đúng không? | Có thể làm cùng quy trình Meshy như Tuxedo thay vì mua. |
| Q3 | The Blue trông thế nào (dạng bò sát, thú, khổng lồ đá…)? Có tranh vẽ không? | Titan 25 m khó tìm sẵn; có thể phải dựng riêng. |

## Trả lời của tác giả (04/12/2026)

- **Q1:** cư dân là **con vật nhân hóa** (như trong vault). Lính và dân cũng là thú nhân hóa; loài cụ thể chờ tác giả.
- **Q2:** Mèo mướp và ông mèo trắng già là mèo nhân hóa, phải đúng chuẩn **Humanoid**. Mèo mướp quan trọng nhất là **giữ được nét mặt** theo ảnh tham chiếu tác giả gửi. Nhân vật đặc trưng hoặc khó tìm: làm bằng **Meshy**, dùng **smart topology** (rút kinh nghiệm Tuxedo).
- **Q3:** The Blue dự kiến dựng bằng Meshy; cách làm và animation đang bàn với tác giả.
- **Lính (04/12):** dùng model **hiệp sĩ giáp kín, che mặt** (không lộ loài) — tìm gói có sẵn, nhiều biến thể giáp.
- **Dân (04/12):** tìm asset **thú nhân hóa** có sẵn, hợp chuẩn phong cách hướng C.
- **Thú hoang (04/12):** **thú thật**, ưu tiên nguồn tác giả đã chọn: Rip Vertices Studio và Animated3D (W9).
- **Nhân vật đặc trưng** (Mèo mướp, ông mèo trắng già, The Blue, Rich man): Meshy theo chuẩn [phong cách nhân vật](GDD/09c-Chuan-phong-cach-nhan-vat.md).

## 1. Nhân vật

| ID | Asset | Dùng cho | Ưu tiên |
| --- | --- | --- | --- |
| A1 | Lính tuần (2–3 biến thể: giáp nhẹ, giáp nặng, chỉ huy) | Nhận ra ngay là lính từ xa (D1 trong UX audit) | P1 |
| A2 | Lính trinh sát (áo nhẹ, cung) và người đưa tin (áo đi đường, túi thư) | Vai trò khác nhau phải nhìn ra được | P1 |
| A3 | Dân: đoàn buôn (thương nhân, phu kéo xe), tiều phu, thợ săn, học giả | Mua bán, nhân chứng (W3) | P1 |
| A4 | Mèo mướp | Đồng hành; hiện là khối tạm | P1 |
| A5 | Ông mèo trắng già | Cảnh mở đầu, người giao nhiệm vụ | P2 |
| A6 | Rich man | Nhánh phản bội | P2 |
| A7 | Hình nộm tập đánh | Lab cận chiến | P1 |

## 2. Sinh vật

| ID | Asset | Dùng cho | Ưu tiên |
| --- | --- | --- | --- |
| B1 | The Blue (Titan ~25 m) | Nhiệm vụ chính | P1 |
| B2 | Trứng Titan | Nhiệm vụ chính | P1 |
| B3 | Ngựa (2 con: Tuxedo, Mèo mướp) có yên | Cưỡi, chở trứng | P1 |
| B4 | Chim ăn xác (bay vòng) | Lộ xác từ xa (W4) | P1 |
| B5 | Thú nhỏ có thể lăn trứng; một đàn thú chạy | Vai trò thú (Con-vat.md) | P2 |
| B6 | Thú săn mồi (sói hoặc tương tự), có biến thể to bất thường | Dấu hiệu ma lực biến động | P2 |
| B7 | Thú để săn lấy thịt | Săn và nấu (W4a) | P2 |
Tác giả đã thích nguồn thú **Rip Vertices Studio** và **Animated3D** miễn phí (W9).

## 3. Đạo cụ gameplay

| ID | Asset | Dùng cho | Ưu tiên |
| --- | --- | --- | --- |
| C1 | Lửa trại (đá kê, củi), đuốc cắm, giá nướng | Sưởi, nấu, lộ vị trí | P1 |
| C2 | Lửa hiệu của chốt (giá đốt), tù và | Báo động (S3) | P1 |
| C3 | Chốt gác, tháp canh, rào chắn, lều lính | Lính chốt | P1 |
| C4 | Xe ngựa có lồng giam | Bị bắt (BB2) | P2 |
| C5 | Xe hàng của đoàn buôn, thùng, bao | Mua bán | P2 |
| C6 | Balo, túi, thư, quả cầu trinh sát | Túi đồ, thư | P1 |
| C7 | Vũ khí: giáo, kiếm, khiên, cung; giáp theo bộ phận | Cận chiến theo vùng (W5e) | P1 |
| C8 | Đá ma lực của Mèo mướp | Cảnh mở đầu | P2 |
| C9 | Đồ ăn: thịt sống, thịt chín, bình nước | Sinh tồn | P2 |

## 4. Môi trường (khu chơi thống nhất)

| ID | Asset | Dùng cho | Ưu tiên |
| --- | --- | --- | --- |
| D1 | Cây lá kim và cây lá rộng (có cả phiên bản phủ tuyết), bụi, cỏ | Mọi cây đều đốt được và cháy giống nhau | P1 |
| D2 | Đá, vách tuyết, mặt băng, sông và bờ sông | Địa hình | P1 |
| D3 | Cầu gỗ (phá được bằng phép) | Làm chậm người đưa tin (I2) | P2 |
| D4 | Nhà gỗ đơn sơ, bàn ghế gỗ, đá phát sáng | Nơi bí mật ở cảnh mở đầu | P2 |
| D5 | Tàn tích, vật che (đá lớn, khúc gỗ) | Lén lút, ẩn nấp | P1 |
Megascans đã được duyệt làm nguồn môi trường.

## 5. Động tác (clip có sẵn, agent không tự làm)

| ID | Clip | Ưu tiên |
| --- | --- | --- |
| E1 | Ra phép (gồng, vẽ, phóng), phóng tỏa | P1 |
| E2 | Trúng đòn, ngã, ngất, chết | P1 |
| E3 | Cúi lén (đứng, đi) | P1 |
| E4 | Đấm, đá, chém, đỡ, combo (cho cận chiến mới) | P1 |
| E5 | Vác người/xác, mang trứng, nhặt đồ | P1 |
| E6 | Lên/xuống ngựa, cưỡi; dáng đi của ngựa | P2 |
| E7 | Ăn, uống, nấu, chế tạo, dùng dụng cụ | P2 |
| E8 | Diễn hoảng sợ | P2 |
| E9 | Bộ động tác cho mèo (nếu Mèo mướp không dùng chung rig Humanoid) | P1 |

## 6. Âm thanh

| ID | Asset | Ưu tiên |
| --- | --- | --- |
| F1 | Không khí theo vùng: gió tuyết, rừng, đồng cỏ, sông | P1 |
| F2 | Nhạc nền: khám phá, căng thẳng, chiến đấu, cảnh mở đầu | P1 |
| F3 | Bước chân theo bề mặt (đã có 28 clip, cần kiểm tra đủ chưa) | P1 |
| F4 | Lửa cháy, băng nứt, nước, gió, đất (khớp VFX) | P1 |
| F5 | Tiếng Titan: bước, gầm, thở | P1 |
| F6 | Giọng ngắn của lính và dân (hô, hỏi, la hoảng) | P2 |

## 7. Giao diện

| ID | Asset | Ưu tiên |
| --- | --- | --- |
| G1 | Font viết tay cho tên game (đang thử Dancing Script) và font chuẩn cho chữ (đang thử Be Vietnam Pro), giấy phép dùng trong game | P1 |
| G2 | Bộ icon cắt nền thống nhất (sinh tồn, nguyên tố, vật phẩm, bản đồ) | P1 |
| G3 | Ảnh hoặc phim nền màn hình mở đầu | Tác giả tự chọn |

## Cách làm tiếp

1. Bạn trả lời Q1–Q3.
2. Lead cho tìm **3 lựa chọn cho mỗi mục P1**, kèm ảnh, giá, giấy phép, mức hợp URP; bạn chọn bằng mắt (giống lần chọn gói VFX).
3. Gói được duyệt mới tải về, đưa vào khu chơi, chụp ảnh trong game để bạn duyệt.
