# Danh sách VFX production

**Đã duyệt · 04/12/2026:** tác giả thấy V6 ổn và yêu cầu làm đầy đủ các VFX cần thiết; danh sách còn có thể thêm. Đang làm theo 3 nhóm: A (VX1–VX13), B (VX14–VX29), C (VX30–VX56). Danh sách này chỉ bắt đầu làm khi tác giả xem GIF V6 và **ưng chất lượng bản mẫu**. Trước mốc đó, mọi dòng dưới đây chỉ là kế hoạch.

## Chuẩn nghệ thuật cho mọi VFX

| ID | Chuẩn |
| --- | --- |
| C1 | **Theo hiện tượng, không theo chiêu** (W8). Lửa là lửa, dù đến từ nét vẽ, phóng tỏa, đuốc hay lửa trại. Mỗi hiện tượng làm một lần và dùng lại ở mọi nơi. |
| C2 | **Hợp với Realistic PBR, ánh sáng sáng và rực rỡ.** Chất liệu thật (lửa, khói, nước, băng, bụi) nhưng màu tươi và trong, không u tối. VFX phải nổi trên tuyết trắng, cỏ xanh và trời đêm. |
| C3 | **Đọc được như tín hiệu gameplay.** Người chơi nhìn là biết chuyện gì đang xảy ra và mạnh tới đâu. Mỗi nguyên tố có một ngôn ngữ màu và hình riêng, không lẫn nhau. |
| C4 | **Ba mức cường độ** (nhỏ, vừa, lớn) cho mỗi hiện tượng, cùng một bản. Độ lớn đi theo lượng mana hoặc lượng vật chất. |
| C5 | **Nhiều lớp**: lõi, phần phụ, hạt, ánh sáng, tác động lên bề mặt, dư âm. Theo phản hồi V5, một lớp là chưa đạt. |
| C6 | **Người khác thấy đúng điều luật thế giới cho phép.** VFX mà NPC nhìn thấy được (pháo sáng, lửa, khói) phải khớp với cái người chơi thấy. VFX chỉ dành cho người chơi (viền tàng hình của chính mình, gợi ý hướng dẫn) phải phân biệt rõ. |
| C7 | **Có vòng đời**: sinh ra, duy trì, tan đi, và để lại dấu khi luật thế giới có dấu (sạm cháy, vũng nước, sương đọng). |
| C8 | **Ngân sách**: chạy tốt trên máy tham chiếu RTX 3050 Laptop 4 GB, 1080p. Mỗi hiện tượng có mức gần/xa (LOD), giới hạn số hạt và số đèn. |

**Mức ưu tiên:** P1 cần cho bản nộp Chương 2 · P2 nên có trong bản nộp · P3 để sau.
**Cột "Mẫu":** V5/V6 là đã có bản mẫu trong VFXLab.

## 1. Nét vẽ phép (Q) theo nguyên tố

| ID | VFX | Người chơi đọc được gì | Ưu tiên | Mẫu |
| --- | --- | --- | --- | --- |
| VX1 | Nét vẽ đang vẽ (7 nguyên tố): dải nét + lớp phụ theo nguyên tố (tia lửa, mảnh băng, giọt nước, bụi đất, xoáy gió, quầng sáng, khói tối) | Đang vẽ nguyên tố gì, nét dài bao nhiêu | P1 | V5, V6 |
| VX2 | Nét hoàn thành → phép hình thành (nét "đông lại" thành vật chất) | Lúc phép thật sự ra đời | P1 | |
| VX3 | Nét bị hủy hoặc hết mana giữa chừng (nét vỡ, tan) | Vẽ hỏng, phí mana | P1 | |
| VX4 | Không khí thời gian chậm khi vẽ (lớp màu, viền màn hình nhẹ) | Đang ở trạng thái chậm | P1 | |
| VX5 | Ngắm, đặt, duy trì: điểm đặt, vùng ảnh hưởng, dòng mana nối tay với phép đang duy trì | Phép sẽ rơi ở đâu, còn đang giữ không | P1 | |

## 2. Hiện tượng của 7 nguyên tố

| ID | VFX | Người chơi đọc được gì | Ưu tiên | Mẫu |
| --- | --- | --- | --- | --- |
| VX6 | **Lửa**: thân lửa, lưỡi lửa, méo nhiệt, tàn lửa, tro, cột khói sáng từ dưới, ánh lửa chập chờn, vết sạm lan | Có lửa, nóng tới đâu, cháy lan hướng nào | P1 | V5, V6 |
| VX7 | **Băng**: băng đóng trên mặt nước, lớp sương giá bò trên bề mặt, tinh thể, hơi lạnh | Chỗ nào đã đóng băng, đi qua được không | P1 | V5 (sương) |
| VX8 | **Nước**: dòng nước có thân, bọt ở đầu, tia bắn khi va, vũng lan và gợn, nền tối ướt, sóng đẩy theo nét, hơi nước | Nước chảy đi đâu, chỗ nào ướt | P1 | V6 |
| VX9 | **Đất**: đất trồi lên, bụi và sỏi rơi, nứt nền, vụn khi sụp | Tường/khối đất mọc ở đâu, còn bền không | P1 | |
| VX10 | **Gió**: hình luồng gió qua bụi, lá, cỏ rạp, mảnh vụn bay | Hướng và sức gió | P1 | V5, V6 |
| VX11 | **Ánh sáng**: quả cầu sáng, quầng, ánh hắt lên xung quanh | Nguồn sáng, ai có thể thấy | P1 | |
| VX12 | **Bóng tối**: vùng tối mana thuần, mép khói tối, tan dần (không xóa dấu, mùi, tiếng) | Vùng tối ở đâu, còn bao lâu | P1 | |
| VX13 | **Tương tác giữa nguyên tố**: nước gặp lửa (hơi nước bùng), nước gặp lạnh (đóng vỏ băng), lửa gặp băng/tuyết (tan, hơi), gió thổi lửa (lửa ngả, lan) | Phép kết hợp ra kết quả gì | P2 | V6 (một phần) |

## 3. Phóng tỏa (Shift + Q + E)

| ID | VFX | Người chơi đọc được gì | Ưu tiên |
| --- | --- | --- | --- |
| VX14 | Lúc gồng: mana dồn quanh thân theo nguyên tố (NPC thấy được) | Sắp phóng, NPC có thể nhận ra | P1 |
| VX15 | Lửa tỏa: vòng lửa lan ra mặt đất | Phạm vi đốt | P1 |
| VX16 | Băng tỏa: sóng lạnh, mặt đất đóng sương | Phạm vi làm lạnh | P1 |
| VX17 | Gió tỏa: sóng đẩy hình vòng, bụi và vật bị hất | Phạm vi hất | P1 |
| VX18 | Đất tỏa: vòng tường đất trồi quanh thân | Vòng tường kín hay có khe | P1 |
| VX19 | Nước tỏa: nước dồn sang khoảng trống quanh thân | Nước chuyển đi đâu | P1 |
| VX20 | Ánh sáng tỏa: pháo sáng bắn lên trời, cháy sáng rồi rơi (nhìn thấy từ xa) | Tín hiệu, ai ở xa cũng thấy | P1 |
| VX21 | Bóng tối tỏa: áo tàng hình. Người khác không thấy gì; riêng người chơi thấy viền mờ của chính mình và thời gian còn lại | Đang tàng hình, sắp hết | P1 |

## 4. Môi trường và dấu vết

| ID | VFX | Người chơi đọc được gì | Ưu tiên | Mẫu |
| --- | --- | --- | --- | --- |
| VX22 | Lửa trại, đuốc, lửa nấu ăn: lửa nhỏ, khói, ánh sáng (lính thấy được khói và ánh lửa ban đêm) | Có người cắm trại, có thể bị lộ | P1 | |
| VX23 | Lửa hiệu và tù và của chốt lính: cột lửa và khói lớn thấy từ xa | Có báo động ở đâu (không rõ vì gì) | P1 | |
| VX24 | Khói các loại: khói lửa trại, khói nấu, khói cháy lớn; phản ứng theo gió | Khói từ đâu, gió hướng nào | P1 | V5, V6 |
| VX25 | Hơi nước, sương, hơi thở trong trời lạnh | Trời lạnh, nước nóng | P2 | V5 |
| VX26 | Trạng thái bề mặt: tuyết tan sẫm và bóng, sương trắng đọng, cỏ ướt, vết sạm cháy (ENV2) | Chỗ nào từng bị tác động | P1 | |
| VX27 | Dấu chân Tuxedo, lính, ngựa, The Blue trên tuyết, bùn, cát; độ mới của dấu | Ai đi qua, đi lâu chưa | P1 | |
| VX28 | Máu: tia máu khi trúng, giọt, vết trên đất, vệt kéo xác | Có người bị thương, xác bị kéo đi đâu | P1 | V5, V6 |
| VX29 | Bụi đất khi chạy, ngã, va mạnh | Hành động mạnh, tiếng động | P2 | |

## 5. Cận chiến và cơ thể

| ID | VFX | Người chơi đọc được gì | Ưu tiên |
| --- | --- | --- | --- |
| VX30 | Va chạm đòn đánh: nặng, theo chất liệu (thịt, giáp, gỗ, đá) | Trúng chỗ nào, giáp có đỡ không | P1 |
| VX31 | Ngã, gục, ngất (bụi, tuyết bắn lên) | Người đó đã gục | P2 |
| VX32 | Dấu phép trên người Tuxedo (Q1): lông đóng sương sau băng, khói sau lửa, ướt sau nước | Tuxedo mang dấu phép, NPC tinh ý có thể nghi | P2 |
| VX33 | Kiệt mana (Q2): hơi thở dốc, ánh mana yếu | Sắp hết mana | P2 |

## 6. The Blue, trứng và sinh vật

| ID | VFX | Người chơi đọc được gì | Ưu tiên |
| --- | --- | --- | --- |
| VX34 | Bước chân Titan: tuyết hoặc đất bắn, rung, bụi | Titan đang tới gần, nặng thế nào | P1 |
| VX35 | Đòn của Titan: va đập lớn, sóng bụi, mảnh vỡ | Vùng nguy hiểm | P1 |
| VX36 | Hơi thở và gầm của Titan (hơi lạnh, sóng âm nhìn thấy nhẹ) | Titan đang giận hoặc gọi | P2 |
| VX37 | Mùi trứng: gợi ý tinh tế khi người chơi có kiến thức về mùi (không phải luôn hiện) | Hướng mùi trứng, The Blue sẽ theo đâu | P2 |
| VX38 | Trứng: hơi ấm hoặc hơi lạnh quanh vỏ theo nhiệt độ thật | Trứng có đang ổn không | P2 |
| VX39 | Chim ăn xác bay vòng (hiệu ứng nhìn từ xa) | Có xác ở đó | P1 |
| VX40 | Dấu hiệu ma lực biến động: thú hung hăng hoặc to bất thường có dấu khác lạ tinh tế | Thế giới đang bất ổn | P3 |

## 7. Quả cầu, tin tức và truy nã

| ID | VFX | Người chơi đọc được gì | Ưu tiên |
| --- | --- | --- | --- |
| VX41 | Quả cầu trinh sát: lúc gọi, lúc bay, vệt bay, lúc tới nơi | Cầu đang đi đâu | P1 |
| VX42 | Quả cầu đưa tin của Mèo mướp: bay tới, mở thư | Có tin tới | P1 |
| VX43 | Vùng đồn và biểu tượng truy nã trên bản đồ, hiện/mờ theo độ chắc (UI, làm cùng HUD) | Đồn biết gì về mình | P1 |

## 8. Cảnh mở đầu và hướng dẫn

| ID | VFX | Người chơi đọc được gì | Ưu tiên |
| --- | --- | --- | --- |
| VX44 | Màn đen với gradient xám nhấp nháy rồi sáng dần | Tuxedo đang tỉnh lại | P1 |
| VX45 | Đá ma lực của Mèo mướp (phát sáng khi Tuxedo mượn ma lực) | Nguồn ma lực của cậu lúc này | P1 |
| VX46 | Gió của ông thầy thổi bay căn nhà; vòng phép gió dừng gió | Sức mạnh của pháp sư phương Bắc | P1 |
| VX47 | Phép gió của Mèo mướp kéo Tuxedo lại, neo đất | Mèo mướp giỏi | P1 |
| VX48 | Hiệu ứng [slow]: màn hình xám, nút bấm được làm nổi, đường nét đứt cho Q (làm cùng UI hướng dẫn) | Phải bấm gì, vẽ theo đâu | P1 |
| VX49 | Lửa bắn trúng ông thầy và phép nước dập ngay | Lần ra phép đầu tiên có hậu quả | P1 |

## 9. Trạng thái màn hình

| ID | VFX | Người chơi đọc được gì | Ưu tiên |
| --- | --- | --- | --- |
| VX50 | Bị bắt: màn hình xám dần, tỉnh trong lồng | Đã bị bắt | P1 |
| VX51 | Chết và hồi sinh: chuyển cảnh, thời gian trôi | Đã chết, thế giới đã tiến lên | P1 |
| VX52 | Bị đánh: chỉ báo hướng (đỏ đậm), rung nhẹ (W5) | Bị đánh từ đâu | P1 |

## 10. Thời tiết và bầu trời

| ID | VFX | Người chơi đọc được gì | Ưu tiên | Mẫu |
| --- | --- | --- | --- | --- |
| VX53 | Tuyết rơi, bão tuyết (giảm tầm nhìn) | Tầm nhìn của mình và của lính giảm | P1 | |
| VX54 | Mưa, giọt bắn, gợn trên vũng, mặt ướt | Mưa che tiếng và dấu | P2 | V5, V6 |
| VX55 | Sương mù thung lũng | Tầm nhìn giảm | P2 | |
| VX56 | Gió môi trường: cỏ, lá, tuyết bay | Hướng gió (ảnh hưởng mùi và tiếng) | P2 | |

## Quy trình

1. **Cổng duyệt:** tác giả xem GIF V6. Ưng thì danh sách này mở. Chưa ưng thì sửa bản mẫu trước.
2. **Làm theo nhóm:** P1 trước, mỗi nhóm có GIF ba mức cường độ trong VFXLab để tác giả duyệt.
3. **Đưa vào game:** mỗi hiện tượng đã duyệt được nối vào game qua một thư viện VFX theo hiện tượng (C1), rồi kiểm trong game ở tuyết, cỏ, đêm và cùng HUD.
4. **Đo chi phí** trên máy tham chiếu trước khi chốt (C8).

Điện tạm gác (W19), không có trong danh sách.
