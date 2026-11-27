# Meadow · Material A/B

Preset dành cho cảnh Player Foundation trên đảo v004. Gắn `MeadowSurfaceOverride` vào một GameObject trong scene PlayerFoundation và gán `streamer` cùng `Authoring/MeadowSurface.asset` trong Inspector. Một component là đủ. Scene do Architect sở hữu.

## So sánh trong cùng Play Mode

1. Vào Meadow, chờ ô `(4, 3)` sẵn sàng. Tắt component để chụp A, bật để chụp B. Giữ player, camera, FOV, độ phân giải và ánh sáng cố định giữa hai ảnh.
2. Chụp hai góc. Góc gần nhìn xuống nền quanh chân để kiểm cỡ hạt và normal. Góc ngang từ lối tập nhìn ra dốc để kiểm chuyển cỏ–đất–đá, độ lặp và chuyển sang địa hình xa.
3. Kiểm trạng thái streaming đã ổn định, thao tác đi/đứng và phép tập trên mặt đất. Tắt rồi bật lại và thử rời vùng tải rồi quay về. Kiểm Console và xác nhận sau khi tắt, hệ thống trả lại đúng TerrainData đầu vào. Guard ngăn ghi alphamap nếu Unity không cấp texture riêng cho bản sao.

Khi bật, bản sao runtime chỉ tồn tại lúc ô này ở trạng thái Ready. Terrain và TerrainCollider cùng tham chiếu nó theo hợp đồng `WorldCell.CollisionReady`. Source assets, thứ tự lớp, cao độ và hình học giữ nguyên. Địa hình chi tiết chuyển sang basemap đã lọc ở 110 m để giảm moiré trên dốc. Tắt preset sẽ trả lại ngưỡng gốc. Các ô xa vẫn dùng proxy có sẵn. Preset này dành riêng cho Player Foundation hiện tại. EnvironmentValidation có bộ mô phỏng nhiệt đọc trực tiếp splat weights; với cảnh dùng bộ mô phỏng đó, cần giải pháp macro blend ở shader trước khi tái sử dụng preset. Forest và Sand lấy lớp gốc; Rock, Arid và Meadow nhận lớp thay thế theo ID. Sóng Perlin hai tần số chuyển tối đa 24% trọng số Meadow sang Arid trong bán kính 80 m quanh `(200, -1300)`, với vùng rìa mờ dần. Trọng số lớp Rock tiếp tục đến từ paint gốc. Vẫn dùng native URP Terrain Lit và blend trọng số sẵn có của ô năm lớp.

| Lớp | Tile | Normal scale | Smoothness |
| --- | ---: | ---: | ---: |
| MeadowGrass | 4,4 m | 0,36 | 0,13 |
| MeadowSoil | 5,9 m | 0,28 | 0,08 |
| MeadowRock | 8,1 m | 0,48 | 0,19 |

Albedo RGB sRGB có mipmap. Normal nhập dạng Normal Map, mipmap và repeat. Màu trung bình được neo theo lớp đảo hiện hành để giảm chênh lệch khi chuyển LOD. Đây là bản matt stylized, metallic 0 trên cả ba lớp.

## Nguồn và tái tạo

- Chi tiết cỏ từ **Grass Ground** của Charlotte Baglioni và đá từ **Rock 06** của Rob Tuytel, Poly Haven CC0 1.0, đã có trong repo từ Patch. Tác giả, URL gốc, giấy phép, phiên bản và SHA-256 đầu vào nằm trong [provenance dự án](../../ThirdParty/Patch/EnvironmentMaterials/provenance.json). Bản Meadow giảm tương phản, khử đường nối ô, phối lại màu và tạo tangent normal dịu từ tín hiệu chi tiết.
- Đất và thành phần noise do MochiGrove tạo. Chạy `python SourceArt/PlayerEnvironmentSources/bake_meadow_surface.py` ở repo với Pillow và NumPy để tái tạo sáu PNG. Giữ các file `.meta` hiện có khi bake lại. Giữ generator như nguồn authoring định kỳ; không đưa generator vào player.
