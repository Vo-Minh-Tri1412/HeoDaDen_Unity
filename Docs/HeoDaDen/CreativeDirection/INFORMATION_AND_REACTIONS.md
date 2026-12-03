# Thông tin và phản ứng — bảng gốc (canon)

File này là **nguồn gốc** cho bài toán thông tin: bản đồ của người chơi và phản ứng của NPC. Game và các agent đọc theo file này. Quy ước:
- **Đã chốt** = tác giả đã đồng ý (kể cả mục tác giả không ghi gì khi được hỏi theo ID).
- **Đề xuất** = Lead đề xuất, chờ tác giả.
- Sửa ở đây trước, rồi mới sửa trong game.

Cập nhật: 03/12/2026. Nguồn: các trao đổi W21–W24 trong `.agents/plans/game-completion/tactical-design-notes.md`.

---

## 1. Bản đồ của người chơi — 5 trục (Đã chốt)

| Trục | Câu hỏi | Giá trị |
|---|---|---|
| **B1 Màu** | Đó là ai? | Trắng = Tuxedo và kế hoạch của mình · Xanh dương = đồng minh (Mèo mướp, ngựa) · Xanh lá = dân, NPC quen biết · Đỏ = lính · Tím = The Blue và trứng · Vàng nâu = con vật (**chỉ hiện khi đã có kiến thức về loài đó**) · Xám = chưa rõ |
| **B2 Kiểu nét** | Biết chắc tới đâu? | Liền = đang thấy tận mắt (mắt thường, cầu trinh sát; chỉ vị trí hiện tại) · Đứt = lịch hoặc kế hoạch dự kiến (thông tin điều tra ở kinh đô, tuyến Mèo mướp định đi) · Chấm = suy đoán, tin đồn · Kèm "?" = tình trạng không chắc |
| **B3 Độ mờ** | Biết từ bao giờ? | Vừa biết (rõ) · Đang cũ dần (mờ dần, hover hiện "thấy cách đây X phút") · Rất cũ (sau khi chết và thế giới tua thời gian) |
| **B4 Biểu tượng** | Đó là loại gì? | Người · Thú · Dấu vết (chân, khói, máu, xác) · Tín hiệu (pháo sáng) · Vùng (lục soát, tầm nhìn) · Gói tin |
| **B5 Gói tin** | Tin đã tới chưa? | Đang bay (quả cầu di chuyển, có thời gian còn lại) · Đã tới (nội dung hiện lên bản đồ, kèm thời điểm tới) · Mất hoặc bị chặn |

**Báo tin bằng quả cầu trinh sát (Đã chốt):** tin nằm trên quả cầu và chỉ tới nơi khi cầu bay tới. Áp dụng cho cả Mèo mướp → Tuxedo và Tuxedo → Mèo mướp.

**Công cụ bản đồ (Đã chốt):** bật/tắt lớp theo màu, nguồn tin, dấu vết · tra cứu NPC theo tên/nhóm · hover điểm trên tuyến hiện khoảng thời gian NPC ở đó · thanh kéo thời gian để xem lính sẽ ở đâu (chỉ cho tuyến đã biết lịch) · sổ ghi mọi thứ đã biết kèm nguồn và thời gian · vùng lục soát (mảng đỏ) · tầm nhìn lính đã quan sát (quạt mờ) · người đưa tin đã thấy (mũi tên đỏ + thời gian tới) · pháo sáng (biểu tượng tỏa sáng).

---

## 2. Phản ứng của NPC — các trục (Đã chốt)

| Trục | Nghĩa | Giá trị |
|---|---|---|
| **N1 Vai trò** | Họ là ai, biết gì | Lính tuần, lính chốt, trinh sát, người đưa tin, chỉ huy, các nhóm dân, Mèo mướp, thú |
| **N2 Điều đang gặp** | Thấy/nghe gì, gồm **biểu hiện của Tuxedo** (P1–P11) và các sự việc trong thế giới | Xem bảng P và các bảng theo vai trò |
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

---

## 4. Yếu tố đẩy thái độ lên/xuống (Đề xuất — ví dụ ban đầu)

| ID | Yếu tố | Tác động |
|---|---|---|
| Y1 | Đã biết có người chết (C2) | Người lạ: lên 1 nấc |
| Y2 | Một mình và trời tối | Lên 1 nấc |
| Y3 | Lần trước Tuxedo mua bán, cư xử đàng hoàng với họ | Xuống 1 nấc |
| Y4 | Thấy Tuxedo niệm phép (P4) | Nhảy thẳng lên Thù địch (**đã chốt**, canon) |
| Y5 | Có lệnh truy quét (C3) | Người lạ: lên 2 nấc |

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
| D7 | Lính hỏi "có thấy gì lạ không" | — | **Mặc định không kể về Tuxedo** (chỉ là người lạ), trừ khi có tương tác đặc biệt như Tuxedo tấn công NPC | Lính |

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

## 8. Chưa làm (cần nhập vai tiếp)

- Lính chốt, trinh sát, người đưa tin, chỉ huy.
- Các nhóm dân khác: tiều phu, thợ săn, học giả, người có uy tín.
- The Blue.
- Các mẫu hành vi con vật.
