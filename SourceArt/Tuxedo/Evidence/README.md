# Tuxedo trong TheBlueSandbox

Gói này giúp duyệt dáng, mặt, chuyển động và mức sẵn sàng để thay avatar trong game. Hai clip địa hình dùng camera sau lưng của game. Các đoạn quay cận dùng camera đặt riêng dưới ánh sáng của sandbox.

| Cảnh | GIF | MP4 |
| --- | --- | --- |
| Xoay 360° | [GIF](GIF/01-turntable.gif) | [MP4](Video/01-turntable.mp4) |
| Đứng nghỉ | [GIF](GIF/02-idle.gif) | [MP4](Video/02-idle.mp4) |
| Đi bộ | [GIF](GIF/03-walk.gif) | [MP4](Video/03-walk.mp4) |
| Chạy | [GIF](GIF/04-run.gif) | [MP4](Video/04-run.mp4) |
| Chạy nước rút | [GIF](GIF/05-sprint.gif) | [MP4](Video/05-sprint.mp4) |
| Nhảy và tiếp đất | [GIF](GIF/06-jump-land.gif) | [MP4](Video/06-jump-land.mp4) |
| Đấm | [GIF](GIF/07-punch.gif) | [MP4](Video/07-punch.mp4) |
| Động tác ra phép | [GIF](GIF/08-cast.gif) | [MP4](Video/08-cast.mp4) |
| Lăn né | [GIF](GIF/09-dodge.gif) | [MP4](Video/09-dodge.mp4) |
| Chớp mắt và hạ hàm | [GIF](GIF/10-face-blink-jaw.gif) | [MP4](Video/10-face-blink-jaw.mp4) |
| Đeo balo | [GIF](GIF/11-backpack.gif) | [MP4](Video/11-backpack.mp4) |
| Camera gameplay trên tuyết | [GIF](GIF/12-gameplay-snow.gif) | [MP4](Video/12-gameplay-snow.mp4) |
| Camera gameplay trên cỏ | [GIF](GIF/13-gameplay-grass.gif) | [MP4](Video/13-gameplay-grass.mp4) |
| Tuxedo bên trái, Knight bên phải | [GIF](GIF/14-knight-vs-tuxedo.gif) | [MP4](Video/14-knight-vs-tuxedo.mp4) |

Các đoạn sau dùng input mô phỏng đi qua controller thật và camera đặt riêng.

| Cảnh | GIF | MP4 |
| --- | --- | --- |
| Nhảy và tiếp đất qua motor | [GIF](GIF/15-gameplay-jump-land.gif) | [MP4](Video/15-gameplay-jump-land.mp4) |
| Đấm qua controller | [GIF](GIF/16-gameplay-punch.gif) | [MP4](Video/16-gameplay-punch.mp4) |
| Nhắm và phát phép | [GIF](GIF/17-gameplay-cast.gif) | [MP4](Video/17-gameplay-cast.mp4) |
| Lăn né qua controller | [GIF](GIF/18-gameplay-dodge.gif) | [MP4](Video/18-gameplay-dodge.mp4) |

## Ảnh kiểm biến dạng

[Giơ tay](Stills/pose-arms-up.png) · [Xổm](Stills/pose-squat.png) · [Sải chạy](Stills/pose-run-stride.png) · [Ra phép](Stills/pose-cast.png) · [Quay đầu](Stills/pose-head-turn.png) · [Nắm tay](Stills/pose-fist-grip.png) · [Collider chính diện](Stills/colliders-front.png) · [Collider nhìn nghiêng](Stills/colliders-side.png)

## Checklist có số đo

**7 đạt, 11 trượt, 5 chờ chuẩn.** Mốc gốc lấy từ [audit](../Audit/README.md#cấu-hình-mục-tiêu-đề-xuất). Quyết định bỏ đuôi ngày 03/12/2026 được áp dụng cho rig và hình dáng. Các hàng ghi **Chờ chuẩn** có số đo để Lead chốt ngân sách.

| Hạng mục | Kết quả | Số đo và cách đọc |
| --- | --- | --- |
| LOD0 thân, đầu, mắt và miệng | Trượt | **55.502 tam giác**, cao hơn trần 50.000 của thân khoảng 11%. Gồm lưới thân hiện tại, chưa có bộ đồ và dải lông riêng. |
| LOD1 | Đạt | **25.000 tam giác**, mục tiêu 25.000–40.000. |
| LOD2 | Đạt | **10.000 tam giác**, mục tiêu 10.000–18.000. |
| LOD3 | Trượt | **0 LOD3**, mục tiêu 4.000–8.000 tam giác trước khi ẩn. |
| Khoảng đổi LOD | Chờ chuẩn | Ngưỡng chiều cao màn hình **46% / 20% / 1,8%**. Với FOV dọc 70° và bias 2,2, mốc danh định là **6,30 / 14,49 / 160,96 m**. Khi ngắm ở 52°, khoảng **9,04 / 20,80 / 231,08 m**. Chuyển thẳng, fade mode None. |
| Vật liệu thân | Đạt | **1 URP Lit** dùng chung ba LOD. Balo thêm **1 chất liệu trên 2 renderer**. |
| Draw call | Chờ chuẩn | **3 draw call tăng thêm** cho thân ở từng LOD, **9** khi LOD0 đeo balo. Trung vị toàn cảnh **4.358** khi hiện avatar. Audit chưa đặt ngân sách draw call. |
| Độ phân giải và kênh texture | Trượt | **3 × 2.048²**, mỗi ảnh 12 mip. Đúng cấu hình biến thể 2K. Thiếu bộ 4K gần camera của audit và bản đồ AO riêng. Base Color sRGB, Normal tangent, Metallic/Smoothness tuyến tính. |
| Mật độ texel | Chờ chuẩn | LOD0/1/2 lần lượt **1.051 / 1.050 / 1.048 texel/m**. Audit chưa đặt ngưỡng theo vùng mặt và thân. |
| Rig Humanoid | Đạt | **53 xương skin, 49 ánh xạ Humanoid**. Avatar hợp lệ. |
| Hướng mặt so với motor | Trượt | Camera gameplay phía sau thấy mặt/ngực Tuxedo khi nhân vật tiến. Trên prefab người chơi, mốc ngực ở **Z −14,18 cm** và mốc lưng ở **Z +11,69 cm** so với root, trong khi motor xoay root theo hướng tiến +Z. |
| Trọng số skin | Đạt | **4** ảnh hưởng tối đa mỗi đỉnh trên cả ba LOD, **0** đỉnh thiếu trọng số, sai số tổng lớn nhất **2,38 × 10⁻⁷**. |
| Mặt | Trượt | **2** blendshape chớp mắt ở LOD0, **0** ở LOD1/2. Có xương hàm. Mắt và miệng chung lưới thân. Bộ biểu cảm, nhìn theo mục tiêu và điều khiển chớp mắt trong game còn thiếu. |
| Trượt chân lúc đi | Trượt | **48,41 cm trung vị, 51,28 cm tối đa** trên 8 bước (2,42 m/s). Ngưỡng thử ≤5 cm. |
| Trượt chân lúc chạy | Trượt | **74,82 cm trung vị, 80,45 cm tối đa** trên 9 bước (3,44 m/s, chế độ sprint với input 76%). Ngưỡng thử ≤5 cm. |
| Tiếp xúc trên dốc | Trượt | **182/182** mẫu motor đã ổn định báo tiếp xúc trên dốc **2,82°–7,55°**. Lòng chân khi phát sự kiện vẫn cao **+6,82 đến +14,01 cm** so với mặt đỡ. Ngưỡng thử ±3 cm. |
| Trôi gốc model | Đạt | **0 cm** thay đổi `ModelRoot.localPosition` trong các tuyến đo với motor, `applyRootMotion = false`. |
| Clip bắt buộc của controller | Đạt | **6/6** Idle, Walk, Run, Jump, Melee và Cast. Có thêm Sprint, Fall, Land và Dodge. Tổng **10** clip Humanoid đã gán. Replay xác nhận motor rời và chạm lại đất, chuyển vào Melee và Dodge, và phát đúng **1** projectile khi nhắm và ra phép. |
| Clip hoàn thiện | Trượt | **0/2** Hurt và Death. Cast hiện dùng động tác rút kiếm hai tay sau lưng, không có clip chuyên cho phép. |
| Điểm gắn balo và đạo cụ | Trượt | **9 socket** đã liên kết. Offset theo xương cha ghi theo đơn vị cm gồm lưng **(0, −5,94, +16,36)**, tay phải **(−1,36, +8,60, +1,05)**, tay trái **(+0,65, +9,03, +0,55)**. Balo mới có thân và túi ngoài. Độ khớp tay khi cầm vật thật chưa duyệt. |
| Collider theo vùng cơ thể | Trượt | **14 trigger** cho **16 vùng** (đếm cả vùng cảm giác), tất cả tắt mặc định. Sai lệch p95 ở đầu **12,49 cm**, chân **6,49–8,08 cm**, bàn chân **8,49–9,00 cm** khi đối chiếu theo xương trội. Cần hiệu chỉnh vùng trúng và kiểm thông qua đòn đánh. |
| Thời gian dựng một khung | Chờ chuẩn | **81** khung tĩnh trong Editor với avatar hiện. CPU trung vị/p95 **7,24 / 9,75 ms**, GPU **4,13 / 5,17 ms**. Audit chưa khóa ngân sách theo máy hoặc mật độ nhân vật. |
| Bộ nhớ | Chờ chuẩn | Texture **26,67 MiB**, ba mesh **14,59 MiB**, clip **2,14 MiB**. Cộng Avatar và material thân khoảng **43,44 MiB**. Tổng này chưa gồm balo, render target, heap cảnh và tài nguyên dùng chung với thế giới. |

[Dữ liệu đo Unity](Data/measurements.tsv) · [Mẫu chân theo khung](Data/foot-samples.csv) · [Ca controller và draw call](Data/controller-and-draw-calls.tsv) · [Kiểm kích thước và dung lượng media](Data/media.json)

## Cách đo

- Khoảng đổi LOD tính từ kích thước LODGroup, LOD bias và góc nhìn dọc. Khoảng danh định tính từ camera đến tâm nhóm. FOV đổi khi ngắm hoặc chạy, nên mốc thực tế có thể dịch.
- Mật độ ảnh là số texel trên một mét, ước tính bằng căn bậc hai của tỷ lệ diện tích UV trên diện tích lưới ở tư thế nghỉ, nhân độ phân giải. Số trung bình có trọng số theo diện tích. Mắt, tai và thân có thể khác nhau.
- Trượt chân lấy quãng dịch ngang lớn nhất của mốc lòng chân từ khung có sự kiện đặt chân đến hết 3 khung sau, khoảng 125 ms ở tốc độ ghi 24 khung/giây. Độ hở lấy theo phương thẳng đứng. Các mốc đánh giá 5 cm trượt và ±3 cm độ hở là ngưỡng thử của lượt ghi này. Audit chưa khóa hai số đó.
- So collider ở tư thế nghỉ bằng khoảng cách đến điểm gần nhất trên collider, chia đỉnh theo xương nặng nhất. Tỷ lệ bao đỉnh chỉ là phép dò vùng bị bỏ trống. Việc đánh combat cần kiểm riêng ở các tư thế và vùng giáp.
- Đo draw call với camera cảnh chỉ hiển thị layer của avatar, tắt hậu kỳ, lần lượt ẩn lưới, bật từng LOD và bật balo. Trung vị/p95 của 55 khung mỗi cấu hình ổn định ở **37/37** nền, **40/40** ở mỗi LOD thân, **46/46** ở LOD0 với balo. Hiệu số tính cả các pass được ghi trong khung. Số toàn cảnh lấy ở góc camera gameplay với avatar đứng yên.
- Dung lượng đối tượng lấy từ Unity Profiler trong Editor. Số của texture và mesh gồm phần Unity theo dõi. Các tài nguyên dùng chung chỉ cộng một lần. Ngân sách thiết bị và bộ nhớ Player build cần một phép đo riêng.

## Những điểm cần sửa trước khi duyệt nhân vật chính

| Ưu tiên | Điều thấy trong game | Việc sửa và công ước tính |
| --- | --- | --- |
| 1 | **Tuxedo nhìn ngược hướng đi.** Ở góc sau lưng, camera nhìn thẳng vào mặt và mảng ngực trắng khi nhân vật tiến trên cả hai bề mặt. | Chuẩn lại hướng visual root so với motor. Kiểm lại điểm tay, lưng, gốc phát phép, di chuyển và né sau khi đổi trục. **0,5–1 ngày.** |
| 2 | **Bàn chân nổi và trượt rõ.** Khoảng hở thấy được giữa bàn chân và bóng khi chịu lực. Motor vẫn chạm nền. | Đo lại sau khi sửa hướng, cân pha và độ dài bước, sau đó đặt và khóa chân theo độ dốc, kèm giới hạn hông. **2–4 ngày.** |
| 3 | **Mặt đọc được từ xa, lộ lỗi khi nhìn gần.** Hai mắt vẫn hở một vệt xanh lúc chớp. Hàm kéo lông mõm mà khe miệng hầu như chưa mở. Ria có đoạn trắng bị gãy. | Sửa mép mí và trọng số hàm, làm lòng miệng và ria riêng, rồi duyệt lại các dáng biểu cảm trong cận cảnh. **2–4 ngày.** |
| 4 | **Tư thế xổm sâu co gập mạnh ở gối và cổ chân.** Khi giơ hết tay, bên dưới vai ép thành một nếp hẹp. | Sửa trọng số và tạo biến dạng bù theo góc khớp. Kiểm lại với sải chạy, lăn né và đạo cụ. **1–3 ngày.** |
| 5 | **Balo nhìn như hai khối gắn trên lưng.** Góc nghiêng cho thấy thể tích rõ, nhưng chưa có dây đeo và chưa thấy cách tải bám vào vai. | Làm mẫu balo có dây đeo, kiểm khoảng hở ở vai khi đeo và chốt trục cho hai tay cầm đạo cụ. **1–2 ngày.** |

Sau khi xử lý các mục trên, kiểm lại vùng trúng ở đầu và chân, thu clip ra phép riêng và thêm phản ứng trúng đòn. Chốt camera cận và thiết bị mục tiêu trước khi quyết định mật độ lông, 4K và mức LOD3.

## Phạm vi của lượt quay

- Recorder **5.1.8**, Unity **6000.6.9f1**, URP **17.6.0**, D3D11, thiết lập **PC**. MP4 gốc ghi 24 khung/giây. GIF giảm số màu và tốc độ khung để giữ dưới 8 MB. Ảnh và video cùng 1.280 × 720. Ambient, nắng và sương lấy từ TheBlueSandbox.
- Hai cảnh địa hình chạy motor, presentation và camera Cinemachine bằng input mô phỏng. Mỗi tuyến đi khoảng **12,4 m**. Năm điểm kiểm mỗi 3 m trên tuyến tuyết có trọng số tuyết **1,00**. Tuyến cỏ dùng các mảng cỏ trên lớp Tundra, trọng số cỏ **0,39–0,41**, tuyết **0,07–0,10**.
- Clip quay riêng lấy trực tiếp pose từ clip đã gán. Độ cao của đoạn nhảy và dịch chuyển của đoạn lăn né ở góc riêng được dựng để cô lập dáng. Bài mặt đặt trọng số chớp và xoay xương hàm. Đoạn đối chiếu dùng cùng camera, ánh sáng và nền với avatar cũ lấy từ prefab Knight. Cảnh nhảy qua controller lên cao hơn góc máy cố định và bị cắt phần thân trên tại đỉnh. Cảnh nhảy quay riêng thấy đủ dáng.
- Lượt đo dùng replay tự động với bước mô phỏng 60 Hz. Không có lượt điều khiển bằng tay. Kết quả hiệu năng là số đọc trong Editor trên i5-12450H và RTX 3050 Laptop, chưa dùng để nghiệm thu bản Player. Khi thoát Play Mode, lượt quay hành động ghi một lỗi renderer đã bị hủy trong `FeedbackEffects.EndStrike` sau khi media và số đo đã ghi xong.
