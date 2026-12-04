# Giao diện và điều khiển

**Đã chốt · 02/12/2026.** Giữ diện mạo PlayerUI gốc, gồm bảng màu, khung vát, glow/gradient, biểu tượng, wordmark và ngôn ngữ bố cục. Nâng chuyển động, hover/nhấn, chuyển màn, độ rõ, âm báo, trải nghiệm và màn còn thiếu theo cùng phong cách. Bộ icon V2 đã được phép dùng. Tác giả tự viết prompt cho ảnh menu chính và màn tải. Chữ trong game dùng tiếng Anh qua bảng chuỗi để dịch sau. [Quy trình sáng tác](13-Quy-trinh-sang-tac.md)

## Hướng UI mới (tác giả · 04/12/2026, Lead thiết kế độc lập theo hướng này)

Tác giả: UI hiện tại cứng, cái gì cũng đóng khung nên giống bảng Excel; bảng màu quá nhiều làm rối. Thay quyết định 02/12 "giữ nguyên phong cách gốc": **được thiết kế lại phần nhìn**, nhưng **không bỏ hết hay giữ hết** — tùy từng thành phần, sao cho hợp gameplay và UX.

| ID | Nguyên tắc | Nội dung | Trạng thái |
| --- | --- | --- | --- |
| UI1 | Ba tầng quan trọng | **Sống còn** (máu, mana, đói, khát, lạnh, mệt; bản đồ nhỏ): luôn nổi bật, vẫn hiện khi tắt HUD. **Tình huống** (nhắc phím, nhiệm vụ, thông báo X3, chỉ báo hướng): hiện khi có chuyện rồi mờ đi. **Tra cứu** (túi đồ, bản đồ lớn, sổ ghi, sổ phép): chỉ khi mở. | Đã chốt · 04/12/2026 |
| UI2 | Khung có chọn lọc | Bỏ khung cho chữ, nút, nhiệm vụ, thông báo, nhắc phím: chữ và biểu tượng nằm trên màn hình, đọc được nhờ bóng hoặc quầng nhẹ. **Giữ khung** cho thứ cần ô trong các bảng tra cứu: túi đồ dạng lưới, trang bị, bảng kỹ năng, vòng Tab. Không có thanh phép thường trực trên HUD (UI11). Biểu tượng cắt nền (không ô nền) nhiều hơn. | Đã chốt · 04/12/2026 |
| UI3 | Tắt/bật HUD | Một phím tắt HUD. Khi tắt vẫn còn máu, mana, sinh tồn và bản đồ nhỏ. | Đã chốt · 04/12/2026 |
| UI4 | Bảng màu | Nền trung tính, nhạt. **Màu đậm chỉ dành cho thông tin quan trọng** (nguy hiểm, bị phát hiện, sắp chết, mục tiêu). Màu nhấn có thể đổi theo trạng thái, vùng hoặc tiến độ chơi. Giữ màu của đói, khát, lạnh, mệt (tác giả thấy ổn) nhưng **to hơn**. | Đã chốt hướng · 04/12/2026 |
| UI5 | Viền màu quanh màn hình | Tác giả thích lớp màu mờ quanh mép màn hình khi tung chiêu: không phải một vật thể rõ ràng, chỉ là không khí. Dùng chung "ngôn ngữ viền" này cho thông tin phụ: màu nguyên tố khi niệm phép; **viền cam ấm khi đang được sưởi**; viền xanh sương khi lạnh; viền tối khi đang lẩn trong bóng tối hoặc tàng hình; viền đỏ đập nhẹ khi máu thấp hoặc bị đánh (hướng đỏ đậm W5). Mỗi lúc chỉ một viền chính, ưu tiên theo mức nguy. | Đề xuất của Lead · 04/12/2026 |
| UI6 | Chữ | **Chỉ tên game dùng font viết tay** (hướng thử: Dancing Script). Mọi chữ khác dùng font chuẩn dễ đọc (hướng thử: Be Vietnam Pro). Game bằng tiếng Anh. Ảnh nền màn hình mở đầu tác giả chọn sau. [Bản thiết kế](https://claude.ai/artifact/FWXLmbxw8hLAxSAWFG4red) | Đã chốt · 04/12/2026 |
| UI7 | Nút | Nút vẫn là nút, nhìn là biết bấm được. Chỉ đổi kiểu cho nhẹ hơn: bỏ khung vát dày, dùng nền mềm hoặc trong mờ, bo nhẹ, có trạng thái rê chuột và nhấn rõ ràng (sáng lên, đổi màu, hơi phóng to). Riêng màn hình mở đầu là một dòng chữ không khung (UI8). | Đã chốt · 04/12/2026 |
| UI8 | Màn hình mở đầu | Đoạn phim kết thúc trên ảnh động hoặc ảnh tĩnh (tác giả làm sau). Chỉ một dòng kiểu "click to start" bằng font đẹp, không khung, cắt nền, nhấp nháy chậm, rê chuột thì mờ đi. Menu sau đó cũng là chữ. | Đã chốt · 04/12/2026 |
| UI9 | Giữ lại | Vòng chọn đồ bằng Tab; tô màu khi chọn phép trên thanh nhanh. | Đã chốt · 04/12/2026 |
| UI10 | Đang được sưởi | Khi đứng trong vùng sưởi của lửa: biểu tượng "ấm" cạnh chỉ số lạnh + viền cam (UI5), để người chơi biết chắc mình đang được sưởi. | Đã chốt · 04/12/2026 (tác giả: viền thể hiện đang sưởi là hợp lý, giữ) |
| UI11 | Clean UI, bỏ thanh phép thường trực | Không hiện thanh phép/nguyên tố cố định trên HUD (người chơi tự biết mình đang chọn gì); khi đổi hay dùng phép thì phản hồi ngắn theo tình huống (viền màu UI5). | Đã chốt · 04/12/2026 |
| UI12 | Trạng thái sinh tồn | Dùng lại kiểu hiển thị trạng thái cũ (tác giả thấy đẹp), chỉ làm dễ nhìn hơn. | Đã chốt · 04/12/2026 |
| UI13 | Nhắc tương tác | **Kiểu hiển thị** nhắc phím nổi cạnh vật (như chữ "E  …" trong concept vòng 1–2) là ổn. **Không có hành động "Warm up"**: chữ đó trong concept là sai ví dụ (xem luật sưởi ở Sinh tồn). Màn hình mở đầu và menu đúng hướng; font chỉnh sau. | Đã chốt · 04/12/2026 |
| UI14 | Túi đồ, cây kỹ năng, trang bị | Tính năng hiện tại đúng ý; chỉ làm lại cách trình bày cho bớt cứng. Ảnh concept túi đồ chỉ để tham khảo, không làm y hệt. | Đã chốt · 04/12/2026 |
| UI15 | Bản đồ 2D | Ưu tiên thiết kế: tinh gọn thay vì bản đồ địa lý chi tiết, vì rất nhiều trạng thái được quản lý trên đó (M1–M24, vùng đồn, gói tin…). Cần nhiều ảnh concept. | Đã chốt hướng · 04/12/2026 |
| UI16 | Bố cục HUD thường trực | **Máu và mana giữ như hiện tại ở góc trên trái. Các thanh sinh tồn (đói, khát, lạnh, mệt) chuyển lên góc trên phải. Bản đồ nhỏ ở góc dưới trái.** (Sửa 04/12/2026: bản trước ghi cả máu, mana lên góc phải là sai.) | Đã chốt · 04/12/2026 |
| UI17 | Biểu tượng bị truy | Khi Tuxedo đứng trong vùng của một đồn đang nghi hoặc biết về mình, hiện **hàng biểu tượng nhỏ thống nhất** (Titan, mặt người, đầu lâu… mờ hoặc rõ như bản đồ) ngay **dưới thanh máu và mana ở góc trên trái**, để người chơi biết mình đang bị nghi điều gì. | Đã chốt · 04/12/2026 |
| UI18 | Thoại | Thoại nằm ở **dưới màn hình**, né bản đồ nhỏ ở góc dưới trái. **Chỉ chữ ở dưới, không có bong bóng trên đầu NPC** (tác giả · 04/12/2026). Chữ nổi lên khi nói chuyện với NPC và menu vào game làm theo ảnh concept tác giả đã chốt hướng; làm xong phải chụp cho tác giả so. | Đã chốt · 04/12/2026 |
| UI19 | Bản đồ là ưu tiên | Bản đồ lớn (bốn tầm, thẻ rê chuột) phải **nối thẳng với hệ thống gameplay** và hoàn thiện sớm: nó giúp người chơi hiểu chuyện gì đang xảy ra, đồng thời giúp tác giả debug các hệ thống. | Đã chốt · 04/12/2026 |
| UI20 | Phong cách hình | **Theo ảnh A** của vòng concept 2 (`UI_Mockups/concepts-r2/*-A.png`): kính mờ, viền kim loại mảnh, mana như đá quý. **Font là tài nguyên thay được**: tác giả tự chọn lại font viết tay cho tên game và đổi chữ sau này mà không phải sửa code. | Đã chốt · 04/12/2026 |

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
