# Giao diện và điều khiển

**Đã chốt · 02/12/2026.** Giữ diện mạo PlayerUI gốc, gồm bảng màu, khung vát, glow/gradient, biểu tượng, wordmark và ngôn ngữ bố cục. Nâng chuyển động, hover/nhấn, chuyển màn, độ rõ, âm báo, trải nghiệm và màn còn thiếu theo cùng phong cách. Bộ icon V2 đã được phép dùng. Tác giả tự viết prompt cho ảnh menu chính và màn tải. Chữ trong game dùng tiếng Anh qua bảng chuỗi để dịch sau. [Quy trình sáng tác](13-Quy-trinh-sang-tac.md)

## HUD và luồng màn hình

**Đề xuất · 02–03/12/2026.** Màn chơi luôn cho đọc máu, mana, thanh 7 nguyên tố + vật phẩm, mục tiêu ngắn, điểm ngắm và bản đồ nhỏ có giờ/thời tiết. Nhu cầu sinh tồn có trạng thái gọn và mở cảnh báo khi cấp thiết. Hiện nhắc phím khi có tương tác hợp lệ, đọc chuyển động/đòn của Titan, và hiện các trạng thái cưỡi, quả cầu, balo, vật cầm hay vẽ phép khi cần. Bảng túi, bản đồ lớn, sổ kiến thức, sổ phép, menu tạm dừng và cài đặt dùng cùng ngôn ngữ UI. Gói tin hiện trong lúc bay, nội dung hiện khi tới. Thông báo X3 ở góc màn hình sau sự cố đã xảy ra. [Bản đồ và kiến thức](06-He-thong/Ban-do-va-kien-thuc.md) · [Đề xuất HUD và luồng màn hình](../../../.agents/plans/game-completion/ux-spec.md)

## Chỉ báo hướng

| Vật người chơi thấy | Ý nghĩa · Đã chốt 03/12/2026, W5 |
| --- | --- |
| Trắng | Có người thấy Tuxedo bình thường. |
| Vàng | Có người nghi ngờ. |
| Đỏ | Người đó hoảng hoặc coi Tuxedo nguy hiểm. |
| Đỏ đậm, dày hơn | Tuxedo đang bị đánh, có hướng nguồn. |

NPC còn bộc lộ phản ứng bằng động tác. **Đề xuất.** Cung hiện ở mép màn hình theo hướng tác nhân, độ đầy theo mức phát hiện. Cung bị đánh lấy hướng cú đánh thật. Kiểm độ đọc khi HUD, neon và VFX cùng sáng. [Biểu hiện NPC](06-He-thong/Phan-ung-NPC.md)

## Phím và chế độ

| Việc | Phím hoặc nguyên tắc | Trạng thái |
| --- | --- | --- |
| Chọn và vẽ phép | 1–7 chọn nguyên tố, 8 vật phẩm, giữ Q và vẽ; có ngắm, đặt, duy trì. | Đã chốt · 02–03/12/2026 |
| Phóng tỏa | Chọn nguyên tố rồi Shift + Q + E. Lượt thi triển phải tránh nhầm với vẽ, chạy, tương tác. | Đã chốt · 03/12/2026 |
| Vòng nhanh trên người | Giữ Tab, rê chọn và thả dùng. Vòng bốn ô khi không đeo balo; thanh nhanh độc lập. | Đã chốt · 02/12/2026 |
| Diễn phản ứng P12 | Phím riêng đổi được. Phím mặc định còn mở. Hoảng sợ là tình huống đầu để thử tránh L3. | Đã chốt · 03/12/2026 về phím riêng |
| Tương tác | Chọn theo hướng nhìn, nhắc đúng động từ và phím người chơi đang gán. | Đã chốt · 02/12/2026 |
| Di chuyển và camera | WASD/chuột, Shift chạy, Space nhảy, chuột trái đánh, giữ chuột phải ngắm. | Đề xuất · 02/12/2026 |
| Tiện ích | E tương tác, F đặt phép, giữ R duy trì, giữ C điều khiển vật chất, G đặt đồ cầm. | Đề xuất · 02/12/2026 |
| Kế hoạch và ngựa | I túi/trang bị, K sổ phép, M bản đồ, V lên/xuống, Z tự đi waypoint và B cho balo. | Đề xuất · 02/12/2026 |
| Tay cầm và điều hướng | Gợi ý phím theo thiết bị, input theo chế độ chơi, khả năng đổi phím, nút quay về an toàn. | Đề xuất · 02–03/12/2026 |

Cần quyết định phím né, hiển thị số sát thương, font, phím diễn mặc định và cách đọc tàng hình trên thân người chơi. Các bố cục đo theo pixel và map tay cầm còn là tham khảo kỹ thuật. [Câu hỏi UX](11-Cau-hoi-mo.md#mỹ-thuật-ux-và-sản-xuất) · [Cấu hình phím đề xuất](../../../.agents/plans/game-completion/ux-spec.md)
