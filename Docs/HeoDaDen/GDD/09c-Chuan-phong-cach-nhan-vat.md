# Chuẩn phong cách nhân vật

**Đã chốt hướng · 04/12/2026 — hướng C:** dáng và biểu cảm kiểu hoạt hình 3D, chất liệu chân thực. Mốc là **Tuxedo** (`SourceArt/Tuxedo/Audit/01-poses.png`, `04-face.png`, `06-outfits.png`). Môi trường vẫn realistic PBR, ánh sáng sáng và rực rỡ (09-Hinh-anh-VFX-am-thanh.md); nhân vật dùng cùng ánh sáng đó.

## Hình dáng (lấy từ Tuxedo)

| ID | Chuẩn |
| --- | --- |
| PC1 | Thú nhân hóa đứng hai chân, tỷ lệ gọn, dáng thon, đường nét đơn giản và dễ đọc từ xa. |
| PC2 | Đầu thú rõ chất loài, mắt to, giàu biểu cảm; khuôn mặt mang **cá tính** của nhân vật, không phải mặt thú chụp ảnh ghép lên thân người. |
| PC3 | Tay là **bàn tay thú có lông** (như găng tròn của Tuxedo), không bao giờ là tay người da trơn. Chân là bàn chân thú. |
| PC4 | Không đuôi (theo quyết định Tuxedo 03/12), trừ khi tác giả nói khác cho một nhân vật. |
| PC5 | Tư thế chuẩn chữ A, gối gập về trước như người, đủ khớp để rig **Humanoid**. |
| PC5b | **Tuxedo là chuẩn dáng người cho mọi nhân vật** (tỷ lệ thân, độ dài và độ dày tay chân, khớp, dáng đứng), để dùng chung bộ xương và clip động tác. Nhân vật khác chỉ khác bộ lông, gương mặt, trang phục và chênh nhẹ chiều cao. Mèo mướp vòng 4 bị loại vì dáng không giống Tuxedo (mũm mĩm, hông to). Bỏ đuôi trong ảnh Tuxedo khi dùng làm mốc. | Đã chốt · 04/12/2026 |

## Chất liệu (phần "chân thực" của hướng C)

| ID | Chuẩn |
| --- | --- |
| PC6 | Lông có độ dày, chải theo hướng, có vằn/đốm thật của loài; không phẳng như nhựa. |
| PC7 | Vải có vân dệt, da có vết mòn, kim loại có trầy xước; PBR đầy đủ. |
| PC8 | Màu trên thân giữ đúng màu loài; màu nhấn để phân vai nằm ở trang phục và phụ kiện. |

## Cách làm

| ID | Chuẩn |
| --- | --- |
| PC9 | **Thân gốc riêng, trang phục riêng** (như Tuxedo). Concept thân gốc trước, các bộ đồ sau. |
| PC10 | Vai trò nhìn là biết: lính (giáp, vũ khí, màu phe), dân (đồ thường theo nghề), đồng hành (màu riêng). |
| PC11 | Mỗi lần làm concept phải **gắn ảnh tham chiếu thật** (ảnh Tuxedo làm mốc phong cách, ảnh tác giả cho khuôn mặt) và báo đã gắn ảnh nào. |

## Sinh vật lớn (The Blue)

Cùng hướng C: khối hình lớn, rõ, dễ đọc; da và chất liệu chân thực (sần như đá núi lửa, vỏ cây cổ thụ). Cảm giác tác giả muốn: **sừng sững, uy nghi, nặng nề, như một ngọn núi sống**, đầu nhỏ so với thân (04/12/2026: The Blue vòng 4 bị loại vì **chưa ra ngọn núi sống**, thành quái vật cơ bắp), đứng giữa thời tiết dữ dội. Ảnh tham khảo cảm giác của tác giả chỉ để hiểu ý, **không sao chép** sinh vật của thương hiệu khác (không gai lưng đặc trưng, không khuôn mặt, không luồng thở của chúng). Hai chân, không đuôi, tay ngắn ôm trứng trước ngực (03/12–04/12).

## Việc kéo theo

Tuxedo giữ hình dáng; khi làm nhân vật tiếp theo, đối chiếu và nâng chất liệu lông/vải của Tuxedo cho cùng chuẩn PC6–PC7 (Đề xuất).

## Concept đã duyệt

| Nhân vật | Phương án | Trạng thái |
| --- | --- | --- |
| Mèo mướp | Vòng 5, thân phương án 1, mặt phương án 1 (`SourceArt/Characters/Concepts/round-5/Tabby/option-1/`) | Đã duyệt · 04/12/2026 |
| The Blue | Vòng 5, phương án 1 (`SourceArt/Characters/Concepts/round-5/TheBlue/option-1/`) | Đã duyệt · 04/12/2026 |

Bước tiếp: Meshy (smart topology, chữ A) rồi Blender, đạt chuẩn Humanoid như Tuxedo (PC5b).
