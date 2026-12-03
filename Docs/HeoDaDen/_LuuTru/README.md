# HeoDaDen · Hồ sơ quyết định sáng tạo của tác giả

**Bản ngày 25/11/2026 (cập nhật hướng đồ họa ngày 01/12/2026).** Hồ sơ dành cho Lead (phiên Claude Code) và các agent nhận việc thiết kế, mỹ thuật, kỹ thuật hoặc kiểm thử. Dòng chỉ dẫn mới nhất của tác giả được ưu tiên tại chỗ có khác biệt. Tài liệu cũ vẫn lưu để truy nguồn. Tọa độ đề xuất, cách nối hai phân đoạn truyện và tính năng đang thảo luận cần giữ nguyên trạng thái cho đến khi tác giả chốt.

> **Cập nhật quyết định ngày 01/12/2026 (thay thế hướng `stylized` ngày 25/11/2026):**
> - **Đồ họa chuyển sang Realistic PBR:** Sử dụng model, vật liệu và bộ texture PBR chân thực (chấp nhận nguồn CC0/CC-BY đã kiểm định trong `SourceArt/Vendor/RealisticEnvironment/` như Poly Haven, AmbientCG, Sketchfab, BlendSwap) thay cho hình khối/bề mặt stylized.
> - **Ánh sáng giữ tinh thần sáng rực rỡ kiểu Genshin Impact (không u tối):** Trời ngày/xế/đêm trong trẻo, nguồn sáng trực tiếp rõ khối, bóng đổ giữ sắc độ bầu trời mát/ấm và độ đọc silhouette/gameplay rõ từ gần tới xa.
> - **Các quyết định gameplay & milestone giữ nguyên:** Bảy nguyên tố, cơ chế vẽ bằng `Q`, tương tác theo thuộc tính vật liệu, mana có thể tạo vật chất, cấu trúc 3 vùng ưu tiên và phạm vi M1 không thay đổi.

| Muốn xem | Tài liệu | Cách sử dụng |
| --- | --- | --- |
| Nhật ký quyết định gameplay | [Nhật ký theo hệ thống](GAMEPLAY_DECISIONS.md) | Tra quyết định có ngày, đề xuất của Lead và câu hỏi còn mở. |
| Thế giới và câu hỏi thiết kế của nhiệm vụ | [Thế giới và tuyến The Blue](WORLD_AND_MISSION.md) | Tra tiền đề, sinh thái, người thuê việc, thứ tự nhân chứng, điểm đổi mục tiêu và những ý tưởng còn mở. |
| Tác nhân, phép, ngựa và balo | [Gameplay handoff 26/11](../CreativeDirection/sources/HeoDaDen_Gameplay_Agent_Handoff.docx) · Phạm vi tích hợp (`TitanMissionImplementation.md`, không còn trong repo) | Tra mục đã duyệt, thông số thử và câu hỏi lore. Tác giả bổ sung động vật rơi thức ăn và vật phẩm để người chơi tự tiếp tế. |
| Bản vẽ thế giới từ trên cao | [Bản đồ quy hoạch](../CreativeDirection/WORLD_PLAN.png) · [Luận cứ và giả định](WORLD_PLAN.md) | Đọc hình dáng đảo, địa hình và hành lang nhiệm vụ. Các vị trí mới là phương án gửi tác giả duyệt. |
| Kinh đô Ánh Sáng | [Quy hoạch ba vòng](CAPITAL.md) · [Sơ đồ cận cảnh](../CreativeDirection/CAPITAL_PLAN.png) | Tra quan hệ cổng, hồ, chợ, cơ quan, khu sản xuất và hai thời kỳ kiến trúc. |
| Chuẩn hình ảnh | [Chín ảnh và tiêu chí đối chiếu](VISUAL_TARGETS.md) · [Cảnh mở đầu](../CreativeDirection/references/09-light-kingdom-opening.png) | Tra độ sáng, màu, chiều sâu, cách đáp ứng ánh sáng của vật liệu, bóng, trời, nước và khả năng đọc neon, phép, HUD trong cùng khung hình. |

## Điều phải mang theo từ lần bàn này

1. **Thế giới là một sandbox RPG chơi đơn.** Người chơi học các quy luật của ma pháp, dùng nét vẽ và vật chất để chiến đấu, xây dựng, sản xuất và thử nghiệm. Bài nộp tập trung vào một nhiệm vụ dài của Mèo Tuxedo. Không gian mở có giá trị khi người chơi đọc địa hình, chuẩn bị tiếp tế và đổi phương án sau những gì vừa quan sát được.
2. **Kinh đô mở đầu và dạy luật.** Cảnh 09 dẫn vào hub ba trạm và việc thu lịch trình NPC. Mèo mướp tìm Tuxedo, thử phép trinh sát và đưa cậu lên vùng băng. Tuxedo giấu trứng và dẫn The Blue từ xa qua Đồng Bằng Trung Tâm. Phần thưởng đã chốt là phép triệu hồi.
3. **Nguồn tin quyết định phản ứng.** Dấu vết và việc thấy Titan là hai mức bằng chứng. Tin từ lính dẫn tới tổng truy quét, còn tin của dân hoặc nguồn uy tín tạo áp lực dư luận. Lính phát hiện mở lựa chọn giết hoặc tha. Tha lính dẫn tới trận với Mèo mướp. Tiện nghi sinh tồn để lại tín hiệu hoặc tốn ma lực. Các nhánh và dữ liệu cần ghi ngay từ bản đầu đã có trong [quyết định A1–A6](WORLD_AND_MISSION.md).
4. **Chuẩn mỹ thuật ưu tiên Kinh đô, băng/tuyết và đồng cỏ.** Hiện trạng Meadow mới chứng minh được thay đổi bề mặt ở một ô đảo. **[Cập nhật 01/12/2026 — thay thế `ánh sáng stylized sáng trong` ngày 25/11]:** Đích đến là **model/material PBR chân thực kết hợp ánh sáng sáng trong rực rỡ kiểu Genshin Impact** (không u tối), hình khối và vật liệu đọc được từ gần tới xa, bóng có màu, trời và nước có chiều sâu. Núi lửa còn thuộc thế giới và nằm ngoài nhiệm vụ dự thi. Tác giả cho phép tự tìm/tải asset PBR hợp lệ và tạo material hỗ trợ khi bước vào sản xuất.
5. **Phạm vi hiện tại là nền thế giới.** Các hình kiến trúc và nhân vật là tư liệu để đọc ngôn ngữ sáng, bóng và vật liệu hoặc để dành cho giai đoạn sau. Đợt chuẩn hóa này kết thúc bằng tài liệu và bản vẽ quy hoạch. Các đầu việc dựng người, công trình, shader, terrain hay hệ thống gameplay sẽ do tác giả và Lead chốt riêng.

## Nguồn và cách cập nhật

- [Bản ZIP mô tả thế giới do tác giả gửi](../CreativeDirection/sources/HeoDaDen.zip) và [bản mô tả gameplay/ma lực](../CreativeDirection/sources/Core-Gameplay-Directive.txt) là bản nguồn dùng khi đối chiếu. [Thư mục PNG kiến trúc](../../../PNG/) chứa sáu ảnh đầu tiên của tác giả. Chín ảnh môi trường được giữ theo thứ tự gốc trong [references](../CreativeDirection/references/).
- **Đã chốt** là nội dung tác giả xác nhận. **Dự thảo của tác giả** là ví dụ hoặc khả năng tác giả muốn phát triển. **Đề xuất của đội** là cách bố trí, thể hiện hoặc kiểm chứng do Lead hoặc agent đưa ra. **Hiện trạng đã kiểm** phải gắn với bản chạy hoặc nguồn địa hình cụ thể.
- Khi tác giả thay đổi quyết định, Lead ghi ngày, điều gì thay đổi, nguồn nào được ưu tiên và tài liệu/bản đồ nào cần điều chỉnh. Sau đó đưa đúng nội dung vào brief của các việc liên quan.

- [Thông tin và phản ứng](INFORMATION_AND_REACTIONS.md): bảng gốc cho bản đồ người chơi và phản ứng NPC (lính, dân, Mèo mướp).
