# HeoDaDen — The Blue · UI V2

Bộ sprite dùng viền thép xanh, mặt giấy ngà và điểm nhấn vàng ở trạng thái ưu tiên. Thẻ sáng dùng chữ xanh đậm. Thẻ tối dùng chữ ngà. Viền ngoài xanh đậm giữ hình đọc được trên tuyết, mây và hiệu ứng sáng.

| Màu | Hex | Vai trò |
| --- | --- | --- |
| Xanh mực | `#172B45` | Chữ trên giấy, viền ngoài, nền tooltip |
| Thép xanh | `#294462` | Nền nút và thẻ mục tiêu |
| Xanh đá | `#4B6581` | Viền trong và rãnh thanh |
| Băng | `#85C8E4` | Viền trạng thái thường và độ sáng khi hover |
| Trắng tuyết | `#E3F6FF` | Nét sáng và biểu tượng trên nền tối |
| Ngà | `#FFF5DE` | Chữ chính trên nền tối |
| Giấy | `#F1E4CC` | Mặt thẻ và nền nhãn phím |
| Đồng | `#C18B46` | Nét khắc và gờ phụ |
| Vàng | `#FFD688` | Mục đang chọn, tương tác và dấu hướng Bắc |
| Xám thép | `#8293A4` | Trạng thái vô hiệu và khóa |
| Đỏ san hô | `#FF958D` | Sức khỏe và đường ngắm bị chặn |
| Xanh ngọc | `#99E1C6` | Toggle bật và tín hiệu tích cực |
| Tím nhạt | `#BDA9EC` | Mana và biểu tượng ma pháp phụ |

## Hình và chất liệu

- Mép thép xước dùng vát góc, một gờ tối và một gờ bắt sáng. Rune hình thoi nằm ở góc hoặc điểm đánh dấu. Vàng dành cho hành động và mục được chọn.
- Giấy dùng mảng ấm đều để chữ nổi. Vải và da hiện qua đường may, gấu gập và quai trên pictogram. Dùng mảng màu đơn giản để nhận được đồ vật ở kích thước nhỏ.
- Màu luôn đi kèm hình hoặc vị trí. Khóa có ổ khóa, toggle đổi phía núm, ô chọn có vạch dấu. Status nằm trong huy hiệu lục giác và marker bản đồ có mũi pin. Dấu vị trí người chơi xoay theo hướng.
- Source Sans 3 Regular dùng cho HUD và chữ tiếng Việt. Tăng kích thước và khoảng cách chữ khi lên tên khu hoặc tiêu đề. Wordmark hai dòng mang tên “HeoDaDen — The Blue”. Font của Adobe theo SIL Open Font License 1.1, với Reserved Font Name “Source”. Bản TTF và giấy phép nguyên văn trong `Fonts/`.

## Sprite và 9-slice

- `manifest.json` ghi đường dẫn tương đối từ V2, kích thước pixel, tint và biên theo thứ tự **trái, dưới, phải, trên**. Biên `null` dùng cho sprite giữ tỉ lệ gốc hoặc mask fill. Màu đã nằm trong sprite. Đặt tint trắng trước khi kiểm độ tương phản.
- Dùng kích thước đích ít nhất bằng tổng hai biên mỗi trục để giữ góc. Giữ thanh fill cắt từ trái qua phải theo vùng inset của frame. Các inset có hậu tố `LTRB` theo thứ tự trái, trên, phải, dưới.
- Chỉ kéo theo chiều ngang với dropdown và boss bar để giữ hình chevron và hai đầu trang trí. Có thể scale đồng đều cả control sau khi dựng 9-slice.
- Radial dùng tâm giữa texture và bước xoay 45°. Minimap phủ lên ảnh map đã cắt tròn. World-map overlay tỷ lệ 16:9, dùng alpha để hiện bản đồ và marker phía trong. Cạnh trong vát góc nên để marker khả dụng cách viền.
- Kiểm chữ ở nền tuyết và hiệu ứng sáng với ảnh chụp từ game trước khi duyệt. So sánh biểu tượng HUD ở kích thước hiển thị cuối trên cảnh sáng lẫn cảnh tối. Ưu tiên tăng kích thước icon hoặc nét chính nếu chi tiết khó đọc.

## Đặc tả cho bốn tranh còn thiếu

Cùng tỷ lệ 16:9, xuất 1920×1080. Dùng vật liệu chân thực, nắng có hướng, vùng bóng có sắc trời và chiều sâu rõ qua ba lớp. Hình tham chiếu tác giả dùng để đối chiếu màu, ánh sáng và bố cục lớp cảnh. Chừa vùng thoáng cho lớp chữ ngoài ảnh.

| File dự kiến | Bố cục và tham chiếu |
| --- | --- |
| `Screens/main_menu.png` | Góc rộng từ sườn tuyết, The Blue là silhouette lớn trên đường chân trời, cao nguyên trắng sáng mở xuống đồng cỏ. Tuxedo và ngựa ở tiền cảnh nhỏ để đọc tỷ lệ. Dùng chất sáng của ảnh 01 và phân lớp của ảnh 02. |
| `Screens/loading_capital_outer_wall.png` | Vòng thành ngoài ban ngày, đá sáng có hạt, đường vào cổng có chiều sâu. Lấy chất đá và điểm kim loại từ sáu ảnh kiến trúc, dùng ảnh 09 đối chiếu tương phản và ánh hắt. |
| `Screens/loading_central_plains.png` | Đường đất qua đồng bằng, mặt cỏ và tảng đá có chuyển lớp tự nhiên, bầu trời trong và bóng mát có màu. Dùng ảnh 02 và 05. |
| `Screens/loading_snowfield_dusk.png` | Đồng tuyết lúc chạng vạng, rãnh tuyết còn rõ ở tiền cảnh, dải trời hồng cam trên bóng xanh tím. Dùng ảnh 01, 03 và phân tách ấm lạnh của ảnh 08. |
