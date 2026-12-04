# Bản đồ và kiến thức

## Mục đích trong gameplay

Trò chơi là một câu đố về thông tin và thời điểm. Bản đồ chứa gần hết những gì Tuxedo biết, nên đây là màn hình người chơi dùng nhiều nhất để lập kế hoạch. Bản đồ chỉ hiện điều nhân vật thực sự biết. Một chỗ trống trên bản đồ vẫn có thể có lính hoặc thú (W29).

Tác giả xếp bản đồ là phần quan trọng nhất của UI (04/12/2026). Tài liệu này ghi **toàn bộ tính năng** của bản đồ. Mọi ảnh concept, bản dựng UI và ca kiểm về bản đồ đều dựa vào đây. Các ảnh concept bản đồ ngày 04/12/2026 **không được duyệt**.

## Người chơi làm gì

- Mở bản đồ để biết mình, trứng, Mèo mướp, lính, dân và thú đang ở đâu, hoặc từng ở đâu.
- Phân biệt điều thấy tận mắt, lịch đã học, tin đồn và tin cũ.
- Đặt mốc, vạch đường, xem trước lính sẽ ở đâu vào một giờ nhất định.
- Theo dõi gói tin qua quả cầu.
- Biết từng đồn đang biết gì về mình.
- Tra sổ để xem tin nào đến từ đâu và từ lúc nào.

Muốn biết thêm thì phải tự đi tìm: dùng mắt, quả cầu, thư, tài liệu, lời kể.

## Nguyên tắc chung

| ID | Nguyên tắc | Trạng thái |
| --- | --- | --- |
| N1 | **Chỉ hiện điều Tuxedo biết.** Không có radar, không tự cập nhật vị trí của người đã khuất tầm nhìn. Bản đồ không thấy tương lai, trừ lịch và kế hoạch đã học (nét đứt). | Đã chốt · 03/12/2026 (W22, W29) |
| N2 | **Bản đồ trống không có nghĩa là an toàn.** | Đã chốt · 03/12/2026 (W29) |
| N3 | **Mọi tin đều có nguồn và tuổi.** Tin đến muộn vẫn giữ thời điểm quan sát gốc. Các nguồn khác nhau (tận mắt, lịch, lời đồn, thư) có thể mâu thuẫn; mỗi nguồn giữ riêng, không gộp làm một. | Đã chốt · 03/12/2026 |
| N4 | **Tinh gọn.** Nền địa hình đơn giản để các lớp trạng thái nổi bật. Ít chữ, đọc bằng màu, kiểu nét, độ mờ và biểu tượng. | Đã chốt hướng · 04/12/2026 (UI15) |
| N5 | **Một ngôn ngữ đọc cho mọi thứ.** Màu cho biết ai (B1), kiểu nét cho biết chắc tới đâu (B2), độ mờ cho biết tin cũ bao lâu (B3), biểu tượng cho biết là loại gì (B4). Bản đồ lớn, bản đồ nhỏ và sổ ghi dùng chung quy ước này. | Đã chốt · 03/12/2026 |
| N6 | **Không có hành động đặt sẵn.** Bản đồ không có nút kiểu "tới đây để làm X". Mốc và đường đi là do người chơi tự đặt. | Đã chốt · 04/12/2026 (theo nguyên tắc "luật thế giới, không kịch bản") |

## Ba dạng bản đồ

| ID | Dạng | Nội dung | Trạng thái |
| --- | --- | --- | --- |
| BD1 | **Bản đồ nhỏ** (góc dưới bên trái, UI16) | Luôn nổi bật và vẫn hiện khi tắt HUD (UI1, UI3). Hiện vị trí và hướng của Tuxedo, giờ và thời tiết. Cũng hiện những thứ đang ở gần: trứng, Mèo mướp, ngựa, mốc gần nhất, lính đang thấy tận mắt, vùng đồn đang đứng. Không hiện tin cũ hay tin đồn, để khỏi rối. | Đã chốt phần sống còn · 04/12/2026. Nội dung chi tiết: Đề xuất · 04/12/2026 |
| BD2 | **Bản đồ lớn** (phím M) | Đủ mọi lớp, mọi công cụ: lọc, tìm, kéo thời gian, sổ ghi, đặt mốc. Mở bản đồ lớn **dừng thời gian** của thế giới. | Đã chốt mở bằng M · 02/12/2026. Dừng thời gian khi mở: Đã chốt · 04/12/2026 |
| BD3 | **Chế độ gọn** (trong bản đồ lớn) | Chỉ giữ thứ thiết yếu để xem nhanh khi đang di chuyển: mình, trứng, Mèo mướp, mốc, tuyến định đi, lính đang thấy, vùng báo động. | Đề xuất · 04/12/2026 |

## Nền bản đồ

| ID | Nội dung | Trạng thái |
| --- | --- | --- |
| BD4 | Các mảng đơn giản cho tuyết, rừng, sông và hồ, vách núi, đường mòn, cầu, làng, đồn, các mốc địa danh đã biết. **Bỏ** đường đồng mức, tọa độ, thước tỷ lệ, chú thích sinh cảnh và số liệu kiểu "Mapped settlements" (C4). | Đã chốt hướng · 04/12/2026 |
| BD5 | Đường đi và cầu có thể đổi trạng thái theo luật thế giới (cầu bị phá, đường bị chặn). Bản đồ chỉ cập nhật khi Tuxedo biết, và ghi nguồn như mọi tin khác. | Đề xuất · 04/12/2026 |
| BD6 | Có hay không vùng chưa khám phá (sương mờ) cho những chỗ Tuxedo chưa từng đến hay chưa có bản đồ. | **Mở**: cần tác giả chốt |

## Cách đọc (quy ước chung)

| Trục | Câu hỏi | Giá trị | Trạng thái |
|---|---|---| --- |
| **B1 Màu** | Đó là ai? | Trắng = Tuxedo và kế hoạch của mình · Xanh dương = đồng minh (Mèo mướp, ngựa) · Xanh lá = dân, NPC quen biết · Đỏ = lính · Tím = The Blue và trứng · Vàng nâu = con vật (**chỉ hiện khi đã có kiến thức về loài đó**) · Xám = chưa rõ | Đã chốt · 03/12/2026 |
| **B2 Kiểu nét** | Biết chắc tới đâu? | Liền = đang thấy tận mắt (mắt thường, cầu trinh sát; chỉ vị trí hiện tại) · Đứt = lịch hoặc kế hoạch dự kiến (thông tin điều tra ở kinh đô, tuyến Mèo mướp định đi) · Chấm = suy đoán, tin đồn · Kèm "?" = tình trạng không chắc | Đã chốt · 03/12/2026 |
| **B3 Độ mờ** | Biết từ bao giờ? | Vừa biết (rõ) · Đang cũ dần (mờ dần, hover hiện "thấy cách đây X phút") · Rất cũ (sau khi chết và thế giới tua thời gian) | Đã chốt · 03/12/2026 |
| **B4 Biểu tượng** | Đó là loại gì? | Người · Thú · Dấu vết (chân, khói, máu, xác) · Tín hiệu (pháo sáng) · Vùng (lục soát, tầm nhìn) · Gói tin | Đã chốt · 03/12/2026 |
| **B5 Gói tin** | Tin đã tới chưa? | Đang bay (quả cầu di chuyển, có thời gian còn lại) · Đã tới (nội dung hiện lên bản đồ, kèm thời điểm tới) · Mất hoặc bị chặn | Đã chốt · 03/12/2026 |

### M1–M24 · Quy ước bản đồ của người chơi

W23 ghi nhận tác giả đồng ý với M1–M24. M6 áp dụng điều kiện kiến thức về loài theo sửa đổi của tác giả.

| ID | Mục | Nội dung | Trạng thái |
|---|---|---|---|
| M1 | Màu trắng | Tuxedo và kế hoạch của chính mình (điểm đánh dấu, tuyến định đi) | Đã chốt · 03/12/2026 |
| M2 | Màu xanh dương | Đồng minh: Mèo mướp, ngựa của mình | Đã chốt · 03/12/2026 |
| M3 | Màu xanh lá | Dân và NPC quen biết (lịch thu thập ở kinh đô) | Đã chốt · 03/12/2026 |
| M4 | Màu đỏ | Lính và thế lực nguy hiểm | Đã chốt · 03/12/2026 |
| M5 | Màu tím | The Blue và trứng | Đã chốt · 03/12/2026 |
| M6 | Màu vàng nâu | Con vật — **chỉ hiện khi người chơi có kiến thức về loài đó** (biết chúng sẽ làm gì) | Đã chốt (sửa theo tác giả) · 03/12/2026 |
| M7 | Màu xám | Chưa rõ là ai (nghe động, thấy bóng) | Đã chốt · 03/12/2026 |
| M8 | Nét liền, đậm | Đang thấy tận mắt (mắt thường, cầu trinh sát) — chỉ vị trí hiện tại, không biết tương lai | Đã chốt · 03/12/2026 |
| M9 | Nét đứt đều | Lịch hoặc kế hoạch dự kiến (thông tin kinh đô, tuyến Mèo mướp định đi) — biết tương lai nhưng có thể sai | Đã chốt · 03/12/2026 |
| M10 | Nét chấm | Suy đoán hoặc tin đồn — độ tin thấp | Đã chốt · 03/12/2026 |
| M11 | Dấu "?" cạnh nét | Tình trạng không chắc (vd Mèo mướp quá hạn báo tin) | Đã chốt · 03/12/2026 |
| M12 | Rõ nét | Vừa biết | Đã chốt · 03/12/2026 |
| M13 | Mờ dần + hover "thấy cách đây X phút" | Vị trí cuối cùng biết được, NPC có thể đã đi chỗ khác | Đã chốt · 03/12/2026 |
| M14 | Mờ hẳn kèm đồng hồ | Tin rất cũ (vd sau khi chết và thế giới tua thời gian) | Đã chốt · 03/12/2026 |
| M15 | Biểu tượng dấu vết | Dấu chân, khói, máu, xác đặt tại chỗ, kèm thời gian phát hiện | Đã chốt · 03/12/2026 |
| M16 | Vùng đỏ trong suốt, rìa nhấp nháy | Vùng lính đang lục soát / báo động | Đã chốt · 03/12/2026 |
| M17 | Hình quạt mờ | Tầm nhìn của lính (nếu đã quan sát kỹ) | Đã chốt · 03/12/2026 |
| M18 | Mũi tên đỏ + thời gian tới nơi | Người đưa tin đang chạy về đồn (nếu đã thấy) | Đã chốt · 03/12/2026 |
| M19 | Biểu tượng tỏa sáng | Pháo sáng / tín hiệu tại chỗ bắn | Đã chốt · 03/12/2026 |
| M20 | Bật/tắt lớp | Theo màu, nguồn tin, dấu vết (ẩn/hiện NPC) | Đã chốt · 03/12/2026 |
| M21 | Tra cứu | Tìm NPC theo tên/nhóm, bấm vào thì bản đồ nhảy tới | Đã chốt · 03/12/2026 |
| M22 | Hover điểm trên tuyến | Hiện khoảng thời gian NPC ở đó | Đã chốt · 03/12/2026 |
| M23 | Thanh kéo thời gian | Kéo tới giờ X để xem lính sẽ ở đâu — chỉ cho tuyến đã biết lịch (M9) | Đã chốt · 03/12/2026 |
| M24 | Sổ ghi | Danh sách mọi thứ đã biết kèm nguồn và thời gian | Đã chốt · 03/12/2026 |

## Danh mục tính năng

Mỗi tính năng dưới đây ghi rõ: bản đồ hiện gì, Tuxedo có tin đó từ đâu, người chơi thao tác thế nào. "Nhỏ" và "Lớn" cho biết tính năng có trên bản đồ nhỏ (BD1) hay bản đồ lớn (BD2).

### A. Tuxedo và kế hoạch của mình (trắng)

| ID | Tính năng | Hiện gì | Thao tác | Ở đâu | Trạng thái |
| --- | --- | --- | --- | --- | --- |
| BD10 | Vị trí của mình | Biểu tượng Tuxedo kèm hướng nhìn, luôn chính xác | Phím về vị trí mình trên bản đồ lớn | Nhỏ + Lớn | Đã chốt · 02/12/2026 |
| BD11 | Đặt mốc | Ghim trắng tại chỗ người chơi chọn | **Chuột trái** để đặt (C1). Có thể đặt nhiều mốc. Chọn mốc rồi xoá | Lớn (mốc gần hiện cả trên Nhỏ) | Đã chốt chuột trái · 04/12/2026. Số mốc tối đa: Mở |
| BD12 | Tuyến định đi | Nét đứt trắng nối các mốc theo thứ tự đặt | Tự hiện khi có từ hai mốc | Nhỏ + Lớn | Đề xuất · 04/12/2026 |
| BD13 | Đi theo mốc | Cưỡi ngựa theo waypoint (phím Z) | Bật hoặc tắt tự đi; ngựa hoảng thì tự đi bị ngắt | Lớn | Đã chốt ngựa theo waypoint · 02/12/2026. Phím Z: Đề xuất |
| BD14 | Ngựa | Vị trí ngựa (xanh dương) khi thấy hoặc khi nó đang đi theo mốc | — | Nhỏ + Lớn | Đã chốt · 03/12/2026 (M2) |
| BD15 | Ghi chú cho mốc | Một chữ hoặc biểu tượng ngắn người chơi tự gắn cho mốc ("đặt trứng", "chỗ phục") | Chọn mốc rồi chọn biểu tượng | Lớn | Đề xuất · 04/12/2026 |

### B. Trứng và The Blue (tím)

| ID | Tính năng | Hiện gì | Có tin từ đâu | Ở đâu | Trạng thái |
| --- | --- | --- | --- | --- | --- |
| BD20 | Trứng | Trứng tím **luôn hiện khi Tuxedo biết nó ở đâu**: đang mang, vừa đặt, Mèo mướp đang giữ, ở trong tổ. Nếu trứng bị di chuyển mà Tuxedo không thấy thì giữ vị trí cuối, mờ dần (M13) | Tận mắt, tự đặt, báo của Mèo mướp | Nhỏ + Lớn | Đã chốt · 04/12/2026 (C3, M5) |
| BD21 | Trứng gặp nguy | Cảnh báo trên bản đồ khi Mèo mướp báo trứng gặp nguy (T8) | Mèo mướp | Nhỏ + Lớn | Đã chốt · 03/12/2026 |
| BD22 | The Blue | Vị trí khi thấy tận mắt (nét liền). Khi khuất thì giữ vị trí cuối và mờ dần. Dấu chân lớn là dấu vết (BD60), không tự xác nhận là Titan | Tận mắt, dấu chân, báo của đồng minh | Nhỏ + Lớn | Đã chốt · 03/12/2026 |
| BD23 | Hướng đi của The Blue | Mũi tên tím theo hướng thấy nó đi lần cuối | Tận mắt | Lớn | Đề xuất · 04/12/2026 |

### C. Mèo mướp (xanh dương)

| ID | Tính năng | Hiện gì | Có tin từ đâu | Ở đâu | Trạng thái |
| --- | --- | --- | --- | --- | --- |
| BD30 | Vị trí Mèo mướp | Nét liền khi thấy tận mắt. Khi không thấy thì hiện vị trí theo báo cáo cuối, mờ theo tuổi | Tận mắt, gói tin quả cầu | Nhỏ + Lớn | Đã chốt · 03/12/2026 |
| BD31 | Việc đang làm | Nhãn ngắn cạnh biểu tượng: trinh sát, canh trứng, dọn thú… | Lúc giao việc, báo cáo | Lớn | Đã chốt · 03/12/2026 (T1) |
| BD32 | Tuyến cô định đi | Nét đứt xanh dương từ lúc nhận việc | Lúc giao việc | Nhỏ + Lớn | Đã chốt · 03/12/2026 (T1) |
| BD33 | Quá hạn báo tin | Dấu "?" cạnh tuyến khi tới giờ hẹn mà chưa có tin | Đồng hồ hẹn | Lớn | Đã chốt · 03/12/2026 (M11) |
| BD34 | Giao việc trinh sát | Người chơi đặt mốc (BD11) rồi giao việc cho cô. Cô có thể từ chối nếu tuyến quá nhiều lính hoặc cô thiếu mana (T1) | Mốc + lời nói | Lớn | Luật giao việc: Đã chốt · 03/12/2026. **Giao qua đâu (gặp mặt hay qua quả cầu, từ xa trên bản đồ được không): Mở** |
| BD35 | Thứ cô biết | Những gì cô báo về đều hiện lên bản đồ theo màu và kiểu nét thường, với nguồn ghi "Mèo mướp" | Gói tin | Lớn | Đã chốt · 03/12/2026 |

### D. Lính và đồn (đỏ)

| ID | Tính năng | Hiện gì | Có tin từ đâu | Ở đâu | Trạng thái |
| --- | --- | --- | --- | --- | --- |
| BD40 | Lính đang thấy | Nét liền đỏ, chỉ vị trí hiện tại | Tận mắt, cầu trinh sát | Nhỏ + Lớn | Đã chốt · 03/12/2026 (M8) |
| BD41 | Lịch tuần đã học | Nét đứt đỏ theo tuyến. Hover vào một điểm trên tuyến thì hiện khung giờ lính ở đó (M22) | Kiến thức từ kinh đô (có sẵn trong bản Chương 2) | Lớn | Đã chốt · 03–04/12/2026 |
| BD42 | Tin đồn về lính | Nét chấm đỏ | Lời dân, thư | Lớn | Đã chốt · 03/12/2026 (M10) |
| BD43 | Tầm nhìn của lính | Chỉ ở tầm chiến đấu (CĐ1), cho lính Tuxedo đang thấy. Không có ở tầm chiến lược và chiến thuật | Tận mắt | Lớn | Đã chốt · 03/12/2026 (M17) |
| BD44 | Vùng lục soát, báo động | Mảng đỏ trong suốt, rìa nhấp nháy | Tận mắt, nghe báo động, tin | Nhỏ + Lớn | Đã chốt · 03/12/2026 (M16) |
| BD45 | Người đưa tin | Mũi tên đỏ từ người đưa tin về đồn, kèm thời gian dự kiến tới. Chỉ có khi đã thấy anh ta | Tận mắt | Lớn | Đã chốt · 03/12/2026 (M18) |
| BD46 | Tín hiệu | Biểu tượng tỏa sáng tại chỗ bắn pháo sáng, đốt lửa hiệu hoặc thổi tù và. Chỉ cho biết "có báo động" và từ đâu (S3) | Thấy hoặc nghe | Nhỏ + Lớn | Đã chốt · 03/12/2026 (M19) |
| BD47 | **Vùng của từng đồn** | Mỗi đồn quản một vùng, vẽ bằng đường viền | Kiến thức sẵn có | Lớn | Đã chốt · 04/12/2026 |
| BD48 | **Truy nã theo đồn** | Hàng biểu tượng cho biết đồn đó biết gì: Titan (TN1), mặt người (TN2), đầu lâu (TN3). Mờ = đồn chưa chắc, rõ = đồn chắc chắn. Hiện **điều đồn thật sự biết**, kể cả khi Tuxedo không thấy người báo (giống GTA). Khi Tuxedo đứng trong vùng của đồn nào, biểu tượng của đồn đó hiện trên màn chơi | Luật nhận biết K của đồn | Lớn + màn chơi | Đã chốt cách hiện · 04/12/2026. Mức mờ/rõ TN1–TN3: Đề xuất · 04/12/2026 |
| BD49 | Hover vào vùng đồn | Hiện bảng "Đồn này biết: …" liệt kê từng điều đồn đã biết về Tuxedo | Như BD48 | Lớn | Đã chốt · 04/12/2026 |
| BD50 | Thư lấy được của lính | Nội dung thư cho biết lính **định làm gì tiếp** → hiện thành kế hoạch nét đứt đỏ, nguồn ghi "thư" | Thư (I3) | Lớn | Đã chốt · 04/12/2026 |

### E. Dân, NPC và thú

| ID | Tính năng | Hiện gì | Có tin từ đâu | Ở đâu | Trạng thái |
| --- | --- | --- | --- | --- | --- |
| BD55 | Dân và NPC quen | Xanh lá: vị trí khi thấy, lịch đã học (nét đứt, kèm khung giờ) | Tận mắt, lịch kinh đô (A2) | Nhỏ (khi thấy) + Lớn | Đã chốt · 03/12/2026 |
| BD56 | NPC gặp dọc đường | Ví dụ chỗ gặp Rich man (RM2) chỉ hiện sau khi đã gặp hoặc nghe kể | Gặp, lời kể | Lớn | Đã chốt · 04/12/2026 |
| BD57 | Thú | Vàng nâu, **chỉ hiện khi Tuxedo có kiến thức về loài đó** | Tận mắt + kiến thức loài | Nhỏ + Lớn | Đã chốt · 03/12/2026 (M6) |
| BD58 | Chưa rõ là ai | Biểu tượng xám ở chỗ nghe động hoặc thấy bóng | Nghe, thấy mờ | Nhỏ + Lớn | Đã chốt · 03/12/2026 (M7) |

### F. Dấu vết

| ID | Tính năng | Hiện gì | Có tin từ đâu | Ở đâu | Trạng thái |
| --- | --- | --- | --- | --- | --- |
| BD60 | Dấu vết | Biểu tượng dấu chân, khói, máu, xác ngay tại chỗ, kèm thời gian phát hiện | Tận mắt | Lớn | Đã chốt · 03/12/2026 (M15) |
| BD61 | Dấu của chính mình | Chỗ Tuxedo giấu xác hoặc để lại dấu mà người chơi biết. Giúp nhớ chỗ nào có thể bị lính phát hiện | Tự làm | Lớn | Đề xuất · 04/12/2026 |
| BD62 | Dấu chi tiết hết hạn | Dấu chi tiết bị bỏ khỏi bản đồ sau một thời gian, chỉ còn trong sổ ghi | — | Lớn | Số thử: dấu cũ sau 30 s, bỏ dấu chi tiết sau 120 s. **Mở** |

### G. Gói tin và quả cầu

| ID | Tính năng | Hiện gì | Thao tác | Ở đâu | Trạng thái |
| --- | --- | --- | --- | --- | --- |
| BD65 | Gói đang bay | Quả cầu di chuyển trên bản đồ, kèm thời gian còn lại. **Nội dung chưa hiện** khi gói chưa tới | — | Nhỏ + Lớn | Đã chốt · 03/12/2026 (B5, W24) |
| BD66 | Gói đã tới | Nội dung hiện lên bản đồ (vị trí, tuyến, thư, ảnh, phim), kèm thời điểm quan sát và thời điểm tới | Bấm vào để đọc thư hoặc xem ảnh | Lớn | Đã chốt · 03/12/2026 |
| BD67 | Gói mất hoặc bị chặn | Biểu tượng gói hỏng tại chỗ mất liên lạc | — | Lớn | Đã chốt · 03/12/2026 |
| BD68 | Cầu trinh sát | Trong tầm của cầu thì thấy như tận mắt (nét liền) | Thả cầu | Nhỏ + Lớn | Số thử: 500 m, 5 s. **Phạm vi và tốc độ: Mở** |

### H. Thời gian

| ID | Tính năng | Hiện gì | Thao tác | Ở đâu | Trạng thái |
| --- | --- | --- | --- | --- | --- |
| BD70 | Tuổi của tin | Rõ → mờ dần → mờ hẳn kèm đồng hồ. Hover vào thì hiện "thấy cách đây X phút" | Hover | Lớn | Đã chốt · 03/12/2026 (M12–M14) |
| BD71 | Thanh kéo thời gian | Kéo tới giờ X: lính và dân theo **lịch đã biết** dịch tới chỗ dự kiến. Thứ không có lịch đứng yên ở chỗ cuối, ghi rõ "không biết". Thả ra thì về giờ hiện tại | Kéo | Lớn | Đã chốt · 03/12/2026 (M23). Cách hiện thứ không có lịch: Đề xuất · 04/12/2026 |
| BD72 | Sau khi chết | Thế giới tiến thêm thời gian. Mọi tin trên bản đồ cũ đi đúng bằng ấy. Tin mới tới trong lúc đó hiện với đúng tuổi | — | Lớn | Đã chốt · 02/12/2026 |
| BD73 | Giờ và thời tiết | Giờ trong ngày và thời tiết hiện tại | — | Nhỏ + Lớn | Đã chốt · 02/12/2026 |

### I. Tra cứu và thao tác

| ID | Tính năng | Hiện gì | Thao tác | Trạng thái |
| --- | --- | --- | --- | --- |
| BD80 | Lọc lớp | Bật/tắt theo màu (ai), theo nguồn (tận mắt, lịch, đồn, thư, Mèo mướp), theo dấu vết, gói tin, vùng đồn | Nút lọc gọn trên bản đồ lớn | Đã chốt · 03/12/2026 (M20) |
| BD81 | Tìm | Tìm NPC theo tên hoặc nhóm; bấm vào kết quả thì bản đồ nhảy tới | Ô tìm | Đã chốt · 03/12/2026 (M21) |
| BD82 | Sổ ghi | Danh sách mọi điều đã biết, mỗi dòng có nguồn, lúc quan sát, lúc nhận. Bấm vào một dòng thì bản đồ nhảy tới ghim tương ứng, và ngược lại | Mở từ bản đồ lớn | Đã chốt · 03/12/2026 (M24) |
| BD83 | Tin mâu thuẫn | Hai nguồn nói khác nhau về cùng một người thì hiện cả hai, mỗi cái theo kiểu nét của nguồn mình. Sổ ghi đánh dấu là mâu thuẫn | — | Đã chốt · 03/12/2026 (N3). Cách đánh dấu: Đề xuất |
| BD84 | Zoom | Zoom sâu đủ để thấy từng người, zoom quanh con trỏ, có gán phím | Lăn chuột, phím | Đã chốt là lỗi cần sửa · 04/12/2026 (C2) |
| BD85 | Kéo bản đồ | Giữ và kéo để di chuyển bản đồ | Chuột | Đề xuất · 04/12/2026 |
| BD86 | Chú thích | Chú thích gọn cho màu, kiểu nét và biểu tượng. Mở hoặc đóng được, không chiếm chỗ thường trực | Nút | Đề xuất · 04/12/2026 |
| BD87 | Ít chữ | Không có dải hướng dẫn phím dài. Không đặt panel chồng lên nhau (C5) | — | Đã chốt hướng · 04/12/2026 |

### J. Liên kết với màn chơi

| ID | Tính năng | Nội dung | Trạng thái |
| --- | --- | --- | --- |
| BD90 | Thông báo X3 | Sau một sự cố thật (ví dụ NPC đã báo lính) thì hiện thông báo nhỏ, và bản đồ có ghim tương ứng | Đã chốt · 03/12/2026 |
| BD91 | Chỉ báo hướng | Mốc đang chọn hiện chỉ báo hướng trên màn chơi khi ở ngoài khung nhìn | Đề xuất · 04/12/2026 |

## Bốn tầm bản đồ

**Mục đích từng tầm: tác giả chốt · 04/12/2026.** Tính năng cụ thể trong từng tầm: Lead đề xuất · 04/12/2026, chờ tác giả góp ý.

Bản đồ lớn là **một bản đồ zoom liên tục**. Mở từ game (phím M) thì bản đồ bắt đầu ở tầm gần nhất quanh Tuxedo. Người chơi zoom ra dần để lên kế hoạch. Mỗi khoảng zoom là một tầm có mục đích riêng; chi tiết của tầm gần tự hiện dần khi zoom vào và tự gộp lại khi zoom ra. Góc bản đồ ghi tầm đang xem. Bấm một tin trong sổ ghi hoặc kết quả tìm thì bản đồ đưa tới đúng tầm của tin đó. Bản đồ nhỏ trên HUD là tầm thứ tư, tách riêng.

**Ảnh concept bốn tầm (04/12/2026, `UI_Mockups/map-four-scales/` và bản nháp):** tác giả thấy tương đối đúng ý, nhưng **không làm y hệt**: ảnh còn **quá nhiều chữ**. Khi làm thật, ưu tiên biểu tượng và thẻ khi rê chuột, chữ trên mặt bản đồ tối thiểu.

Luật đọc dùng chung cho mọi tầm (B1–B5, M1–M24): màu cho biết **ai**; **rõ = biết chắc, mờ = nghi ngờ, tin đồn hoặc tin cũ**; nét liền = đang thấy, nét đứt = lịch hoặc kế hoạch, nét chấm = tin đồn. Mọi thứ đều chỉ là điều Tuxedo biết (N1). Tin mới từ lần mở bản đồ trước được làm nổi để người chơi thấy ngay **có gì vừa đổi**.

### Tầm 1 · Bản đồ chiến lược (zoom xa nhất)

**Lúc dùng.** Tuxedo chuẩn bị một chặng: "Mình phải đưa The Blue qua cầu Bắc trước khi trời tối. Đi đường nào, xuất phát lúc nào?" Người chơi cần **mọi thông tin có thể ảnh hưởng tới chặng đường**, mỗi thứ kèm độ tin cậy.

| ID | Tính năng | Người chơi thấy gì | Rõ / mờ |
| --- | --- | --- | --- |
| CL1 | Kế hoạch của mình | Mốc và tuyến định đi. **Không ghi giờ dự kiến tới**: không thể biết chính xác lúc người chơi tới đâu, kể cả khi ngựa tự đi (tác giả · 04/12/2026) | Luôn rõ (là kế hoạch của mình) |
| CL2 | Lịch xuất hiện của NPC trên tuyến | Tuyến tuần, đường đi của dân và NPC theo lịch đã biết. **Ở chỗ tuyến của họ cắt tuyến của mình** (cầu, ngã ba, đèo) có nhãn khung giờ họ có mặt, ví dụ "14:00–14:20". Bản đồ không tự kết luận an toàn hay không; người chơi tự ước lượng lúc mình tới | Rõ = lịch đã kiểm chứng; mờ = lịch cũ hoặc một nguồn; nét chấm = nghe đồn |
| CL3 | Từng đồn: biết gì, nghi gì | Vùng của đồn, hàng biểu tượng truy nã (Titan, mặt người, đầu lâu…) và **mức cảnh giác** của đồn (bình thường, bất an, cảnh giác, truy quét). Rê vào vùng: thẻ chia hai phần **"Biết"** và **"Nghi"**, mỗi dòng có nguồn và lúc đồn biết | Biết = rõ; nghi = mờ |
| CL4 | Tin đang trên đường tới đồn | Người đưa tin Tuxedo đã thấy: mũi tên tới đồn và giờ dự kiến tới. Thẻ đồn ghi "sẽ biết thêm lúc 13:14: …" nếu Tuxedo biết nội dung | Rõ khi thấy tận mắt; mờ khi đoán |
| CL5 | Mèo mướp | Vị trí (hoặc chỗ báo tin cuối), **việc đang làm**, tuyến định đi, **giờ hẹn báo tin tiếp theo**, dấu "?" khi trễ hẹn | Rõ khi thấy hoặc vừa nhận tin; mờ theo tuổi tin |
| CL6 | The Blue và trứng | Vị trí hoặc chỗ thấy cuối, hướng đang đi, **đang làm gì nếu biết** (đi theo mùi trứng, dừng, nổi giận); trứng ở đâu, ai đang giữ | Rõ khi đang thấy; mờ theo tuổi |
| CL7 | NPC đặc biệt | Người giao nhiệm vụ, Rich man, thợ săn, thương nhân và các NPC đã gặp hoặc nghe nói: chỗ hay ở, lịch nếu biết | Rõ khi đã gặp; mờ khi chỉ nghe kể |
| CL8 | Pháo sáng, lửa hiệu, tù và | Chỗ phát, lúc phát, phát về hướng đồn nào. Không ghi lý do vì người thấy không biết lý do (S3) | Rõ khi tự thấy; mờ khi nghe kể |
| CL9 | Vùng lục soát, báo động | Vùng đang bị lục soát, lúc bắt đầu, đồn nào cử | Rõ khi thấy; mờ khi nghe |
| CL10 | Nhân chứng tiềm năng | Nhóm dân rời làng theo lịch (đi chợ, đi săn, đi lấy củi) và hướng họ đi. Dân thấy Titan hay thấy Tuxedo đều có thể đi báo | Như CL2 |
| CL11 | Bằng chứng mình để lại | Xác đã giấu, dấu chân Titan lớn, chỗ đánh nhau. Chỗ nào nằm trên tuyến tuần đã biết thì có dấu nhắc "có thể bị phát hiện lúc …" | Rõ (mình biết mình để lại gì) |
| CL12 | Tin đồn | Lời dân, thư: "nghe nói lính lục rừng phía Đông" là một vùng chấm mờ | Luôn mờ |
| CL13 | Gói tin qua quả cầu | Gói đang bay và giờ tới; gói đã tới (nội dung lên bản đồ); gói mất | Rõ |
| CL14 | Thời gian và ánh sáng | Giờ hiện tại, **giờ mặt trời lặn và mọc**, thời tiết hiện tại. Đêm làm đổi tầm nhìn của lính nên ảnh hưởng thẳng tới kế hoạch | Rõ |
| CL15 | Địa hình chiến lược | Đường, cầu (kể cả cầu đã gãy), đèo, chỗ lội sông, vách, rừng lớn, làng, đồn | Rõ khi đã thấy; mờ khi chỉ có trên bản đồ cũ |
| CL16 | Kéo thời gian | Kéo giờ thì nhóm lính, dân và người đưa tin theo lịch đã biết dịch tới chỗ dự kiến. Thứ không có lịch đứng yên và ghi "không biết" | Theo nguồn của lịch |

Ở tầm này lính và dân hiện theo **nhóm** (một biểu tượng cho một đội tuần, kèm số người nếu biết), không hiện từng người, không hiện hướng nhìn.

### Tầm 2 · Bản đồ chiến thuật (zoom vừa)

**Lúc dùng.** Tuxedo đã tới gần một khu nguy hiểm (quanh một đồn, một cây cầu có lính canh, một làng) và cần lên kế hoạch lén qua: "Đội tuần đi vòng này mất bao lâu, chỗ nào tối, chỗ nào có chỗ nấp?"

| ID | Tính năng | Người chơi thấy gì | Rõ / mờ |
| --- | --- | --- | --- |
| CT1 | Khu vực tuần tra | Vùng mỗi đội phụ trách và đường đi vòng, có giờ đi qua từng đoạn; lính đứng gác cố định | Như CL2 |
| CT2 | Từng nhóm lính | Vị trí cụ thể của từng nhóm, số người, **có giáp hay không**; chỗ thấy cuối kèm "thấy cách đây X phút" | Rõ khi đang thấy; mờ theo tuổi |
| CT3 | Trạng thái của NPC | Đang làm gì (tuần, gác, ăn, ngủ, đổi ca) và mức cảnh giác (bình thường, bất an, đang tìm) nếu Tuxedo đã quan sát hoặc biết theo lịch | Rõ khi quan sát; mờ khi suy theo lịch |
| CT4 | Địa hình để lén | **Chỗ nấp** (tảng đá, tường, rừng rậm), **chỗ sáng và tối** (lửa trại, đuốc, ban đêm), **nền ồn** (ván gỗ, băng), tuyết sâu dễ để dấu chân, lối hẹp, chỗ lội nước | Rõ khi đã thấy |
| CT5 | Dân, thú ở gần | Dân đang ở đâu, làm gì (nhân chứng); thú đã biết loài (nguy hiểm, hoặc dùng để đánh lạc hướng) | Như CT2 |
| CT6 | Dấu vết | Từng dấu: chân, khói, máu, xác, của mình và của người khác, kèm giờ phát hiện | Rõ khi mới; mờ theo tuổi |
| CT7 | Vùng lục soát chi tiết | Ranh giới và **hướng quét** của đội lục soát | Rõ khi thấy |
| CT8 | Mèo mướp và mốc | Tuyến chi tiết của cô, các mốc đã đặt để giao việc | Như CL5 |
| CT9 | Kéo thời gian | Như CL16 nhưng từng người: thấy đội tuần sẽ đứng đâu vào giờ X | Theo nguồn |

### Tầm 3 · Bản đồ chiến đấu (zoom gần nhất, kiểu bản đồ MOBA)

**Lúc dùng.** Tuxedo đang ở ngay giữa vùng có địch, đang lén hoặc đang đánh: "Tên nào đang ở đâu, đang nhìn về đâu, tên nào đang lao về phía mình?"

Ở tầm này bản đồ hiện **những gì Tuxedo đang nhận biết được ngay lúc này** (thấy hoặc nghe), nên mới có hướng nhìn và tầm nhìn của từng tên. Đây không phải radar: địch Tuxedo không thấy, không nghe thì chỉ còn chỗ biết cuối cùng.

| ID | Tính năng | Người chơi thấy gì | Rõ / mờ |
| --- | --- | --- | --- |
| CĐ1 | Địch đang thấy | Vị trí thật, **hướng mặt** và **quạt tầm nhìn** của từng tên | Rõ |
| CĐ2 | Trạng thái từng tên | Chưa biết gì, nghi ngờ, đang tìm, **đã phát hiện và đang tấn công mình** (có đường nối tới Tuxedo) | Rõ khi đang thấy |
| CĐ3 | Địch chỉ nghe thấy | Chấm xám ở hướng phát ra tiếng, độ xa ước lượng | Mờ |
| CĐ4 | Địch vừa khuất | Chỗ thấy cuối và hướng đi khi khuất, mờ dần nhanh | Mờ |
| CĐ6 | Địa hình chiến đấu | Chỗ nấp, độ cao, mép vách (gió có thể đẩy rơi), băng trơn, nước, vùng đang cháy hoặc đóng băng do phép | Rõ |
| CĐ7 | Đồng minh và mối nguy lớn | Mèo mướp, ngựa; The Blue khi ở gần (bước chân của nó cũng là mối nguy) | Rõ khi thấy |

### Tầm 4 · Bản đồ nhỏ trên HUD (kiểu FPS)

**Lúc dùng.** Liếc nhanh trong lúc di chuyển hoặc đánh, không mở gì: "Tên nào ở đâu quanh mình?" Bản đồ nhỏ nằm ở góc dưới trái (UI16), không quá to.

| ID | Tính năng | Người chơi thấy gì |
| --- | --- | --- |
| BN1 | Địch quanh mình | Chấm cho từng tên **đang thấy**, có hướng mặt; chấm đổi màu theo mức cảnh giác; tiếng động nghe được hiện thành chấm xám thoáng qua |
| BN2 | Hướng tới thứ quan trọng | Mũi tên ở mép cho trứng, Mèo mướp, mốc đang chọn khi chúng ở ngoài khung |
| BN3 | Vùng báo động | Khi Tuxedo đứng trong hoặc gần vùng lục soát |
| BN4 | Giờ và thời tiết | Dòng nhỏ dưới bản đồ |

Bản đồ nhỏ không hiện tin cũ, tin đồn hay lịch. Ở mọi tầm, Tuxedo chỉ là một chấm có hướng.

### Câu hỏi về bốn tầm

| # | Câu hỏi |
| --- | --- |
| Z-Q1 | Đã bỏ: không ghi giờ dự kiến tới của người chơi (CL1). |
| Z-Q2 | Đã chốt: mở bản đồ lớn thì thời gian dừng. |
| Z-Q3 | Đã bỏ: không có vòng tiếng động của chính mình. Tuxedo trên mọi bản đồ chỉ là một chấm có hướng (tác giả · 04/12/2026). |
| Z-Q4 | CT2: hiện "có giáp hay không" của từng nhóm khi đã quan sát? |

## Thẻ thông tin của từng đối tượng

**Nguyên tắc: tác giả chốt · 04/12/2026.** Mỗi đối tượng trên bản đồ có **đầy đủ thông tin**, nhưng chỉ hiện khi **rê chuột** vào (thẻ thông tin). Các trường **gắn với địa lý** (vị trí, tầm tuần tra, đường đi, chỗ hoạt động, hướng nhìn) thì vẽ thẳng lên bản đồ và **hiện tùy tầm bản đồ**. Các trường còn lại chỉ nằm trong thẻ, có ở mọi tầm.

**Danh sách trường và cách hiện: Lead đề xuất · 04/12/2026, chờ tác giả góp ý.**

### Luật chung của thẻ

| ID | Luật |
| --- | --- |
| TT1 | Thẻ chỉ ghi điều Tuxedo biết (N1). Mỗi trường có **độ tin** riêng: rõ = biết chắc, mờ = nghi, nghe đồn hoặc cũ. Rê vào một trường thì thấy **nguồn** (tận mắt, Mèo mướp, thư, lịch kinh đô, lời dân) và **lúc biết**. |
| TT2 | Trường chưa biết vẫn hiện, ghi **"chưa biết"** màu xám. Người chơi nhìn vào là thấy mình còn thiếu gì để đi trinh sát, hỏi dân hoặc giao Mèo mướp. |
| TT3 | Rê chuột: thẻ ngắn hiện cạnh đối tượng. Bấm: ghim thẻ lại để so hai đối tượng hoặc mở đủ mọi trường. Thời gian dừng khi mở bản đồ nên đọc thẻ không bị mất lượt. |
| TT4 | Ở tầm chiến lược, rê vào **một nhóm** (một đội tuần, một làng) thì thẻ tóm tắt cả nhóm và liệt kê từng người; bấm vào người nào thì mở thẻ người đó. |
| TT5 | Trường địa lý trong thẻ cũng ghi bằng chữ ("tuần cầu Bắc 14:00–14:20"); rê vào dòng đó thì phần tương ứng sáng lên trên bản đồ, kể cả khi tầm hiện tại không vẽ nó. |
| TT6 | Thẻ của đối tượng có thông tin **mới đổi** từ lần mở bản đồ trước thì đánh dấu trường vừa đổi. |

### Trường địa lý hiện theo tầm bản đồ

| Trường địa lý | Chiến lược | Chiến thuật | Chiến đấu | Bản đồ nhỏ |
| --- | --- | --- | --- | --- |
| Vị trí | Theo nhóm | Từng người | Từng người | Người đang thấy |
| Tuyến đi, tuyến tuần theo lịch | Tuyến của nhóm, khung giờ ở chỗ giao với tuyến mình | Từng tuyến, giờ từng đoạn | Đoạn trong khung | — |
| Tầm, khu vực tuần tra | Vùng của đồn | Vùng của từng đội | — | — |
| Chỗ hoạt động (gác, nghỉ, làm việc, khu săn) | Chỉ làng, đồn, khu săn lớn | Từng chỗ | Chỗ trong khung | — |
| Hoạt động đang làm | Biểu tượng nhỏ trên nhóm | Biểu tượng trên từng người | Biểu tượng trên từng người | — |
| Hướng mặt, tầm nhìn | — | — | Người đang thấy | Hướng mặt |
| Đường người đưa tin, gói tin | Mũi tên và giờ tới | Như chiến lược | Khi trong khung | Khi gần |

### Trường trong thẻ theo loại đối tượng

| ID | Đối tượng | Trường trong thẻ |
| --- | --- | --- |
| TT10 | **Lính** (tuần, chốt, trinh sát, người đưa tin, chỉ huy) | **Vai trò** và **thuộc đồn nào**; đi cùng mấy người. **Trang bị**: giáp (không, nhẹ, toàn thân, mũ kín), vũ khí (kiếm, giáo, cung), **mang tù và, pháo sáng hay lửa hiệu** (có báo động được không), mang đuốc, mang thư. **Tình trạng**: khỏe hay bị thương, một mình hay có đồng đội, đang gác, tuần hay nghỉ. **Cảnh giác** (C0–C3) và **thái độ với Tuxedo** (bình thường, chú ý, nghi ngờ, hoảng, thù địch). **Tính khí** (can đảm hay nhút nhát, kỷ luật hay lơ là) nếu đã biết. **Lịch**: ca trực, giờ đổi ca, **giờ báo cáo định kỳ** (vắng mặt lúc báo cáo là đồn cử người đi tìm). **Điều người này biết**: đã thấy Titan, đã gặp Tuxedo lúc nào. **Lần thấy cuối** và nguồn. |
| TT11 | **Đồn** | Tên đồn, chỉ huy, **quân số ước lượng**, mức cảnh giác, **"Biết"** và **"Nghi"** về Tuxedo (biểu tượng truy nã), các đội đang ở ngoài và đi đâu, giờ đổi ca, đồn có lửa hiệu hay tù và không, **tin đang trên đường tới** và giờ tới. |
| TT12 | **Dân** (tiều phu, thợ săn, đoàn buôn, học giả…) | Nghề, bán gì, **thái độ với Tuxedo**, **đã nghe tin gì** (về Titan, về "mèo đen trắng"), đã gặp Tuxedo chưa và lúc nào, **có uy tín không** (nhân chứng uy tín làm đồn tin ngay), tính khí, sẽ kể cho ai nếu thấy chuyện lạ, lịch rời và về làng. |
| TT13 | **NPC đặc biệt** (người giao nhiệm vụ, Rich man…) | Ai, quan hệ với Tuxedo, thỏa thuận đang có, chỗ và giờ hẹn, lần gặp cuối. Nội dung cốt truyện do tác giả viết. |
| TT14 | **Thú** (chỉ khi đã biết loài) | Loài, **đàn mấy con**, hiền hay hung hăng (ma lực biến động làm thú hung hơn), đang làm gì (ăn, ngủ, săn, di chuyển), **có lăn hay dời trứng không**, có theo mùi máu, ăn xác không, sợ The Blue. |
| TT15 | **Mèo mướp** | Việc đang làm, mốc được giao, **giờ hẹn báo tin tiếp theo**, tình trạng (khỏe hay bị thương), **mana ước lượng** theo lần báo gần nhất, đang ở với ngựa không, tin cuối cô gửi. Thiện cảm không hiện bằng số; người chơi cảm nhận qua lời và hành động của cô. |
| TT16 | **The Blue** | Đang làm gì (tìm trứng, nghỉ, đuổi, giận, canh tổ), đang theo **mùi trứng ở đâu**, mệt hay khỏe, bị thương không, hướng đi, lần thấy cuối. |
| TT17 | **Trứng** | Ai hoặc cái gì đang giữ (Tuxedo, yên ngựa, Mèo mướp, đặt trên đất, trong tổ), **nhiệt độ và độ tươi**, **mùi mạnh hay yếu** (The Blue lần theo được tới đâu), nguy cơ (lạnh quá, thú gần). |
| TT18 | **Ngựa** | Của ai, đang chở gì (trứng?), tải, sức, đang tự đi theo mốc hay đứng đợi, có đang hoảng không. |
| TT19 | **Dấu vết** | Loại (chân, khói, máu, xác, xác đã giấu), **của ai** nếu đọc được, mới hay cũ, lúc phát hiện, **nằm trên tuyến tuần nào** và có thể bị phát hiện lúc nào. |
| TT20 | **Tín hiệu** (pháo sáng, lửa hiệu, tù và) | Loại, lúc phát, phát từ đâu, phát về hướng đồn nào, ai có thể đã thấy hoặc nghe. |
| TT21 | **Gói tin** | Từ ai tới ai, lúc gửi, lúc tới hoặc thời gian còn lại, trạng thái (đang bay, đã tới, mất), nội dung khi đã tới. |
| TT22 | **Chỗ trên bản đồ** (cầu, đèo, khúc sông, khu rừng) | Tên, trạng thái (cầu gãy, băng chịu được sức nặng không, nước sâu), **ai qua đây lúc nào** theo các lịch đã biết, dấu vết gần đó. |

## Những điều bản đồ không làm

- Không hiện người, thú hay vật mà Tuxedo chưa biết.
- Không tự đi theo một người sau khi họ đã khuất tầm nhìn.
- Không cho biết lính hay dân sẽ làm gì, trừ khi đã học được lịch hoặc đọc được thư.
- Không có mốc nhiệm vụ tự đặt sẵn và không có nút hành động riêng cho từng chỗ.
- Không hiện nội dung gói tin trước khi gói tới.

## Phản ứng của thế giới

Tin cũ dần thì mờ đi và hiện tuổi. Tin đến muộn giữ thời điểm quan sát ban đầu. Dấu thấy tận mắt, lịch, lời đồn và thư có thể mâu thuẫn, mỗi thứ giữ nguồn riêng. Hồi sinh làm mọi thông tin cũ hơn.

## Liên kết với hệ khác

[Kênh nhận và chuyển](../06-He-thong/Thong-tin-va-tin-tuc.md) · [Lịch](../06-He-thong/Lich-sinh-hoat.md) · [Tin đính kèm thư](../06-He-thong/Hoi-thoai-va-thu.md) · [Truy nã và vùng đồn](../03-Nhiem-vu-The-Blue.md) · [Mèo mướp](../05-Nhan-vat/Meo-muop.md) · [Giao diện UI1–UI15](../08-Giao-dien-va-dieu-khien.md) · [Kiểm tra UX bản đồ (C1–C5)](../../UX_AUDIT_04-12.md)

## Câu hỏi mở

| # | Câu hỏi |
| --- | --- |
| Q1 | Có vùng chưa khám phá (sương mờ) không (BD6)? |
| Q2 | Giao việc cho Mèo mướp phải gặp mặt, hay giao được qua quả cầu, hay ngay trên bản đồ (BD34)? |
| Q3 | Số mốc tối đa (BD11) và có ghi chú cho mốc không (BD15)? |
| Q4 | Đã chốt 04/12/2026: mở bản đồ lớn thì thời gian dừng. |
| Q5 | Thời gian dấu chi tiết còn trên bản đồ, phạm vi và tốc độ quả cầu (BD62, BD68)? |
| Q6 | Lịch có sẵn trong bản nộp Chương 2 gồm chỉ giờ hay cả tuyến đi? |
| Q7 | Mức mờ/rõ của TN1–TN3 (đang là đề xuất). |

## Tham chiếu kỹ thuật

[Kiến thức, bản đồ, ngày đêm](../../../../.agents/plans/game-completion/knowledge-daynight-design.md) · [Gói tin và nguồn ghi nhận](../../../../.agents/plans/game-completion/tabby-letters-resolver-design.md)
