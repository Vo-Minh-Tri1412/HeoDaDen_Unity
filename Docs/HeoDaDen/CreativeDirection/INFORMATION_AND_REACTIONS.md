# Thông tin và phản ứng — bảng gốc (canon)

File này là **nguồn gốc** cho bài toán thông tin: bản đồ của người chơi và phản ứng của NPC. Game và các agent đọc theo file này. Quy ước:
- **Đã chốt** = tác giả đã đồng ý (kể cả mục tác giả không ghi gì khi được hỏi theo ID).
- **Đề xuất** = Lead đề xuất, chờ tác giả.
- **Mở** = câu hỏi thiết kế chưa chốt.
- Sửa ở đây trước, rồi mới sửa trong game.

Cập nhật ngày 03/12/2026 theo các lượt tác giả viết và ghi chép W21–W26 trong `.agents/plans/game-completion/tactical-design-notes.md`.

---

## 1. Bản đồ của người chơi — 5 trục (Đã chốt)

| Trục | Câu hỏi | Giá trị |
|---|---|---|
| **B1 Màu** | Đó là ai? | Trắng = Tuxedo và kế hoạch của mình · Xanh dương = đồng minh (Mèo mướp, ngựa) · Xanh lá = dân, NPC quen biết · Đỏ = lính · Tím = The Blue và trứng · Vàng nâu = con vật (**chỉ hiện khi đã có kiến thức về loài đó**) · Xám = chưa rõ |
| **B2 Kiểu nét** | Biết chắc tới đâu? | Liền = đang thấy tận mắt (mắt thường, cầu trinh sát; chỉ vị trí hiện tại) · Đứt = lịch hoặc kế hoạch dự kiến (thông tin điều tra ở kinh đô, tuyến Mèo mướp định đi) · Chấm = suy đoán, tin đồn · Kèm "?" = tình trạng không chắc |
| **B3 Độ mờ** | Biết từ bao giờ? | Vừa biết (rõ) · Đang cũ dần (mờ dần, hover hiện "thấy cách đây X phút") · Rất cũ (sau khi chết và thế giới tua thời gian) |
| **B4 Biểu tượng** | Đó là loại gì? | Người · Thú · Dấu vết (chân, khói, máu, xác) · Tín hiệu (pháo sáng) · Vùng (lục soát, tầm nhìn) · Gói tin |
| **B5 Gói tin** | Tin đã tới chưa? | Đang bay (quả cầu di chuyển, có thời gian còn lại) · Đã tới (nội dung hiện lên bản đồ, kèm thời điểm tới) · Mất hoặc bị chặn |

**Báo tin bằng quả cầu trinh sát (Đã chốt).** Tin nằm trên quả cầu và chỉ tới nơi khi cầu bay tới. Áp dụng cho cả Mèo mướp → Tuxedo và Tuxedo → Mèo mướp. Bản đồ hiện vị trí gói tin và cho biết nó đã tới người nhận chưa.

**Công cụ bản đồ (Đã chốt).** Bật/tắt lớp theo màu, nguồn tin, dấu vết · tra cứu NPC theo tên/nhóm · di chuột vào điểm trên tuyến hiện khoảng thời gian NPC ở đó · thanh kéo thời gian để xem lính sẽ ở đâu (chỉ cho tuyến đã biết lịch) · sổ ghi mọi thứ đã biết kèm nguồn và thời gian · vùng lục soát (mảng đỏ) · tầm nhìn lính đã quan sát (quạt mờ) · người đưa tin đã thấy (mũi tên đỏ + thời gian tới) · pháo sáng (biểu tượng tỏa sáng).

**X3 · Thông báo ở góc màn hình (Đã chốt — W25).** Hiện một thông báo ngắn sau mỗi sự cố nhỏ. Ví dụ, khi NPC báo tin cho lính canh xong, hiện «NPC đã báo cáo bạn với lính canh».

---

## 2. Phản ứng của NPC — các trục (Đã chốt)

| Trục | Nghĩa | Giá trị |
|---|---|---|
| **N1 Vai trò** | Họ là ai, biết gì | Lính tuần, lính chốt, trinh sát, người đưa tin, chỉ huy, các nhóm dân, Mèo mướp, thú |
| **N2 Điều đang gặp** | Thấy/nghe gì, gồm **biểu hiện của Tuxedo** (P1–P12) và các sự việc trong thế giới | Xem bảng P và các bảng theo vai trò |
| **N3a Cảnh giác chung** | Đang lo chuyện gì (do tin tức đã nhận) | C0 Bình thường · C1 Bất an · C2 Cảnh giác · C3 Truy quét |
| **N3b Thái độ với Tuxedo** | Nghĩ gì về người này (nhớ theo mô tả, không nhận mặt) | Bình thường · Chú ý · Nghi ngờ · Hoảng · Thù địch |
| **N3c Tình trạng bản thân** | Lúc này họ ra sao | Khỏe/bị thương · Một mình/có đồng đội · Ngày/đêm · Đang gác/tuần/nghỉ |
| **N4 Tính khí** | Khác biệt giữa từng người | Can đảm/nhút nhát, kỷ luật/lơ là — chỉ nắn phản ứng trong cùng một ô |

**Cách tính:** thái độ gốc → các yếu tố đẩy lên/xuống (mục 4) → tra bảng **biểu hiện × thái độ** của vai trò → tính khí nắn chi tiết.

---

## 3. Biểu hiện của Tuxedo mà NPC thấy được (Đã chốt)

| ID | Biểu hiện |
|---|---|
| P1 | Đi bình thường |
| P2 | Chạy, đi vội |
| P3 | Lén lút, núp |
| P4 | Đang niệm phép (nguyên tố nào) |
| P5 | Cầm vũ khí |
| P6 | Dính máu, bị thương |
| P7 | Đang vác người hoặc xác |
| P8 | Mang trứng lạ |
| P9 | Ở vùng cấm (chốt gác, doanh trại) |
| P10 | Đi đêm, không mang đèn |
| P11 | Đi cùng Mèo mướp hoặc cưỡi ngựa |
| P12 | Tuxedo diễn phản ứng (ví dụ hoảng sợ) |

Khi chỉ báo hướng chuyển vàng vì có người thấy Tuxedo cùng The Blue, người chơi có thể mở bảng phản ứng và chọn diễn hoảng sợ. NPC phải quan sát được biểu hiện này để nó ảnh hưởng đến cách họ đánh giá L3. Phím mở bảng chưa chốt (W26).

---

## 4. Yếu tố đẩy thái độ lên/xuống

Y1–Y3 và Y5 là ví dụ đề xuất. Y4 đã chốt cho lính tuần tra. Y6–Y7 minh họa quy tắc đã chốt rằng năng lực phép của Tuxedo có thể ảnh hưởng quyết định của Mèo mướp (W25). Mức tác động và điều kiện cụ thể còn mở.

| ID | Yếu tố | Tác động |
|---|---|---|
| Y1 | Đã biết có người chết (C2) | Người lạ: lên 1 nấc |
| Y2 | Một mình và trời tối | Lên 1 nấc |
| Y3 | Lần trước Tuxedo mua bán, cư xử đàng hoàng với họ | Xuống 1 nấc |
| Y4 | Lính tuần tra thấy Tuxedo niệm phép (P4) | Nhảy thẳng lên Thù địch (**đã chốt**), rồi chọn phản ứng theo mục 5 |
| Y5 | Có lệnh truy quét (C3) | Người lạ: lên 2 nấc |
| Y6 | Mèo mướp biết Tuxedo có đủ phép để tự lo | Cô có thể tin cậu hơn và chấp nhận đi xa hơn |
| Y7 | Mèo mướp biết Tuxedo có phép đất tạo chỗ trú | Cô có thể muốn ở gần cậu để có chỗ ngủ |

---

## 5. Lính tuần tra (Đã chốt — W21)

| ID | Lính gặp | Lính hiểu là | Lính làm gì | Báo cho ai |
|---|---|---|---|---|
| 1 | Dấu chân rất to | "Có con gì lớn đi qua" | Dừng xem, đi theo một đoạn | **Báo gấp ngay** |
| 2 | Quả trứng lạ | "Trứng lạ" | Gọi đồng đội tới xem; quay lại mà trứng mất thì kiểm qua rồi đi tiếp | Báo cuối ca như chuyện lạ |
| 3 | Tận mắt thấy The Blue | "Titan!" | Hoảng hoặc rút lui tùy tính khí, rồi chạy về báo | Về đồn hoặc đội tuần khác; tới nơi = truy quét |
| 4 | Tuxedo đi bình thường | "Người lạ" | Hỏi chuyện | Nhớ lần gặp, không báo |
| 5 | Tuxedo niệm phép | "Pháp sư lạ, nguy hiểm" | Rút vũ khí, gọi đồng đội, tấn công hoặc chạy đi báo | Đồng đội tại chỗ, rồi về đồn |
| 6 | Xác đồng đội | "Có kẻ giết người" | Báo động, tìm quanh | Về đồn; có thể dẫn tới truy quét |
| 7 | Pháo sáng | "Có ai phát tín hiệu" | Tới điều tra hoặc báo về tùy khoảng cách | Đồn gác |
| 8 | Khói hoặc ánh lửa ban đêm | "Có người cắm trại" | Tới kiểm tra nếu trong khu tuần | Báo cuối ca |
| 9 | Đồng đội lỡ hẹn báo cáo | "Có chuyện rồi" | Chỉ huy cử người đi tìm | Chỉ huy |

---

## 6. Dân thường — đoàn buôn đi đường lớn ban ngày (Đã chốt — W23)

| ID | Dân gặp | Dân hiểu là | Dân làm gì | Kể cho ai |
|---|---|---|---|---|
| D1 | Dấu chân rất to | "Dấu lạ, chắc thú lớn" | Sợ, đi nhanh hơn | Kể lại khi về thành, dạng tin đồn |
| D2 | Tận mắt thấy The Blue | "Quái vật khổng lồ!" | Hoảng loạn, chạy về thành | Người trong thành; đủ số nhóm = công chúng biết |
| D3 | Tuxedo đi bình thường | "Khách đi đường" | Chào hỏi, cho mua bán | Không báo ai, nhớ lần gặp |
| D4 | Tuxedo niệm phép | "Pháp sư lạ" | Sợ, ngừng bán, tránh xa | Kể với lính nếu gặp |
| D5 | Một xác người | "Có án mạng" | Bỏ chạy | Báo lính gần nhất |
| D6 | Pháo sáng | "Có chuyện gì đó" | Tò mò nhìn, không lại gần | Kể như chuyện lạ |
| D7 | Lính hỏi "có thấy gì lạ không" | Mặc định Tuxedo là khách lạ. Khi tin liên hệ Tuxedo với việc dẫn dụ lan vào thành, người đã nghe tin có thể thấy lần gặp đáng nói | Thường không kể về Tuxedo. Có thể kể nếu gặp tương tác đặc biệt như Tuxedo tấn công NPC, hoặc nếu tin đã nhận khiến lần gặp trở nên đáng ngờ | Lính |

---

## 7. Mèo mướp (Đã chốt — W24)

Cô mạnh, chiến đấu được; việc cô làm **tùy nhiệm vụ được giao**: canh trứng, dọn thú, thậm chí tiêu diệt lính nếu được lệnh. Tính cách và lời thoại thuộc tác giả.

| ID | Mèo mướp gặp | Cô làm gì | Báo cho Tuxedo |
|---|---|---|---|
| T1 | Được giao nhiệm vụ (trinh sát, canh trứng, dọn thú, diệt lính…) | Nhận, hoặc từ chối nếu tuyến quá nhiều lính hay ít mana | Tuyến định đi hiện nét đứt xanh dương |
| T2 | Thấy lính trên tuyến | Vòng tránh hoặc chờ, hoặc đánh nếu nhiệm vụ cho phép | Gửi vị trí lính bằng quả cầu |
| T3 | Bị lính phát hiện | Chạy về phía Tuxedo, trốn, hoặc chiến đấu | Đường của cô có "?"; tin đến muộn |
| T4 | Thấy The Blue lại gần | Giữ khoảng cách, theo dõi | Báo vị trí và hướng đi |
| T5 | Thấy Tuxedo giết lính | **Không bận tâm** | — |
| T6 | Tuxedo tha lính đã thấy The Blue | Quyết tâm làm nhiệm vụ → **trận đấu với cô** | Đối mặt trực tiếp |
| T7 | Thấy pháo sáng của Tuxedo | **Lập tức chạy tới, bất kể chuyện gì.** Tới nơi mà không có chuyện gì → **giảm thiện cảm** | — |
| T8 | Trứng gặp nguy | Báo động; ở gần thì tự ra tay | Cảnh báo trên bản đồ |
| T9 | Bị đưa vào chỗ nguy nhiều lần | Giảm thiện cảm, từ chối lệnh nhiều hơn | Phản ứng bằng lời |
| T10 | Ra ngoài tầm liên lạc hoặc quá hạn báo tin | Vẫn tự làm việc của mình | Đường của cô thành đứt khúc có "?" |

---

## 7b. Người đưa tin — cưỡi ngựa giữa các đồn (Đã chốt — W32)

| ID | Gặp | Hiểu là | Làm gì | Ghi chú |
|---|---|---|---|---|
| R1 | Nhận tin khẩn (thấy Titan, có người chết) | Phải về đồn/thành nhanh nhất | Phi ngựa theo đường chính, không dừng | Mục tiêu số một nếu người chơi muốn chặn tin |
| R2 | Người lạ đi đường (Tuxedo bình thường) | Không đáng dừng | Đi tiếp, có thể quát tránh đường | Mang tin khẩn thì không hỏi chuyện |
| R3 | Đường bị chặn (cây đổ, tường đất, sông dâng) | Trở ngại | Vòng đường khác, tin đến chậm hơn | Phép đất/băng làm chậm tin được |
| R4 | Bị tấn công / thấy nguy hiểm | Có kẻ muốn chặn tin | Thúc ngựa chạy hoặc quay về đồn gần nhất | Tin còn trên người nếu còn sống |
| R5 | Bị hạ (chết hoặc ngất) | — | Tin bị chặn; thư/lệnh có thể rơi ra, người chơi nhặt được | Lính phát hiện mất tích → lỡ hẹn báo cáo (ID 9) |
| R6 | Thấy The Blue trên đường | Tin còn khẩn hơn | Đổi hướng về nơi gần nhất để báo | |

## 7c. Chỉ huy đồn — nhận tin và ra quyết định (Đã chốt — W32)

| ID | Nhận được | Đánh giá | Quyết định |
|---|---|---|---|
| H1 | Báo cáo dấu chân rất to | Nghiêm trọng | Cử trinh sát xác minh, khu đó lên C1 |
| H2 | Báo cáo trứng lạ | Chuyện lạ | Ghi lại; nếu kèm tin dấu chân thì cử người kiểm tra |
| H3 | Lính tận mắt thấy Titan | Xác nhận | Truy quét, gửi người đưa tin báo thành và các đồn |
| H4 | Lính chết hoặc mất tích | Có kẻ địch | Lên C2, cử đội tìm; đủ ngưỡng (≈10 người, hoặc trong khung thời gian) thì truy quét |
| H5 | Tin "người lạ khả nghi" / mô tả "mèo đen trắng" | Tùy độ tin | Tăng mức K (K0–K3), truyền mô tả cho lính |
| H6 | Tin từ dân (uy tín thấp) | Chưa chắc | Cần **hai tin trùng nhau** hoặc một tin từ người uy tín mới hành động |
| H7 | Một đội không báo cáo định kỳ | Có chuyện | Cử người đi tìm |
| H8 | Thấy pháo sáng từ đồn | Tín hiệu lạ | Cử một toán nhỏ điều tra |

---

## 8. Bằng chứng Tuxedo dẫn The Blue

Tuxedo thường dùng trứng để dẫn The Blue và giữ khoảng cách. Dấu chân lớn, một quả trứng lạ và việc thấy Titan đều có thể dẫn đến báo tin theo bảng lính và dân. Tin về sự xuất hiện của Titan có hệ quả riêng theo [A3–A4](WORLD_AND_MISSION.md#a3--dẫn-dụ-bằng-trứng-và-thông-tin-mà-npc-có). Muốn quy việc dẫn dụ cho Tuxedo, nhân chứng cần thêm căn cứ về hành vi của cậu.

| ID | Ai đó thấy | Độ mạnh | Trạng thái |
|---|---|---|---|
| L1 | Tuxedo mang trứng chạy, The Blue đuổi theo sau | Rất mạnh, gần như xác nhận | Đã chốt |
| L2 | Tuxedo đặt trứng hay mồi xuống, sau đó The Blue tới đúng chỗ đó | Mạnh | Đã chốt |
| L3 | Tuxedo bị bắt gặp ở cùng The Blue mà **không có biểu hiện hoảng sợ**. Tuxedo không điều khiển The Blue | Vừa | Đã chốt. Diễn "hoảng sợ" (P12) giúp né L3 |
| L4 | Nhiều người, ở nhiều nơi, cùng kể "một con mèo đen trắng lạ" quanh chỗ Titan xuất hiện | Vừa, tăng dần khi càng nhiều tin trùng nhau | Đã chốt |
| L5 | Trinh sát thấy dấu chân mèo cùng tuyến với dấu chân Titan (chỉ trinh sát đọc được) | Yếu | Đã chốt |

Thứ bị truy là **một mô tả** (ví dụ "con mèo đen trắng, đeo balo"), không phải danh tính, vì lính không nhận ra mặt.

**Mức nhận biết của phe lính về "kẻ dẫn dụ"** (nằm ở chỉ huy, tăng khi bằng chứng được báo về) — Đã chốt:

| ID | Mức | Khi nào | Hậu quả |
|---|---|---|---|
| K0 | Không biết | Chưa có bằng chứng nào được báo về | Tuxedo chỉ là người lạ |
| K1 | Nghi có người liên quan | Một tin L3, L4 hoặc L5 | Lính được dặn để ý người lạ gần vùng có Titan |
| K2 | Nghi "con mèo đen trắng" | Nhiều tin trùng nhau, hoặc một tin L2 | Mô tả được truyền đi; lính gặp người khớp mô tả thì thái độ **lên 2 nấc** |
| K3 | Xác nhận kẻ dẫn dụ | Tin L1, hoặc tin L2 có người khác chứng thực | Gặp là tấn công hoặc bắt; lệnh truy quét nhắm vào Tuxedo. **Nhiệm vụ KHÔNG thất bại, chỉ khó hơn rất nhiều** (W27) |

Người chơi có thể chặn đường tin (hạ người đưa tin) hoặc tránh bị thấy cùng lúc với The Blue.

- Lính có thể truy quét vì tin Titan đã về tới nơi, dù họ chưa biết Tuxedo có liên quan. Một người thấy L3 có thể nghi Tuxedo và truyền mô tả «mèo đen trắng» qua báo cáo. Lính và dân không nhận ra cậu bằng mặt.
- Khi tin liên hệ Tuxedo với việc dẫn dụ lan vào thành, D7 thay đổi với những người đã nghe tin. Họ có thể kể lại lần gặp hoặc mô tả cho lính.

---

## 9. Trải nghiệm người chơi và phép của Tuxedo (Đã chốt — W25, W27)

| ID | Mục | Quyết định |
|---|---|---|
| X1 | Đọc được ý định NPC | Động tác, câu nói ngắn, cung màu chỉ báo hướng |
| X2 | Công cụ lập kế hoạch | Bản đồ có thanh kéo thời gian, lịch lính |
| X3 | Hậu quả thấy được | Sau mỗi sự cố hiện **cảnh báo nhỏ ở góc màn hình**, ví dụ "Một người dân đã báo về bạn với lính canh" |
| X4 | Nhịp căng và thả | Xen lúc căng (băng qua chốt) với lúc nghỉ (trại, nấu ăn) |
| X5 | Nhiều cách giải | Lén, đánh, phép, đánh lạc hướng, chờ thời |
| X6 | Áp lực thời gian và tài nguyên | Trứng cũ dần, mana, thức ăn, độ lạnh, thiện cảm Mèo mướp |
| X7 | Khám phá luật chơi | Học tập tính The Blue, con vật, lính; ghi vào kiến thức |
| X8 | Câu chuyện tự nảy sinh | Từ luật hệ thống |
| X9 | Hướng dẫn tự nhiên | Học ở kinh đô trước chiến dịch |
| — | Nhiệm vụ phụ | Có. Mỗi nhiệm vụ phụ **đổi thời gian lấy năng lực hoặc thông tin** (lịch tuần, công thức, cách thi triển, kiến thức về thú); nội dung do tác giả viết |
| Q1 | Dấu vết phép trên người | Lông đóng sương sau băng, mùi khói sau lửa, ướt sau nước; NPC tinh ý có thể nghi |
| Q2 | Kiệt mana thấy được | Thở dốc, loạng choạng; lính dám áp sát hơn |
| Q3 | Phép đang duy trì | Cầm lửa, tàng hình (tàng hình thật thì không ai thấy) |
| Q4 | Pháp sư phương Bắc nhận ra kiểu phép | Để sau |
| Q5 | Năng lực phép ảnh hưởng đồng đội | Ví dụ: đủ phép thì Mèo mướp tin hơn, chịu đi xa hơn; có phép đất dựng chỗ trú thì cô muốn ở gần để có chỗ ngủ |
| P12-phím | Bảng phản ứng (diễn) | **Phím riêng, không chung với Tab**, đổi được trong cài đặt phím |

## 10. Câu hỏi còn mở

- Các phản ứng diễn khác của Tuxedo ngoài "hoảng sợ" là gì? Phím mặc định cụ thể?
- Năng lực phép ảnh hưởng quyết định của Mèo mướp ở ngưỡng nào? Quả cầu có tầm, tốc độ và giới hạn truyền tin thế nào?
- Lính chốt, trinh sát, người đưa tin, chỉ huy và các nhóm dân như tiều phu, thợ săn, học giả hay người có uy tín phản ứng ra sao? Cần nhập vai tiếp The Blue và các loài thú nào?
