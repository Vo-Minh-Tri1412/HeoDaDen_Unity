# Cận chiến

## Mục đích trong gameplay

Đấm, đá, chém và vật có sức nặng chân thực. Đánh trực diện là một cách chơi. Gặp hai hoặc ba đối thủ đã nguy hiểm.

## Người chơi làm gì

Chọn hướng, đòn, thời điểm và khoảng cách, đọc lúc đối phương lấy đà, đỡ hoặc bị hụt. Có thể đánh thẳng, né, áp sát từ góc khuất hoặc rút.

## Luật

| ID | Luật | Trạng thái |
| --- | --- | --- |
| W14–W15 | Đòn thực sự trúng mới gây sát thương. Có hệ cận chiến cùng hệ lén lút. Cảm giác nặng và chân thực. | Đã chốt · 03/12/2026 |
| Pha đòn | Thử lấy đà, chạm, hồi thế rõ ràng, có cửa sổ đỡ/gạt/né. Quỹ đạo và điểm chạm quyết bộ phận, giáp theo vùng và góc cản. | Đề xuất · 03/12/2026 |
| Thể trạng | Tư thế, nền, tải, sức và thăng bằng ảnh hưởng cửa đòn và nguy cơ ngã. Đòn đánh và giáp áp tác dụng một lần trên lần chạm. | Đề xuất · 03/12/2026 |
| Hạ sống | Thử đòn đủ điều kiện giữ tối thiểu 1 HP trước chính cú đánh. Ngã, lửa và nước vẫn gây nguy hiểm. | Đề xuất · 03/12/2026 |
| Đọc động tác | Dùng sẵn clip, thử cùng cú đấm cho Tuxedo và lính, rồi cặp giữ/thả, chém và phản ứng. Bắt đầu ở góc camera chơi. | Đề xuất · 03/12/2026 |

## Thiết kế cận chiến theo vùng chạm (Lead · 04/12/2026)

**Ủy quyền của tác giả · 04/12/2026:** "càng làm chân thật và đa dạng trong chiến đấu được thì càng tốt", Lead tự quyết ba câu (sát thương theo vùng, đấm vào giáp, kiểu combo) theo khả năng của đội. Lead chọn hướng chân thật nhất, chia ba giai đoạn để mỗi giai đoạn chơi được.

**Hiện trạng (04/12/2026).** Bộ máy cận chiến trong code đã hỗ trợ vùng trúng gắn xương Humanoid, quỹ đạo đòn theo nhịp, cửa sổ ra đòn, hồ sơ giáp và đỡ. Nhưng dữ liệu đang nạp là bản tạm: đường đấm là đoạn thẳng cố định trước ngực, mục tiêu tính nguyên thân, chưa có giáp và đỡ. Vì vậy hiện tay chưa thật sự chạm mặt mới gây sát thương.

### Luật

| ID | Luật | Trạng thái |
| --- | --- | --- |
| CC1 | **Chỉ chạm thật mới tính.** Phần đánh (nắm đấm, bàn chân, gối, khuỷu, lưỡi hay cán vũ khí) là khối va chạm nhỏ bám theo xương trong clip động tác, chỉ bật trong cửa sổ ra đòn, quét từ vị trí nhịp trước tới nhịp này để không xuyên qua. Mỗi cú trúng một mục tiêu nhiều nhất một lần. | Lead chốt theo ủy quyền · 04/12/2026 |
| CC2 | **Thân bị đánh chia vùng theo xương:** đầu, cổ, ngực, bụng, lưng, cánh tay, cẳng tay và bàn tay, đùi, cẳng chân và bàn chân. Vùng chạm đầu tiên quyết định kết quả. | Lead chốt · 04/12/2026 |
| CC3 | **Vùng khác nhau thì cả sát thương lẫn phản ứng khác nhau.** Đầu: sát thương cao, choáng. Cổ: dễ bị khóa. Bụng: hụt hơi, chậm lại. Chân: loạng choạng, khuỵu gối. Tay đang đỡ: chịu đòn thay, bị gạt. Lưng: dễ ngã về trước. | Lead chốt · 04/12/2026 |
| CC4 | **Lực của đòn** lấy từ tốc độ và khối lượng của phần đánh ngay lúc chạm (trong clip) và kiểu đòn (đập hay cắt). Đòn hụt đà hoặc chạm sượt thì nhẹ. | Lead chốt · 04/12/2026 |
| CC5 | **Giáp theo vùng và theo chất liệu** (vải, da, xích, tấm). Giáp che vùng nào thì vùng đó cứng. **Tay không đánh vào giáp tấm gần như không gây sát thương máu**, chỉ truyền lực (có thể làm loạng choạng) và gây tiếng kim loại. Lưỡi cắt vào giáp tấm thì trượt. **Khe hở** (nách, khoeo, cổ, khe mũ) nhận đủ sát thương. Đấm giáp tấm làm Tuxedo đau tay một chút (mất sức bền). | Lead chốt · 04/12/2026 |
| CC6 | **Phản ứng nảy ra từ lực so với thăng bằng**, cùng tinh thần với luật gió: lực vượt sức đứng vững thì loạng choạng, khuỵu, ngã; nền trơn (băng) dễ ngã hơn; đứng sát mép thì có thể rơi. Không có ngưỡng cố định kiểu "trúng 3 đòn thì ngã". | Lead chốt · 04/12/2026 |
| CC7 | **Combo hai lớp.** Lớp 1, chuỗi bấm: mỗi đòn có một cửa sổ nối sang vài đòn tiếp theo theo phím và hướng (ví dụ thọc, đấm thẳng, móc). Lớp 2, đòn theo tình huống: trạng thái của đối thủ và môi trường mở ra đòn mới. Đối thủ choáng hoặc quay lưng: khóa cổ hạ gục không giết. Đang loạng choạng: quét chân, xô ngã. Sát tường: đập vào tường. Trên băng: làm trượt. Đang đỡ: đòn nặng hoặc túm để phá thế đỡ. Combo là **luật "trạng thái + phím → đòn"**, không phải chuỗi dựng sẵn. | Lead chốt · 04/12/2026 |
| CC8 | **Cùng luật cho mọi người.** Lính, Mèo mướp và Tuxedo dùng cùng bộ vùng, giáp và phản ứng; lính mặc giáp toàn thân, mũ kín (đã chốt asset) nên muốn hạ phải nhắm khe hở, làm ngã, khóa từ sau, dùng phép hay môi trường. | Lead chốt · 04/12/2026 |
| CC9 | **Hạ sống** giữ như đề xuất cũ: đòn đủ điều kiện để lại tối thiểu 1 HP; ngất là trạng thái trong thế giới (W, "Không giết"). | Đề xuất · 03/12/2026 |

### Giai đoạn

| Giai đoạn | Nội dung | Cần gì |
| --- | --- | --- |
| G1 Nền | CC1–CC6 với một cú đấm và một cú đá có sẵn: quét theo xương, vùng trúng, giáp theo vùng, phản ứng theo lực. Lab L1 hiện vùng chạm, lực, giáp, phản ứng. | Clip Humanoid đấm, đá, phản ứng trúng theo vùng, loạng choạng, ngã, đứng dậy |
| G2 Chuỗi | Lớp 1 của CC7: 3–5 đòn nối, cửa sổ nối, thế đỡ, né | Clip chuỗi đòn và đỡ |
| G3 Tình huống | Lớp 2 của CC7: khóa cổ, quét chân, đập tường, phá thế đỡ | Clip đòn cặp (hai người) |

Clip động tác lấy từ gói bên thứ ba; tác giả chọn nguồn. Kho Asset Store của tác giả hiện có "Human Basic Motions FREE" (Kevin Iglesias) và một gói của Explosive; chưa kiểm có đủ clip cận chiến.

## Phản ứng của thế giới

Đòn hụt, va chạm, tiếng kêu, máu và xác có thể khiến người khác biết. NPC phản ứng theo thể trạng, đồng đội và điều họ cảm nhận. Dấu máu có thể dùng lần dấu.

## Liên kết với hệ khác

[Khống chế và hành động](../06-He-thong/Hanh-dong-the-chat.md) · [Tiếng va](../06-He-thong/Am-thanh.md) · [Model và clip Tuxedo](../05-Nhan-vat/Tuxedo.md)

## Câu hỏi mở

**Phản hồi chơi thử 04/12/2026:** đòn đánh hiện quá đơn giản và không combo được. Cần thiết kế combo cùng tác giả trước khi làm.

Cần chốt clip tham chiếu, hạ sống ở mức nào, độ đọc máu, lựa đòn thấp/cao hoặc để quỹ đạo quyết. Mẫu đầu dùng quỹ đạo, một đòn đấm rồi một cặp giữ/thả.

## Tham chiếu kỹ thuật

[Thiết kế cận chiến](../../../../.agents/plans/game-completion/melee-combat-design.md) · [Chuyển động và đòn cặp](../../../../.agents/plans/game-completion/animation-system-design.md)
