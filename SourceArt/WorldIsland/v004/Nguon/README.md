# Bản đồ chính — đảo 16 × 16km

Lượt thử miền Bắc do người dùng yêu cầu đã có Rampage Paragon trung lập và Kraken idle trên biển phía băng. Xem [NORTH_AUTHORING.md](NORTH_AUTHORING.md) để tìm actor, chỉnh Blueprint/AnimBP/vật liệu và thử bằng người chơi. Cảnh mới có 62 actor, 775 foliage instances, biển native SingleLayerWater và 3 mesh băng cơ bản; đã giữ qua reopen nhưng chưa đạt chuẩn mỹ thuật. Profile đảo dùng save riêng. Hình dạng v004 và vùng rừng cũ được giữ; khả năng bơi/combat và hiệu năng toàn đảo chưa nghiệm thu.

Người dùng xác nhận ngày 04/11/2026: `/Game/Art/World/WorldIsland/L_WorldIsland` là bản đồ chính của HeoDaDen. Phát triển tiếp trên map này; Opening và Training giữ thành các cảnh riêng. Bố trí cư trú–tài nguyên–giao thương được dựng nháp bằng asset hiện có để duyệt; lore và balance chưa chốt. Giữ hình dạng v004 người dùng đã ưng. Hồ sơ mỹ thuật và danh mục nhu cầu hiện hành nằm tại **[ART_DIRECTION.md](ART_DIRECTION.md)**; tập tham chiếu asset/vùng mẫu cho công cụ authoring nằm tại **[art_requirements.json](art_requirements.json)**. Đây là một hướng mỹ thuật canonical; catalog AssetLibrary vẫn là nguồn quản lý thư viện/nguồn gốc.

Ảnh `Reference.png` là bản gốc người dùng gửi, giữ nguyên byte và có hồ sơ trong AssetLibrary. Nguồn chủ đạo về bản sắc, xã hội, kinh tế, sinh thái và ma lực là `Docs/Content/Ho_so_worldbuilding_CAP_NHAT_SINH_THAI_VUNG_TUYET_2026-11-03.md`; `Docs/Content/Map/Description.md`, Opening và README bổ sung địa danh/hình thức đã chọn. Chương VI của hồ sơ chủ đạo giữ trạng thái DỰ THẢO. Không tự viết lại lịch sử, cư dân, sinh thái hoặc nhân vật.

Bốn ảnh mới trong `References/Quality_*.png` là **chuẩn chất lượng tối thiểu** theo người dùng, không cần sao chép y hệt. Cảnh thử 800 × 800m từ `art_sample.json` có 19.464 native foliage instances, đường/nước PBR và hai nhà nguồn Town/đạo cụ; còn là **bản mẫu chưa đạt chuẩn mỹ thuật**. `hero_composition.json` là dữ liệu góc cận; `cottage_reference.json` giữ cấu trúc 52 mô-đun từ demo vendor. Không nhân rộng trước khi góc bờ sông–sinh hoạt cận đạt tiêu chí trong ART_DIRECTION. Source heightmap vẫn giữ nguyên. Công cụ MCP dùng prefix `world_art_`; các stage giữ phần đã author khi chạy lại, không dựng lại chỉnh tay.

Authoring: chỉnh FoliageType và Foliage Mode dưới `ArtStudy/Foliage`, vật liệu dưới `ArtStudy/Materials`; các nhóm Cottage có root/attachment để kéo cả nhà hoặc chỉnh mô-đun native. Shader nước dùng depth shoreline, SkyLight dùng cubemap ổn định. Dùng `world_art_save` để lưu snapshot rồi `world_art_reload_review` đối chiếu sau mở lại. `python tools/world/island/art_sample_bake.py --validate` kiểm tra dữ liệu và receipt, không dựng lại. Với ảnh, chờ `world_art_capture_status` xác nhận file mới trước khi đổi camera/PIE.

Quyết định mới của người dùng ngày 2026-11-03: **bám bố cục ảnh**, mở khung lên **16 × 16 km**, vùng tuyết là **một cao nguyên liền mạch, chỉ 1–2 đỉnh nổi bật và có đường lên**, không xếp nhiều khối núi riêng. Bản 6km của Gemini và bản nháp v002 đều chưa đạt. Mô tả núi lửa ở phía Đông trong prose cũ được giữ làm nguồn; bố cục bản nháp hiện theo quyết định ảnh mới, chưa tự đổi nội dung worldbuilding.

Người dùng tiếp tục bác bỏ v003 vì đơn điệu, phần giữa phẳng, tuyết phủ theo vùng, rừng/đồng cỏ chưa tách và sông một nét. Bản hiện hành là **WorldIsland_Regional_v004**, xử lý từng vùng trước khi xem tổng thể; giữ khung 16km và ảnh tham chiếu.

`layout.json` là điểm chỉnh chính thức, schema `heodaden.concept_terrain.v2`. `regions` chứa các thông số riêng, không dùng chung một mức nhiễu cho cả đảo:

| Vùng | Cách tạo địa hình và chuyển tiếp |
| --- | --- |
| Cao nguyên | Một khối nâng rộng, hai đỉnh chính, sườn bị chia cắt bởi thung lũng; bớt nhiễu nhỏ trên mặt cao nguyên. Tuyết xét snowline, hướng sườn và độ dốc; mặt đá/tundra vẫn lộ, sườn thấp không bị tô trắng theo tọa độ Bắc. |
| Núi lửa | Sống núi nối, đỉnh chính, núi già/caldera, rãnh xói; lòng caldera là nền trơ. Vật liệu dung nham sẽ là phần trình diễn riêng. |
| Chân núi khô | Pediment/apron ngoài chân đá, có đất khô thoải riêng; độ khô không đồng nghĩa độ dốc. Độ ẩm làm chuyển dần sang đồng cỏ/rừng. |
| Đồng cỏ | Đồi thoải và thung lũng ở nhiều bước sóng; chỉ vùng xây dựng có độ dốc nhỏ, không ép cả trung tâm thành mặt phẳng. |
| Đồi rừng | Địa hình chia cắt hơn, mask rừng độc lập, khoảng trống và hành lang ẩm theo phụ lưu. Mask này chưa phải cây đã đặt. |

Thủy hệ: phân tích lưu vực ở bước ~16m bằng Priority-Flood/D8, lấy topology phân nhánh, uốn lòng dẫn trong thung lũng rồi xẻ bank/bed vào heightfield. Không đưa mặt DEM đã lấp hõm thẳng vào terrain vì nó tạo bậc/phẳng và đường 45°. Rãnh khô núi lửa được tách khỏi ứng viên sông có nước. Raster lòng dẫn được sửa và kiểm tra không tăng cao độ theo hướng hạ lưu. Runoff là proxy do designer đặt, chưa phải lưu lượng đã hiệu chuẩn hoặc mô phỏng khí hậu/nước.

`pass_queries` tìm đường qua địa hình tự nhiên. Không còn profile cao độ đắp thành hai dải ramp. Đây là kiểm tra khả năng đi qua heightfield, chưa kiểm chứng capsule/nav/animation trong UE.

```powershell
python tools/world/island/concept_heightmap.py --study
python tools/world/island/concept_heightmap.py
& 'D:/DevTools/Blender 5.2/blender.exe' --background --factory-startup --python tools/world/island/render_terrain_review.py -- --study 'D:/Starter Game/mochi-grove/ArtBuild/Maps/WorldIsland_Regional_v004'
python -m unittest discover -s tests -p test_concept_heightmap.py -v
```

Sản phẩm tại `ArtBuild/Maps/WorldIsland_Regional_v004`: PNG grayscale **16-bit 4033 × 4033**, bảy mask phủ bề mặt (Snow/Rock/Arid/Forest/Meadow/Sand/Tundra), mask sông, graph `Drainage.json`, ảnh tổng thể và bốn ảnh vùng; `terrain.json` ghi nguồn, scale UE, metric, đường tự nhiên và SHA. `ExportChecks.json` kiểm tra chính PNG đã lượng tử hóa. `Study/` là bản thử 1009 để kiểm tra trước khi xuất đầy đủ.

Mã chia theo trách nhiệm ở `tools/world/island`: `terrain_regions.py` tạo hình/phủ bề mặt, `terrain_hydrology.py` xử lý lưu vực/lòng dẫn, `concept_heightmap.py` xuất/kiểm tra và `render_terrain_review.py` chụp cảnh heightfield độc lập bằng Blender nền. Preview dùng cao độ thật, không tăng Z để làm đồi trông lớn hơn. Không cần mở Editor hay computer use cho các bước này.

Tool không đụng Content/engine. Mặc định giữ output khác revision và chỉnh tay. Trong vòng chỉnh sửa có thể dùng `--refresh-study` hoặc `--refresh-generated`: chỉ tiếp tục khi **mọi file sinh ra còn khớp hash** trong receipt; thay đổi thủ công sẽ chặn ghi đè. Khi cần giữ bản so sánh, chọn output mới trong layout.

Ảnh phối cảnh chỉ cho thấy hình khối địa hình, màu dùng để phân vùng. Thành trì/tường thành đồ sộ, bộ xương rồng, rừng, sông/biển, dung nham, sinh vật và hang/vách nhô là asset/hệ thống riêng; không thể sinh tất cả từ heightmap. Không lấy độ sáng của ảnh concept làm cao độ pixel.

Khung 16km chưa được lấp đầy nội dung. v004 đã nhập thành `/Game/Art/World/WorldIsland/L_WorldIsland`: 1.024 components, 64 World Partition streaming proxies và bảy lớp paint. Tám mẫu collision so với raster xuất lệch tối đa 0,004978m. Cấu hình nhập tại `unreal.json`; authoring qua `tools/world/island/unreal_import.py`. Còn duyệt camera nhân vật, landmark, đường đi, nav, streaming và VRAM trên máy mục tiêu.

`M_MW_Island` là bản sao parent MW, giữ các function texture/PBR/UV-distance gốc và thêm hook mask vùng; `MI_Island` là bản gốc còn giữ để phục hồi. `RegionMaskInfluence=0` dùng mask tự động MW, `=1` áp mask vùng nguồn. Paint Snow/Rock/Arid/Forest/Meadow/Sand/Tundra nằm trong Landscape. Pass bề mặt tiếp theo có `Biomes/M_Biomes` và `Biomes/MI_Biomes`, mask môi trường/tán cây cùng cấu hình tại `biomes.json`. Kiểm tra live trước đợt dựng mỹ thuật 05/11 xác nhận Landscape dùng **MI_Biomes**; receipt `ArtBuild/Maps/WorldIsland_Biomes/Unreal/surface-only.json` ghi canopy thử đã bỏ và Landscape grass outputs bằng 0. Con số cây trong biome-bake receipt là ước tính, chưa phải số cây đã đặt. Bề mặt, chuyển vùng và hiệu năng vẫn chờ duyệt; trạng thái vùng mẫu sau thực thi phải đọc receipt/ảnh mới, không suy từ file cấu hình.

Generator giữ material/MI đã khởi tạo và không nhập lại đè world đã có; sửa tiếp trực tiếp trong Editor. Cây, công trình, cư trú–tài nguyên–giao thương và mặt nước là công việc dựng cảnh/gameplay riêng. Không tái tạo heightmap hoặc san lại terrain trong lượt mỹ thuật. Nguồn phù hợp stylized được ưu tiên; giữ nguồn chính thức chất lượng cao khác phong cách để phối material/ánh sáng hoặc dùng khi còn khoảng thiếu.

Chụp các vùng bằng `tools/world/island/region_review.py` qua MCP `systems_world_review_*`; các góc máy nằm trong `review_views.json`. `review_load` dùng `WorldPartitionBlueprintLibrary.LoadActors` để nạp đủ 1.024 components trước khi chụp, tránh ảnh thiếu vùng sau khi mở editor mới. `review_capture_<id>` chụp trực tiếp UE ở 1920×1080, không sửa material/ánh sáng hoặc lưu map. Ảnh và receipt tại `ArtBuild/Maps/WorldIsland_Regional_v004/Unreal/RegionReview`; nội dung cây/công trình/mặt nước còn thiếu vẫn được giữ đúng trạng thái trong ảnh.

Hướng dẫn kích thước và scale: [Epic Landscape Technical Guide](https://dev.epicgames.com/documentation/en-us/unreal-engine/landscape-technical-guide-in-unreal-engine). Bản đảo cũ là Static Mesh; gán material Landscape không biến nó thành Landscape, và 2048 không phải kích thước Landscape được đề nghị trong bảng của Epic.

## Tham khảo đã đối chiếu và phần áp dụng

- [USGS — Pediments and Alluvial Fans](https://pubs.usgs.gov/of/2004/1007/fans.html): chân núi có bề mặt thấp, thoải và tích tụ vật liệu. Áp dụng thành vùng khô thoải riêng bên ngoài lõi núi; không áp màu đá bằng một ngưỡng slope duy nhất.
- [NPS — Colorado Plateau](https://www.nps.gov/articles/the-colorado-plateau.htm): mặt cao nguyên bị chia cắt bởi hệ thung lũng. Áp dụng khối cao nguyên nối và khe thoát nước, không xếp một dãy đỉnh riêng rồi san mặt xung quanh.
- [NSIDC — Science of Snow](https://nsidc.org/learn/parts-cryosphere/snow/science-snow): độ cao, địa hình/hướng sườn và điều kiện môi trường ảnh hưởng tuyết. Các hệ số snowline/aspect ở đây là lựa chọn mỹ thuật có điều khiển cho thế giới giả tưởng.
- [Génevaux và cộng sự, 2013 — Terrain Generation Using Procedural Models Based on Hydrology](https://perso.liris.cnrs.fr/apeytavi/website/publication/hal-01339224/), [Procedural Riverscapes, 2019](https://diglib.eg.org/items/555e713d-c93f-4c7c-987e-674f7153d34d): tham khảo quan hệ giữa drainage graph, hình thung lũng và lòng dẫn. Bản triển khai này dùng topology D8 và heuristic riêng; không phải cài đặt lại đầy đủ hai công trình.
- [Barnes và cộng sự — Priority-Flood](https://doi.org/10.1016/j.cageo.2013.04.024): tham khảo xử lý hõm DEM để tìm drainage. Mặt đã fill chỉ phục vụ phân tích; địa hình hiển thị vẫn giữ relief rồi được xẻ theo mạng dẫn.

Các kiểm tra số không nghiệm thu mỹ thuật. Cần xem cận từng vùng, chuyển tiếp và camera người chơi trước khi nhập/thay map.
