# Tiến độ HeoDaDen — "The Blue"

File này do Lead (Claude) cập nhật sau mỗi lần kiểm chứng kết quả. Bạn mở file này để biết đang tới đâu, không cần hỏi.
Cập nhật lần cuối: **04/12/2026 01:15**.

**Ký hiệu:** ✅ xong và đã kiểm chứng · 🔄 đang làm · 📝 đang thiết kế · ⏳ chờ (ghi lý do) · ⬜ chưa bắt đầu · 🙋 cần bạn quyết

## Cách làm mỗi hệ thống

Mọi hệ thống đều đi qua 6 bước theo [chuẩn thiết kế hệ thống](Engineering/SYSTEM_DESIGN_STANDARD.md):

1. **Thiết kế:** Codex viết tài liệu đủ 12 mục bắt buộc (mục đích gameplay, mô hình dữ liệu, luật, hợp đồng, dữ liệu authoring, vòng đời, lưu game, điểm nối, hiệu năng, chuyển đổi, test, câu hỏi cho bạn).
2. **Duyệt:** Lead kiểm theo checklist. Bạn trả lời những câu hỏi chỉ bạn quyết được.
3. **Hợp đồng:** viết interface và dữ liệu dùng chung trước, để nhiều phiên làm song song mà vẫn khớp nhau.
4. **Code song song:** nhiều phiên Codex, không mở Unity, kiểm bằng công cụ biên dịch riêng.
5. **Tích hợp:** một phiên duy nhất mở Unity, nối vào game và chạy toàn bộ test.
6. **Kiểm chứng và commit:** Lead đọc kết quả test và commit, sau đó **bạn chơi thử** ở các mốc chơi được.

## Mốc chơi được

| Mốc | Bạn chơi được gì | Trạng thái |
|---|---|---|
| **P0** | Sandbox hiện tại: lính và dân phản ứng, lén siết, mua bán, chim lộ xác | ✅ có thể chơi ngay (Boot → New Game) |
| **P1** | P0 + Tuxedo mới + nợ kỹ thuật đã trả + animation chuẩn | 🔄 Tuxedo đã là nhân vật mặc định, chơi thử được |
| **P2** | Vòng nhiệm vụ chính đầy đủ: lén lút, cận chiến, The Blue và trứng, ngựa trên khung mới, phép phóng tỏa | ⬜ |
| **P3** | P2 + Mèo mướp, kiến thức của người chơi, ngày đêm và thời tiết ảnh hưởng tầm nhìn | ⬜ |
| **P4** | Sandbox: khai thác, nấu ăn, chế tạo | ⬜ |
| **P5** | Hội thoại, nhiệm vụ phụ (cần thoại của bạn) | ⬜ |

## Giai đoạn 0 — Trả nợ kỹ thuật và nền tảng (ưu tiên trước)

| Việc | Trạng thái | Ghi chú |
|---|---|---|
| Kiểm toán nợ kỹ thuật toàn project | ✅ | 28 mục, 2 khẩn cấp (`debt-register.md`) |
| Trả nợ theo danh sách kiểm toán | 🔄 | DF1 xong một phần: lưu game v8 (commit 3f735b1f). PlayMode 56/58, còn 2 test reload mới bị lỗi |
| Gói Unity chính thức (Recorder, Animation Rigging, Profiler, AI Navigation) | ✅ | commit 05b4a8c5 |
| Tuxedo mới làm nhân vật mặc định | ✅ | commit 05b4a8c5 · 10 clip (đứng, đi, chạy, nước rút, nhảy, rơi, tiếp đất, đấm, ra phép, lăn né) · EditMode 319/319 · PlayMode 51/51. Còn thiếu clip nhặt đồ |
| **Hệ animation** (máy trạng thái, các lớp, IK, chuyển clip sang rig mới, mốc sự kiện) | 📝 | Codex ANIM-1. Nền cho lén lút, cận chiến, chế tạo, cưỡi ngựa |
| Ghi toàn bộ quyết định của bạn vào [nhật ký GDD](GDD/12-Nhat-ky-quyet-dinh.md) | 🔄 | Bản đầu ✅ (54 đã chốt, 12 đề xuất, 8 câu mở). Còn đối chiếu nguyên văn tin nhắn và thêm W12–W15 |

## Giai đoạn 1 — Vòng chơi chính

| Hệ | Trạng thái | Ghi chú |
|---|---|---|
| Lén lút (đối chiếu FS Stealth, bổ sung phần thiếu) | 📝 | Bảng so sánh xong, 5 khoảng trống ưu tiên: lịch đổi ca, ánh sáng và vật che, thẩm định theo bối cảnh, tiếng bước chân, chia người đi tìm. Astra đang viết thiết kế hoàn chỉnh (SD1) |
| Cận chiến nặng, chân thực (đấm, đá, chém, vật) | 📝 | Astra đang rà và hoàn thiện theo chuẩn (SD2) |
| Phép phóng tỏa (Shift+Q+E): pháo sáng, tàng hình, vòng tường đất… | 📝 | Astra thiết kế (SD3) |
| The Blue và trứng chuyển sang khung tác nhân | 📝 | Astra thiết kế (SD4) |
| Ngựa trên khung tác nhân (cưỡi, sợ, chở đồ, tự chạy) | 📝 | Astra thiết kế (SD4) |
| Trang bị trên mọi cơ thể (lính mặc giáp, ngựa đeo yên) | ⬜ | Bước 6 |
| Âm thanh theo hệ thống (bước chân theo bề mặt, tiếng động thành dấu vết) | ⬜ | |
| VFX hiện tượng trong game | 🔄 | V5 xong: màu ổn ở mức mẫu, còn quá ít lớp hiệu ứng → V6 làm nhiều lớp hơn và thêm nước (điện tạm gác). Trước đó: | Bạn: "đúng hướng nhưng chưa rực rỡ" → Codex V5 làm rực rỡ hơn trong VFXLab, xuất GIF trước/sau |

## Giai đoạn 2 — Bạn đồng hành và thế giới

| Hệ | Trạng thái | Ghi chú |
|---|---|---|
| Mèo mướp: lệnh, độ thiện cảm, báo tin qua bản đồ, trận đấu | 📝 | Astra thiết kế (SD5) |
| Kiến thức của người chơi (lịch đã học, tin cũ dần, sổ ghi) | ⬜ | |
| Ngày đêm và thời tiết ảnh hưởng tầm nhìn | ⬜ | Cần kiểm hiện trạng |
| Mô phỏng ngoài vùng đã tải | ⬜ | Bước 5 |

## Giai đoạn 3 — Sandbox

| Hệ | Trạng thái | Ghi chú |
|---|---|---|
| Khai thác và thu hoạch | ⬜ | |
| Nấu ăn, ăn uống | ⬜ | |
| Chế tạo | 🙋 | Cần bàn thiết kế với bạn |

## Giai đoạn 4 — Câu chuyện

| Hệ | Trạng thái | Ghi chú |
|---|---|---|
| Hội thoại (code) | ⬜ | Bạn viết lời |
| Nhiệm vụ phụ | ⬜ | |
| Kinh đô làm khu trung tâm | ⬜ | |

## Song song: môi trường và asset

| Việc | Trạng thái | Ghi chú |
|---|---|---|
| Đảo v005, hệ sinh thái, Megascans | 🔄 | **Từ 03/12 do Codex làm, Lead nhận.** Đợt sửa A–F (mặt đất chung, rừng theo địa hình, bìa rừng, lá, sương thung lũng, tuyết): Codex ENV1 đang làm |
| Asset phản ứng với mô phỏng (shader chung, nhãn vật chất) | 🔄 | Codex ENV2 |
| Gộp worktree, giải phóng ổ đĩa | ✅ | Ổ D còn 33 GB |

## Đã xong gần đây

| Ngày | Việc | Bằng chứng |
|---|---|---|
| 04/12 01:10 | Đợt 3: bản đồ kiến thức và sổ ghi (thanh kéo giờ), gói tin quả cầu, thông báo góc màn hình, hội thoại và mua bán, diễn hoảng sợ (F2), tiếng bước chân theo bề mặt mà lính nghe được | commit c60979e3 · EditMode 797/797 · PlayMode 80/81 · chưa chơi tay |
| 04/12 00:15 | Đợt 2 phần 2: cận chiến, phóng tỏa (có Nước, tàng hình, pháo sáng), lên/xuống ngựa, The Blue tìm trứng theo mùi, lệnh trinh sát của Mèo mướp | commit 6eb9e0bc · EditMode 711/711 · PlayMode 158/159 · chưa chơi tay |
| 03/12 23:00 | Tài liệu thiết kế dựng lại thành bộ GDD nhiều file, đủ bảng M, S, Sc, I | commit 8fbdecbe · [mục lục](GDD/00-Muc-luc.md) |
| 03/12 23:00 | Đợt 2 phần 1 (lính thấy, mua bán, đòn lính, quả cầu, lén siết) + hệ animation mới cho Tuxedo và lính | commit dad9a553 · EditMode 711/711 · PlayMode 148/149 (1 bỏ qua: cần bản bake v005) · chưa chơi tay |
| 03/12 23:00 | Săn và nấu (xẻ, nấu, ăn, chia cho Mèo mướp) — code xong, chưa nối vào sandbox | commit e7c9e3c5 |
| 03/12 23:00 | Thư của Mèo mướp, quả cầu bay, xử lý kết quả ở xa — code xong, chưa nối vào sandbox | commit 981ec776 |
| 03/12 | Tuxedo mới: remesh và rig bằng Meshy, hoàn thiện trong Blender, prefab Humanoid | commit 15533e2 |
| 03/12 | Đợt 1 tác nhân nối vào game (phản ứng theo trạng thái người chơi, tin tức, lịch, hành động, con vật, chỉ báo hướng, mua bán) | commit e947708 · EditMode 316/316 · PlayMode 50/50 |
| 03/12 | Gộp nhánh môi trường v005 | commit 77e9a822 |
| 03/12 | Thử VFX từ các gói đã chọn, 8 GIF | `.agents/plans/game-completion/vfx-lab/` |

## Đang chờ bạn 🙋

- Xem GIF VFX bản rực rỡ hơn (V5) khi xong.
- Duyệt Tuxedo khi có bộ bằng chứng trong game (T3: GIF, ảnh, checklist đo được).
- Bàn thiết kế chế tạo.
- Lời thoại, tiền tệ và giá, tên loài, điểm chuyển tin an toàn, thời hạn báo cáo của lính.
