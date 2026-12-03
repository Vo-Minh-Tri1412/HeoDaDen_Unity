# HeoDaDen · Chuẩn hình ảnh

**Cập nhật quyết định ngày 01/12/2026 (thay thế hướng `fantasy stylized` ngày 25/11/2026).** HeoDaDen hướng tới **Realistic PBR sáng rực rỡ**: model, foliage, đá, địa hình và vật liệu sử dụng chuẩn **PBR chân thực**, kết hợp **ánh sáng, bầu trời và bảng màu rực rỡ, trong trẻo kiểu Genshin Impact** (tuyệt đối tránh tông u tối, xám xịt hay bệt đen vùng bóng). Ba vùng cần đạt chuẩn cho bài thi là **Vương quốc Ánh Sáng, vùng băng/tuyết và đồng cỏ**. Bầu trời ngày/đêm và nước được đánh giá như các phần của cảnh chơi.

*(Lịch sử 25/11/2026: Tài liệu ban đầu định hướng `fantasy stylized sáng`; các ảnh tham chiếu `01`–`09` tiếp tục được giữ làm mốc kiểm tra ánh sáng, chiều sâu phân lớp, bóng đổ có màu, độ đọc mặt nước và độ tách bạch VFX/HUD trên nền cảnh Realistic PBR sáng rực rỡ.)*

**Ảnh 09 là cảnh mở đầu bài thi và là chuẩn chất lượng về ánh sáng, bóng đổ và độ tách lớp vật liệu.** Các lần dựng thử sẽ lấy ảnh 09 làm mốc chất lượng ánh sáng/tương phản ngay cả khi ghép asset PBR chân thực hoặc còn dùng placeholder ở vùng chưa thay. Tác giả giữ cốt truyện, lý do nhân vật có mặt ở đó và mọi quyết định về model nhân vật, công trình cụ thể. Tài liệu này ghi hướng hình ảnh và cách nghiệm thu. Việc triển khai ở lượt khác có thể dùng asset PBR CC0/CC-BY đã duyệt provenance hoặc material hỗ trợ theo quyền tác giả đã cho.

## Chín ảnh và cách đọc

Các PNG trong [references/](../CreativeDirection/references/) là bản sao byte-for-byte từ ảnh tác giả gửi, giữ nguyên thứ tự và kích thước. Đây là **ảnh tham chiếu ngoài game, chỉ dùng cho tài liệu và đối chiếu**. Không nhập các PNG này vào Unity hoặc dùng làm asset runtime. Các bảng preset trong ảnh 03–05 minh họa chất lượng hình ảnh, không xác lập package, shader hay quy trình bắt buộc.

| Ảnh | Vai trò | Tiêu chí có thể quan sát trong game |
| --- | --- | --- |
| [01 · Đồng tuyết](../CreativeDirection/references/01-snow-biome.png) | Chuẩn vùng băng/tuyết ngoài trời ban ngày. Tuyết sáng, bóng đổ lạnh, chi tiết tiền cảnh và các lớp xa dần dưới mây sáng. | Từ camera theo nhân vật, tuyết còn chi tiết ở vùng sáng. Băng, tuyết phủ và phần bề mặt lộ ra khác nhau về ánh sáng phản xạ. Mặt đất gợn nhẹ, bóng mềm có hướng. Từ gần đến xa vẫn đọc được từng lớp địa hình. |
| [02 · Đồng cỏ](../CreativeDirection/references/02-grass-biome.png) | Chuẩn đồng cỏ sáng, đường đất có hướng dẫn mắt, đá và địa hình nâng hạ tạo chiều sâu. | Khi đi dọc tuyến, phân biệt được lối đất, mép cỏ và mặt đá. Gò và dốc tạo hình rõ khi nhìn ngang. Bóng có màu và còn chi tiết. Tiền cảnh, trung cảnh và sườn xa khác nhau về tỷ lệ, độ sắc và tương phản. |
| [03 · Trời sáng](../CreativeDirection/references/03-daylight-sky-presets.png) | Tham chiếu độ đa dạng của màu trời theo thời điểm, vùng sáng chân trời và dáng mây. | Đối chiếu ít nhất trạng thái ngày sáng và xế chiều. Hướng bóng và màu phản chiếu ăn khớp với mặt trời. Gradient trời và mép mây hiện rõ ở cả vùng sáng lẫn chân trời. Qua chuyển pha, mặt đất và trời đổi màu liền mạch. |
| [04 · Nước (tham chiếu độ sâu & phản xạ)](../CreativeDirection/references/04-stylized-water.png) | Tham chiếu các cách thể hiện màu theo độ sâu, gợn sóng, phản xạ và caustics ở nước nông (áp dụng cho shader nước PBR trong sáng theo cập nhật 01/12/2026). | Từ bờ nhìn thấy dải nông trong và vùng sâu đậm hơn. Ở góc thấp đọc được gợn sóng tự nhiên và phản xạ theo trời sáng rực rỡ. Ở góc nhìn xuống, chọn caustics hoặc chi tiết đáy vừa đủ để phân biệt lớp nước. Trong clip di chuyển, vùng lấp lánh giữ được hình và mép bờ không nhấp nháy. |
| [05 · Chuyển lớp cỏ–đất–đá](../CreativeDirection/references/05-grass-soil-rock-blend.png) | Chuẩn trực tiếp cho cách phân bố material theo dốc, bậc đá và lối đi. | Ở điểm tiếp xúc, đá lộ theo hình khối sườn, đất đọng ở chỗ thấp hoặc đi nhiều, cỏ bao quanh theo từng mảng. Mép chuyển có biến thiên tự nhiên, đọc được khi bước qua và khi lùi xa. |
| [06 · Trời đêm](../CreativeDirection/references/06-night-sky.png) | Tham chiếu mặt trăng, sao, dải sáng thiên hà và tương phản với silhouette cảnh. | Trăng và mây có phân cấp sáng rõ. Tắt HUD trong một ảnh để đọc bầu trời, sau đó bật HUD và chụp góc chơi để xác nhận vẫn thấy mặt đất, nhân vật, lối đi và mục tiêu chiêu thức. |
| [07 · Núi lửa](../CreativeDirection/references/07-volcano-out-of-mission.png) | Ảnh lưu tham chiếu về tương phản dung nham và đá tối. **Nằm ngoài phạm vi nhiệm vụ bài thi.** | Không dùng làm tiêu chí nghiệm thu của đợt này. |
| [08 · Ánh sáng khu tuyết](../CreativeDirection/references/08-snow-town-lighting.png) | Chuẩn đối chiếu ánh sáng vùng lạnh có điểm ấm ở tầm người và lớp xa mờ. Mẫu chỉ dẫn ánh sáng và bề mặt trong khu có tuyết. | Ánh ấm đọng trên bề mặt cạnh nguồn, vùng râm giữ xanh lạnh và vẫn đọc được chất liệu. Tuyết tập trung theo góc tiếp xúc và phần phơi ra. Không khí tách các lớp gần/xa mà vẫn giữ lối đi rõ. |
| [09 · Cảnh mở đầu Vương quốc Ánh Sáng](../CreativeDirection/references/09-light-kingdom-opening.png) | Chuẩn đầu ra về light, shadow, material và độ sâu của cảnh mở đầu. Điểm sáng tím/hồng và viền sáng có thiết kế nằm trên nền vật liệu cổ điển. | Camera góc nhìn thứ ba ở cảnh mở đầu cho thấy chủ thể, tuyến đi, đích nhìn và ba lớp không gian. Bóng có hướng, mềm hợp lý và giữ chi tiết ở vùng tối. Bề mặt đá/lát, phần nhám và phần bắt sáng phân biệt khi camera dịch chuyển. Viền neon giữ lõi rõ, ánh hắt đọc được trên bề mặt gần, VFX và HUD vẫn rõ khi xuất hiện cùng lúc. |

## Từ phàn nàn hiện tại đến cách nghiệm thu

**Địa hình cần ba tỷ lệ.** Ở tỷ lệ lớn, silhouette, sườn dốc và chênh cao có chủ đích tạo hướng đi và lớp xa. Ở tỷ lệ trung, mảng cỏ/đất/đá, gò nhỏ, rãnh và viền chuyển lớp tạo nhịp. Ở tỷ lệ gần, albedo, normal và độ nhám cho thấy đặc tính từng mặt. Noise dùng để hỗ trợ từng tỷ lệ. Thêm hạt bề mặt sẽ vẫn để lại địa hình phẳng nếu hình khối lớn và cách đặt material chưa có chủ đích. Giữ bề mặt đi được và đọc được ở tầm người, lọc chi tiết theo khoảng cách để giảm lặp và moiré.

**Ánh sáng dẫn mắt và bảo toàn khả năng chơi.** Phân cấp từ ánh chính, bóng, ánh hắt đến emissive. Chụp cùng một khung hình khi chưa thi triển và trong lúc chiêu sáng nhất, với HUD bật. Quan sát cả lõi VFX, vùng ảnh hưởng, silhouette người chơi và mục tiêu, cùng chữ, biểu tượng và thanh HUD. Bloom chỉ lan quanh nguồn cường độ cao. Vùng tiếp đất, mép bậc và tương phản chữ còn rõ khi neon cùng xuất hiện.

```mermaid
flowchart LR
    A["Mục tiêu từng vùng"] --> B["Hình khối lớn và tuyến nhìn"]
    B --> C["Phân bố cỏ, đất, đá, tuyết"]
    C --> D["Chi tiết gần và lọc theo khoảng cách"]
    E["Trời ngày/đêm và nước"] --> F["Ánh sáng, bóng và phản xạ"]
    G["Emissive neon, VFX và HUD"] --> H["Camera gameplay"]
    D --> H
    F --> H
    H --> I["Ảnh gần, góc chơi, góc xa và clip"]
    I --> J["Đối chiếu ảnh 01–09 theo phạm vi"]
```

## Bằng chứng và phần cần xác nhận

Bản Windows Player Foundation ngày 25/11 đã có cặp A/B cùng góc gần và một góc chơi nhìn dốc. Bản A ghi được mặt nền gần gần như đồng màu. Bản B có biến thiên màu quanh nhân vật, và ảnh sau khi hạ ngưỡng basemap cho thấy ít vân lặp hơn trên dốc. Biên bản smoke xác nhận preset Meadow tải lại theo ô 04_03 và điểm raycast trước/sau lệch dưới 5 mm. Bằng chứng này nằm ở Meadow và xác nhận phần **material địa hình**. Khung hình gameplay vẫn cho thấy vùng đồng trống lớn, bóng và trời đơn giản. Chất lượng toàn vùng băng, nước, chuyển ngày/đêm và cảnh mở đầu 09 chưa được chứng minh. Giả thuyết địa hình phẳng vì thiếu noise cần được kiểm bằng mặt cắt cao độ và góc nhìn chơi ở nhiều vị trí. [Bằng chứng Windows trên máy dự án](<D:/Starter Game/EnvironmentEvidence/20261125_PlayerFoundation/Contacts-Meadow-Smoke-2>) · [Preset Meadow và cách A/B](../../../Assets/MochiGrove/PlayerEnvironment/README.md)

| Bản chụp nghiệm thu cần có | Đối chiếu |
| --- | --- |
| Cùng một vị trí tại mỗi vùng, chụp góc chân nhân vật, góc chơi chuẩn và hướng nhìn xa. Thêm clip đi qua mép hai vật liệu. | Phân biệt được chất bề mặt theo khoảng cách, mảng chuyển rõ và ít lặp. Ảnh 01, 02, 05, 08. |
| Một góc bờ nước nhìn ngang và một góc nhìn xuống, có clip camera di chuyển. Chụp cùng đường chân trời ở ngày, xế chiều và đêm. | Đọc độ sâu, sóng, phản chiếu, bóng và mây. Ảnh 03, 04, 06. |
| Một khung mở đầu đủ ba lớp, cùng một góc chụp với HUD và chiêu sáng nhất. | Kiểm light, shadow và material PBR sáng rực rỡ đối chiếu mốc ảnh 09, cùng độ đọc VFX và HUD. |

## Ngân sách Realistic PBR & LOD cho cấu hình tham chiếu (01/12/2026)

- **Phần cứng tham chiếu:** RTX 3050 Laptop (4 GB VRAM), hiển thị 1080p ở `URP 17.6.0`.
- **Texture nguồn & import:** Giữ nguồn gốc `2K` trong `SourceArt/Vendor/RealisticEnvironment/` để kiểm định, nhưng khi import vào Unity ưu tiên `Max Size = 1024` cho prop/terrain lặp phổ thông (`2048` chỉ cho landmark/trời chủ đạo), bật mipmaps và nén `DXT5`/`BC7` hợp lý để tránh tràn VRAM.
- **LOD & instancing:** Cây và đá kích thước lớn cần có `LODGroup` (giảm dần tới billboard/proxy xa) và `GPU Instancing` cho thảm cỏ, đá nhỏ và foliage lặp.
- **Ánh sáng rực rỡ:** Kết hợp `puresky` HDRI ấm/trong, ánh sáng mặt trời có hướng rõ (`Directional Light`), Ambient Sky/Equator giữ độ sáng vùng tối có sắc xanh/tím nhẹ (tránh bóng đen đặc) và ACES tone mapping cân chỉnh vừa phải để giữ độ tươi của cỏ, tuyết và hiệu ứng nguyên tố.

Lưu ảnh A/B với cùng camera, FOV, độ phân giải, thời điểm chiếu sáng và exposure khi so một thay đổi material. Ghi build, khu vực, vị trí và trạng thái chiếu sáng kèm từng ảnh. Với nước, neon hoặc VFX, dùng thêm clip để phát hiện nhấp nháy, phản xạ mất ổn định hoặc bloom che thông tin khi chuyển động.
