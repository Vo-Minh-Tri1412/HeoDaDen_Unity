# Tuxedo sau khi chuẩn hóa rig

Mỗi GIF đặt T3 bên trái và T4 bên phải. Lượt quay T4 dùng lại vị trí, hướng và công thức đặt camera của T3 trong TheBlueSandbox. Hai cảnh gameplay dùng camera Cinemachine của sandbox. Cỡ nhân vật trong khung có chênh lệch giữa Recorder T3 và lượt lấy ảnh trực tiếp T4.

- [Xoay 360°](GIF/01-turntable.gif) · [Đứng nghỉ](GIF/02-idle.gif) · [Đi](GIF/03-walk.gif) · [Chạy](GIF/04-run.gif) · [Chạy nước rút](GIF/05-sprint.gif)
- [Nhảy và tiếp đất](GIF/06-jump-land.gif) · [Đấm](GIF/07-punch.gif) · [Ra phép](GIF/08-cast.gif) · [Lăn né](GIF/09-dodge.gif)
- [Mặt](GIF/10-face-blink-jaw.gif) · [Balo](GIF/11-backpack.gif) · [Tuyết](GIF/12-gameplay-snow.gif) · [Cỏ](GIF/13-gameplay-grass.gif) · [Knight và Tuxedo](GIF/14-knight-vs-tuxedo.gif)
- [Nhảy trong game](GIF/15-gameplay-jump-land.gif) · [Đấm trong game](GIF/16-gameplay-punch.gif) · [Ra phép trong game](GIF/17-gameplay-cast.gif) · [Lăn né trong game](GIF/18-gameplay-dodge.gif)

Một số cây hiện màu hồng ở nửa T4 do lỗi biên dịch vật liệu cảnh. Lỗi tái hiện với D3D11 và D3D12. Lượt quay giữ các khung D3D11 để dùng cùng API đồ họa với T3. Góc cố định của cảnh nhảy vẫn cắt phần thân trên ở đỉnh. Các cảnh đứng riêng phát clip gốc để duyệt dáng, còn hai tuyến gameplay chạy cả phần đặt chân của T4.

FBX T3 có mặt và mũi hướng −Z. Prefab xoay mẫu 180° để nhìn đúng khi đứng ở tư thế gốc. Khi phát clip Humanoid, Unity đặt hướng thân theo Animator và góc xoay đó làm Tuxedo quay ngược trong game. T4 xuất lưới, bộ xương và socket từ cùng tư thế chữ T, hướng +Z khi Unity nhập FBX. Prefab dùng góc xoay 0°. [Cách xuất FBX](../../Build/README.md#xuất-lại-trong-blender)

Motor vẫn điều khiển quãng đường. T4 đo lại mốc chân chịu lực trên Walk, Run và Sprint tại 48 mẫu mỗi vòng. Quãng đường cho một bước là **0,71 m**, **1,07 m** và **1,42 m**. Hệ trình diễn dùng tốc độ thực tế để pha dáng, dò mặt sàn và giữ chân trên điểm chạm cho đến khi vung bước tiếp theo.

Các clip nhập sẵn có `Mirror` tắt, góc bù yaw 0° và chuyển động gốc theo Y/XZ được bake vào tư thế. Idle, Walk, Run, Sprint và Fall lặp. Jump, Land, Melee, Cast và Dodge phát một lượt theo thời gian nhận từ motor và gameplay. T4 giữ cách nhập này và cân pha của ba clip di chuyển trong profile Tuxedo.

## Kiểm tra hướng

| Tư thế | Ngực theo Z | Lưng theo Z |
| --- | ---: | ---: |
| T3, Idle trên prefab người chơi | −14,17 cm | +11,68 cm |
| T4, FBX vừa nhập | +10,98 cm | −15,32 cm |
| T4, Idle | +14,6 cm | −11,0 cm |
| T4, Walk | +14,2 cm | −11,5 cm |
| T4, Run | +20,6 cm | +0,4 cm |
| T4, Melee | +11,9 cm | −2,4 cm |

Mẫu clip lấy ở 15% thời lượng trong lượt Unity cô lập. Animator có góc xoay 0° ở cả bốn clip T4. Unity đọc Avatar hợp lệ. Blender đọc 53 xương, 2 shape key chớp mắt và tối đa 4 xương ảnh hưởng mỗi đỉnh. Hông ở 92,56 cm và điểm đáy của lưới LOD0 ở 0 cm trong tư thế gốc.

[Số đo hướng và tư thế gốc](Data/rig.txt) · [Mẫu chân theo pha clip](Data/stock-clips-samples.txt)

## Hai tuyến trong sandbox

Hai lượt dùng cùng tọa độ, hướng chạy và input mô phỏng. Ở đoạn đo ổn định, motor báo có tiếp xúc **100/100 khung** trên mỗi tuyến và gốc model dịch **0 cm** so với root người chơi. Đoạn quay gameplay đi **12,41 m** trên cả tuyết lẫn cỏ.

| Tuyến | Tốc độ trung vị | Trượt trung vị T3 → T4 | Trượt lớn nhất T3 → T4 | Độ hở T3 → T4 |
| --- | ---: | ---: | ---: | ---: |
| Đi trên tuyết | 2,43 m/s | 48,41 → 0,10 cm | 51,28 → 0,10 cm | +6,82…+12,58 → −0,01…+0,02 cm |
| Chạy trên cỏ | 4,33 m/s | 75,38 → 5,15 cm | 80,45 → 13,96 cm | +7,67…+14,01 → −0,01…+0,01 cm |

Tính lại cả hai lượt từ CSV theo cùng cửa sổ 125 ms và bỏ năm khung đầu cùng khung 0. Phép tính giữ 10 bước chạy T3 và 14 bước chạy T4. Báo cáo T3 dùng 9 bước và ghi trung vị 74,82 cm. [Dữ liệu đối chiếu](Data/comparison.tsv) · [Mẫu chân T4](Data/foot-samples.csv) · [Số đo sandbox và replay](Data/measurements.tsv)

Bước trượt 13,96 cm xảy ra khi tốc độ về 0. Trong các cửa sổ lấy mẫu còn duy trì chạy, giá trị lớn nhất là 10,22 cm.

Replay xác nhận nhảy rời mặt đất rồi tiếp đất, nhận lệnh đấm, nhận lệnh né và phát đúng một quả cầu phép. Bài đo dùng input mô phỏng.

## Mặt phẳng và dốc thử

Lượt Unity riêng dùng cùng rig, clip và phần đặt chân với tốc độ cố định trên ba mặt phẳng thử. Độ trượt là quãng dịch ngang lớn nhất của mốc lòng chân trong 3 khung sau khi đặt chân ở 24 mẫu/giây. Độ hở đo tại lúc đặt chân.

| Lượt | Điều kiện | Số bước | Trượt trung vị / lớn nhất | Độ hở |
| --- | --- | ---: | ---: | ---: |
| T4 | Đi 2,43 m/s, nền phẳng | 14 | 0,00 / 0,00 cm | 0,00 cm |
| T4 | Đi 2,43 m/s, dốc 7° | 14 | 0,00 / 0,00 cm | 0,00 cm |
| T4 | Chạy 4,33 m/s, dốc 5° | 17 | 6,52 / 13,42 cm | 0,00 cm |

Mốc T3 dùng để tham chiếu là ≤5 cm trượt và ±3 cm độ hở. Bài đi đạt cả hai mốc. Bài chạy còn vượt mốc trượt. [Dữ liệu T3](../Data/measurements.tsv) · [Số đo T4 trên mặt phẳng và dốc](Data/flat-and-slope.txt)

Hai bộ clip đang nhập thiếu động tác ra phép phù hợp, phản ứng trúng đòn và ngã chết. T4 dùng clip hiện có. Các lỗi T3 ghi ở mí mắt, ria, miệng, vùng nách và balo còn cần được duyệt bằng hình ảnh.

## Kiểm thử Unity

Unity **6000.6.9f1** chạy trên bản sao từ commit nền `74d61f20` cộng các thay đổi T4. Bản sao dùng các gói đúng phiên bản đã tải trên máy.

- **EditMode 328/328 đạt**. Ba ca T4 kiểm hướng của FBX, tư thế tay và hướng nhân vật khi phát Walk từ Kevin Iglesias và Melee từ Explosive. [XML EditMode](Data/EditMode.xml)
- **PlayMode 56/58 đạt**, gồm ca Tuxedo mặc định cử động chân, nhảy và tiếp đất, giữ nguyên gốc model và phát đúng một quả cầu phép. Hai ca trượt liên quan đến danh sách nhân chứng và dữ liệu lưu. Chạy lại hai ca trên bản nền trước T4 cho cùng hai lỗi. [XML PlayMode](Data/PlayMode.xml) · [XML hai ca trên bản nền](Data/PlayMode-baseline.xml)

## Checklist T3

| Hạng mục | T4 |
| --- | --- |
| LOD0 | Trượt. 55.502 tam giác, trần 50.000. |
| LOD1 | Đạt. 25.000 tam giác. |
| LOD2 | Đạt. 10.000 tam giác. |
| LOD3 | Trượt. Chưa có LOD3. |
| Khoảng đổi LOD | Chờ chuẩn. 46% / 20% / 1,8%, tương đương khoảng 6,30 / 14,49 / 161,03 m ở FOV 70°. |
| Vật liệu thân | Đạt. Ba LOD dùng chung một URP Lit. |
| Draw call | Chờ chuẩn. Lượt này vẽ cả lưới minh họa collider trong phép đo cô lập, nên phần tăng thêm chưa dùng để so với T3. |
| Texture | Trượt. Ba ảnh 2K, thiếu bộ 4K và AO riêng. |
| Mật độ texel | Chờ chuẩn. Xấp xỉ 1.035 / 1.035 / 1.033 texel/m. |
| Rig Humanoid | Đạt. 53 xương skin, 49 ánh xạ, Avatar hợp lệ. |
| Hướng | Đạt trong ca kiểm prefab. Ngực hướng +Z khi phát clip và Animator có yaw 0°. |
| Trọng số skin | Đạt. Tối đa 4 xương mỗi đỉnh, 0 đỉnh thiếu trọng số. |
| Mặt | Trượt. Hai shape key chớp mắt ở LOD0, chưa đủ biểu cảm. |
| Trượt chân khi đi | Đạt. Lớn nhất 0,10 cm trên tuyến tuyết và 0,00 cm trên mặt phẳng thử, dốc thử 7°. |
| Trượt chân khi chạy | Trượt. Lớn nhất 13,96 cm trên tuyến cỏ và 13,42 cm trên dốc thử 5°. |
| Tiếp xúc trên dốc | Đạt ở thời điểm đặt chân. Sai số trong ±0,02 cm trên hai tuyến sandbox. |
| Trôi gốc model | Đạt trong PlayMode. Gốc giữ trong ngưỡng 1 mm của ca kiểm. |
| Clip bắt buộc | Đạt. Đủ 6/6, tổng 10 clip Humanoid. PlayMode xác nhận nhảy, tiếp đất và xuất phép. |
| Clip hoàn thiện | Trượt. Thiếu Hurt, Death và động tác ra phép phù hợp. |
| Điểm gắn balo và đạo cụ | Trượt. Đủ 9 socket. Balo nằm phía sau và vẫn thiếu dây đeo. Tay cầm vật thật cần duyệt. |
| Collider theo vùng cơ thể | Trượt. 14 trigger cho 16 vùng. Sai lệch p95 ở đầu 12,48 cm và bàn chân 8,47–9,02 cm. |
| Thời gian dựng khung | Chờ chuẩn. |
| Bộ nhớ | Chờ chuẩn. Các texture, mesh, clip, Avatar và vật liệu khoảng 43,44 MiB trong Editor. |

**10 đạt, 8 trượt, 5 chờ chuẩn.** [Số đo asset trong Unity](Data/static-asset-qa.tsv)
