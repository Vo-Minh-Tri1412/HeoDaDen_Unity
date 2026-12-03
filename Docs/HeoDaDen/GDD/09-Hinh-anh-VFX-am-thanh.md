# Hình ảnh, VFX và âm thanh

## Hướng hình ảnh

**Đã chốt · 01/12/2026.** Dùng model, foliage, địa hình, đá, vật liệu và texture Realistic PBR. Trời ngày/xế/đêm trong, màu rực rỡ, bóng có sắc mát hoặc ấm và vẫn thấy chi tiết. Đọc được hình khối, lối đi và tín hiệu từ gần tới xa. Ánh sáng và màu lấy cảm hứng từ độ trong sáng của Genshin Impact. Ưu tiên Kinh đô, băng/tuyết và đồng cỏ trong bài thi. Núi lửa được giữ làm tư liệu ngoài nhiệm vụ. Cảnh 09 là cảnh mở và mốc chất lượng. [Ảnh gốc 09](../CreativeDirection/references/09-light-kingdom-opening.png)

| Ảnh | Tiêu chí trong góc chơi |
| --- | --- |
| 01 · Đồng tuyết | Tuyết có chi tiết vùng sáng, bóng lạnh và mềm có hướng. Phân biệt băng, tuyết phủ và nền lộ. Địa hình gợn nhẹ và có lớp xa. |
| 02 · Đồng cỏ | Đọc lối đất, mép cỏ, đá, gò và dốc. Tiền/trung/hậu cảnh có độ sắc, tỷ lệ và tương phản khác nhau. |
| 03 · Trời sáng | Đối chiếu ngày và xế. Hướng bóng và phản chiếu khớp mặt trời, chuyển pha liền mạch, mép mây và chân trời giữ hình. |
| 04 · Nước | Dải nông trong, vùng sâu đậm, gợn sóng và phản xạ đọc được. Chi tiết đáy/caustics vừa đủ, vùng lấp lánh và mép bờ ổn định khi camera dịch. |
| 05 · Cỏ–đất–đá | Đá theo hình khối sườn, đất đọng hoặc có lối đi, cỏ theo mảng. Mép lẫn tự nhiên, còn đọc ở tầm chân và xa. |
| 06 · Trời đêm | Đọc trăng, sao, mây, dải sáng và silhouette. Bật HUD để xem vẫn thấy lối đi, nhân vật và mục tiêu phép. [Ảnh 06](../CreativeDirection/references/06-night-sky.png) |
| 07 · Núi lửa | Tham chiếu tương phản dung nham/đá tối, không nằm trong chuẩn nghiệm thu nhiệm vụ. |
| 08 · Khu tuyết | Điểm ấm trên nền lạnh, tuyết bám theo tiếp xúc và phơi ra, bóng giữ chất liệu và lối đi có lớp xa. |
| 09 · Mở đầu kinh đô | Ba lớp, chủ thể, tuyến đi, đích nhìn. Đá, nhám và mặt bắt sáng phân biệt khi di chuyển. Bóng có hướng và màu. Neon rõ lõi/quầng, ánh hắt thấy trên mặt gần, HUD và VFX vẫn đọc. [Ảnh 09](../CreativeDirection/references/09-light-kingdom-opening.png) |

Ảnh là tư liệu đối chiếu. Bảng preset minh họa chất lượng. Bảy ảnh 01–05, 07–08 có mô tả và đường dẫn lịch sử ở bộ lưu, còn trong commit `f6524f14`. [Thư mục tham chiếu hiện có](../CreativeDirection/references/) · [Bảng ảnh cũ](../_LuuTru/VISUAL_TARGETS.md#chín-ảnh-và-cách-đọc)

## Hiện tượng VFX

| Mốc | Hướng và phản hồi |
| --- | --- |
| W8 · Đã chốt | VFX bám hiện tượng như cháy, lạnh, ướt, sương, khói, vết máu hoặc lực. Một nét có thể tạo nhiều kết quả. Tác giả chọn nguyên liệu đẹp bằng mắt, Lead kiểm chất lượng, giấy phép và tương thích, agent chỉ dựng mẫu theo phạm vi. V1 tạm gác vì hình chưa đạt. |
| V2 · Đề xuất | Lớp trạng thái vật liệu, bộ phát theo điểm/nét/bề mặt/thể tích và vệt nét theo nguyên tố. Dùng shader/texture/flipbook/graph/hạt có thể điều khiển. |
| W16 / V4 · Đã chốt tạm mẫu | Đúng hướng, cần tươi, sáng, rực hơn và vẫn đọc được. |
| W18 / V5 · Đã chốt mức mẫu | Tác giả: màu mới ổn, chất liệu đủ thật ở mức mẫu, nhưng mọi phép còn quá ít hiệu ứng (điện chỉ như một đường vẽ nhỏ). Chưa đạt production. |
| VFX production · Đề xuất 04/12/2026 | Danh sách đầy đủ và chuẩn nghệ thuật: [Danh sách VFX production](09b-Danh-sach-VFX-production.md). Bắt đầu khi tác giả ưng GIF V6. |
| W19 · Đã chốt | Cần VFX và kỹ năng nước. Điện tạm gác. GIF điện V5 là tư liệu mẫu cũ. |

[GIF V4](../../../.agents/plans/game-completion/vfx-lab/README.md) · [GIF V5](../../../.agents/plans/game-completion/vfx-lab/V5/README.md) · [Quy trình tài nguyên](../../../.agents/ASSET_MCP.md) · [Trạng thái vật liệu](06-He-thong/The-gioi-song.md)

## Đối chiếu và ngân sách thử

Địa hình cần hình khối lớn dẫn đường, cụm cỏ/đất/đá/tuyết và gò/rãnh ở tầm trung, albedo/normal/nhám ở gần. Noise hỗ trợ từng tầm, lọc xa để tránh moiré. Cùng một thay đổi dùng chung camera, FOV, độ phân giải, giờ, exposure và ghi vị trí/build. Chụp gần/góc chơi/xa và clip mép vật liệu. Chụp bờ nước ngang và nhìn xuống, cùng chân trời ngày/xế/đêm. Ở Cảnh 09 chụp lúc chưa thi triển và khi phép sáng nhất, HUD bật để đọc chủ thể, vùng tác động, tương phản chữ và đường đi.

Giữ ảnh A/B cũ làm chứng cứ lịch sử. Windows Player Foundation ngày 25/11 xác minh thay đổi bề mặt ở Meadow ô 04_03, raycast lệch dưới 5 mm. Mức bao phủ của chứng cứ là preset material ở ô đó. Độ trống đồng, bóng, trời, băng, nước, chuyển ngày đêm và cảnh mở đầu còn cần kiểm riêng. [Chuẩn và bằng chứng lưu](../_LuuTru/VISUAL_TARGETS.md#bằng-chứng-và-phần-cần-xác-nhận)

Ngân sách art tham chiếu 01/12 là RTX 3050 Laptop 4 GB, 1080p, URP 17.6. Giữ nguồn 2K để so, import phổ thông 1024 và 2048 cho điểm mốc/trời khi cần, mipmap và nén phù hợp. Cây/đá lớn có LOD tới proxy/billboard xa, thảm lặp dùng instancing. Có thể thử Pure Skies HDRI, mặt trời có hướng, bóng ambient còn sắc và ACES điều chỉnh vừa phải. Các số này là mục tiêu đo.

## Âm thanh

Bộ âm hiện tại được dùng tạm tới lúc tác giả nghe trong bản chơi. Hướng là đọc đúng bề mặt, khoảng cách, tác động, thời tiết và nguy cơ. Gợi ý và âm báo UI làm rõ thao tác, lỗi và tin đến. Nhạc menu, thăm dò, đuổi Titan và âm nguyên tố/Titan chờ nguồn cùng giấy phép và kiểm trong bản chơi. [Âm thanh theo luật](06-He-thong/Am-thanh.md)
