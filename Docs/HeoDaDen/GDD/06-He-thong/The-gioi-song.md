# Thế giới sống

## Mục đích trong gameplay

Giờ, thời tiết, nhiệt và vật chất tạo ra lựa chọn ở nhiều nơi. Cùng điều kiện phải có cùng hệ quả trong bản chơi.

## Người chơi làm gì

Chọn đường và giờ theo ánh sáng, sương, lạnh và gió. Dùng lửa, băng, nước hoặc vật có sẵn để sưởi, nấu, che, để dấu hoặc đổi đường đi.

## Luật

| ID | Luật | Trạng thái |
| --- | --- | --- |
| Đồng hồ | Chết, nghỉ và dỡ vùng vẫn cho thế giới tiến. Tuổi tin, lịch và hạn dùng theo cùng thời gian. | Đã chốt · 02/12/2026 |
| Thế giới thống nhất | **Điều quan trọng nhất của đảo v005 (tác giả · 04/12/2026): thế giới phải thật sự thống nhất và đáng tin cho gameplay.** Mọi vật (vật đặt, cây và cỏ của địa hình, lớp mặt đất, nước) đều thuộc một loại vật chất. Cùng loại thì cùng hành vi ở mọi nơi: cháy, lan lửa, tan, đóng băng, ướt, bị gió đẩy, để dấu chân, nóng lên hay lạnh đi. Không có chuyện cây này cháy cây kia không, gió đẩy cái này không đẩy cái kia, tuyết chỗ này tan chỗ kia không. Có ca kiểm tự động lấy mẫu mọi loại trên cả vùng để chứng minh. | Đã chốt · 04/12/2026 |
| Nhiệt | **Xấp xỉ, không giả lập**: mỗi nguồn nhiệt (lửa thật) có tầm và độ suy theo khoảng cách theo cỡ lửa; chỉ vật ở gần bị ảnh hưởng, cập nhật vài lần mỗi giây. Vật chất và sinh vật giữ trạng thái khi đổi vị trí hoặc vật chứa. | Đã chốt · 04/12/2026 (thay bản mô phỏng năng lượng) |
| W8 | Asset có nhãn vật chất và shader phản ứng. Hiệu ứng động như cháy, ướt, sương lạnh, tuyết tan và vết sạm sử dụng trạng thái thực; texture gốc giữ được chất bề mặt. | Đã chốt · 03/12/2026 |
| Ánh sáng và thời tiết | Thử chu kỳ 16 phút, mặt trời, ánh sáng địa phương, sương và tuyết làm đổi tầm nhìn; gió làm đổi tiếng và mùi. Thời tiết chiếu vào hiển thị và giác quan từ cùng trạng thái. | Đề xuất · 03/12/2026 |
| Vết môi trường | Thử dấu chân/vó theo lần chạm thật, phụ thuộc tuyết và vật liệu. Lộ thiên và dưới mái có tốc độ xuống cấp khác. Nhiệt, mưa và gió làm thế giới đổi ngoài camera. | Đề xuất · 03/12/2026 |
| Sinh thái | Luật địa hình, vật liệu và phân bố dùng toàn đảo ở ô phù hợp. Cảnh cắt là bản xem trước. Động vật hành động theo loài; vault giữ quy luật sinh sản và tuyệt chủng. | Đã chốt · 03/12/2026 |
| Gió thế giới | Một hướng và sức gió chung cho cả đảo, đổi liên tục theo thời tiết, từ lặng gió tới bão; chỗ khuất (sau vách, nhà, rừng rậm) gió yếu hơn. **Mọi tác động tỉ lệ liên tục với sức gió, không chia bậc kiểu "bão thì đẩy ngã"**: lực đẩy lên người và vật tính theo sức gió, phần thân hứng gió, độ khuất, khối lượng và độ bám của nền (băng trơn hơn tuyết). Lặng gió thì không có gì; gió thường đẩy nhẹ vật nhẹ; gió mạnh làm đi ngược gió chậm lại; khi lực vượt sức đứng vững thì bị đẩy lùi, trượt hoặc ngã, kể cả rơi khỏi vách nếu đứng sát mép. The Blue gần như không bị đẩy vì quá nặng. Lửa lan nhanh hơn xuôi gió, khói bay theo gió. Chưa áp lên mùi, tiếng, dấu chân hay độ ấm. VFX chưa gắn gió. **Rẻ, không giả lập khí tượng**: một giá trị hướng và sức gió chung, chỉ tính lực cho vật ở gần người chơi; gió không được làm tốn hiệu năng. | Đã chốt · 04/12/2026 |
| Phép gió | Dùng cùng luật lực gió, chỉ là một luồng mạnh, tạm thời, tại chỗ: đẩy người và vật, thổi khói trong vùng nhỏ một lúc, rồi gió thế giới trở lại như cũ. | Đã chốt · 04/12/2026 |
| Gió: phạm vi đợt đầu | Người chơi cảm nhận gió trên đoạn tiếp cận an toàn trước mép vách (vật nhẹ trôi, bước bị ghì), chưa có cờ hay ống gió. Đi ngược gió không hao thêm thể lực, chỉ chậm hơn. Đợt đầu chỉ Tuxedo và vật nhẹ có thể bị thổi rơi khỏi mép; lính và ngựa chỉ bị đẩy trượt, việc cho chúng rơi để sau. | Đã chốt · 04/12/2026 |

## Phản ứng của thế giới

Cùng lửa vừa làm chín vừa lộ khói và sáng. Sương ưu tiên ảnh hưởng đường nhìn đủ dữ liệu, tuyết giữ dấu theo thời gian. Ở xa, lịch và quá trình có dữ kiện vẫn tiến. Tình huống cần giác quan chi tiết chờ đủ dữ liệu.

## Liên kết với hệ khác

[Đảo và sinh thái](../10-Moi-truong.md) · [Mô phỏng ở xa](../06-He-thong/Giai-quyet-ket-qua-o-xa.md) · [Âm thanh và thời tiết](../06-He-thong/Am-thanh.md) · [Quy luật sinh vật trong vault](<../../CreativeDirection/sources/HeoDaDen/Ma lực/Bản chất ma lực/Quái vật không tự xuất hiện lại sau khi bị tiêu diệt.md>)

## Câu hỏi mở

Chốt nhịp ngày, ngưỡng đêm/sương/tuyết và mức mưa/gió che tiếng. Tạm thử cùng một tuyến ở hai giờ với bản trình bày và luật đọc cùng nguồn. Kiểm hai ô kề nhau trước khi mở rộng.

## Tham chiếu kỹ thuật

[Ngày đêm, thời tiết và dấu](../../../../.agents/plans/game-completion/knowledge-daynight-design.md) · [Thiết kế vật liệu phản ứng](../../../Environment/Ecosystem/ENV2-ReactiveMaterials.md) · [Hợp đồng môi trường](../../../Environment/CONTRACTS.md)
