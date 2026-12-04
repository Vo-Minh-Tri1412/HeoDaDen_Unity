# Môi trường và đảo v005

**Đã chốt · 04/12/2026: đảo v005 là đảo chính thức. Bỏ đảo v004 và mọi thứ thuộc về nó** (scene, ô, prefab, ca kiểm, đường chơi). Đường bờ và sơ đồ v004 bên dưới chỉ còn là tư liệu lịch sử. Trước khi xóa, Lead lập danh sách ảnh hưởng và kế hoạch chuyển để các hệ gameplay, lab và ca kiểm chạy trên v005.

**Đã chốt · 01–03/12/2026.** Khi làm lại đảo, giữ đường bờ v004 nhìn từ trên cao và vị trí tương đối của các vùng từ tư liệu tác giả. Tập trung Rừng Đông, Đồng Bằng Trung Tâm và Cao Nguyên Tuyết. Dùng lại thư viện phù hợp, kê phần thiếu. Dừng Infinigen ngày 02/12, dùng phân bố sinh thái bằng dữ liệu trong Unity. Mặt đất, địa hình, phủ vật liệu và quần thể phải tuân luật trên toàn v005. Cảnh cắt chỉ cho xem luật ở một chỗ. [Hồ sơ môi trường](../../Environment/) · [Bàn giao v005](../../Environment/Ecosystem/HANDOFF-20261203.md)

| Vùng | Hướng thử |
| --- | --- |
| Rừng Đông | Đọc lớp tán và bìa theo địa hình, trảng/gò cỏ, sương và tia sáng; cây lớn đã tương đối ổn, thêm bụi, cây nhỏ, đá, độ đa dạng và độ sáng lá. |
| Đồng Bằng Trung Tâm | Đọc dải cỏ/hoa, cụm cây và khoảng trống, lòng dẫn và bãi cỏ ven sông. Tham chiếu thảm cỏ, đai vân sam, địa hình karst, ruộng và tre. |
| Cao Nguyên Tuyết | Đọc sườn liền, tuyết bám tán, thông/vân sam và đá, khoảng trống tuyết, nước xanh ở bối cảnh phù hợp. |
| Kinh đô | Cảnh 09, vật liệu cổ và ánh sáng mới. Vị trí địa hình và cỡ vùng còn mở. [Quy hoạch ba vòng](02-The-gioi.md#kinh-đô-trong-bản-chơi) |

Bộ 16 ảnh tác giả gửi là sở thích hình ảnh. Lead giữ bên ngoài repo tại `D:/Starter Game/References/Ecosystem/UserPreference-20261203`. So theo bộ ảnh trước build và gom phản hồi vào một lượt. Công cụ Procedural Terrain Painter, MicroSplat và Vista là tài liệu học cho cách làm địa hình, phân bố và bề mặt. [Đối chiếu A–F](../../Environment/Ecosystem/ENV1-AF-20261203.md) · [Vật liệu phản ứng](../../Environment/Ecosystem/ENV2-ReactiveMaterials.md)

**Đi dạo trước khi bake.** Tác giả muốn một khu đủ rộng vào bản chơi để tự đi dạo trước. Sau khi xem mới tính mở rộng, kiểm biên ô và bake toàn đảo. Ưu tiên tích hợp gameplay trước việc bake/mẫu VFX theo lời chốt tối 03/12. Khu đi dạo là điều kiện kiểm trước bake, không phải ưu tiên cao hơn gameplay. [ENV3 · Đưa vùng vào bản chơi](../../Environment/Ecosystem/ENV3-PlayableV005.md) · [Tiến độ](../PROGRESS.md)

## Vị trí trong sơ đồ v004

Sơ đồ khảo sát ngày 25/11 dùng thước 0–4 km và bắc ở trên. Cảnh 09 xác định ở cấp kinh đô. Tuyến vàng đi từ tuyết qua đồng bằng, hướng tới sườn hoặc nhánh tường. Dấu tím, lam và nét cyan là vị trí hoặc đường nhìn khảo sát. [Bản đồ v004](../CreativeDirection/WORLD_PLAN.png)

| Đề xuất | Cơ sở và việc cần kiểm |
| --- | --- |
| Thung lũng đông xuống đồng bằng | Tuyến `east_natural_valley`, ưu tiên vùng thấp, dốc thấp, ít giao lòng dẫn, giữ Rừng Đông ở phía đông. Đối chứng `west_to_central_saddle`. Đo chỗ quay, thân/bước Titan, bề rộng, lối vượt và chỗ che. |
| Kinh đô chân cao phía nam | Vùng thoải ở rìa nam, dốc lên về nam/đông nam. Cửa sổ mẫu v004 800 × 720 m có dốc trung vị 9–12 độ. Chưa khóa diện tích, vị trí cổng hay chỗ đặt Cảnh 09. |
| Vai sườn đông bắc | Một cặp điểm nền v004 khoảng 245 và 312 m cho đường nhìn thử trên địa hình trần. Lùi sau gờ có thể mất tầm nhìn. Kiểm theo tường/nhà, tầm mắt, vị trí lính/dân và silhouette thật của proxy. |
| Hồ phía tây Vòng 2 | Quan hệ chợ ven hồ đã chốt. Bồn thấp phía tây cụm kinh đô là chỗ thử, cần kiểm bờ, nguồn, mực và nền chợ. Hõm núi lửa cổ về tây nam là địa hình khác, chưa xác nhận có nước. |
| Biên vùng | Nhãn Rừng Đông theo mask sườn phía đông. Ranh sinh thái, hành chính và gameplay chờ xác nhận. |

Đề xuất blockout hub ba trạm dạng vòng đi bộ, khối thử phố neon và thư viện có thể dời, rải tin lịch và điểm hẹn. Hành lang Titan gồm đầu tuyết, lòng dẫn và nơi giấu trứng ở đồng bằng, rồi tách thử vai sườn/tường. Đo proxy 25 m trên hai hướng, ghi ID ô và giữ thể tích cho thân, khối che và tầm nhìn. Chơi riêng ca dân về báo, người uy tín, công khai tại tường và lính phát hiện trước. Thử cầu băng, khói, ánh sáng và mùi ở đúng ảnh hưởng quy luật. [Luật A1–A6](03-Nhiem-vu-The-Blue.md) · [Đo địa hình v004](../../../SourceArt/WorldIsland/v004/terrain.json)

| Phần còn mở | Quan hệ nguồn cần giữ |
| --- | --- |
| Ngoài khung đảo | Phía Bên Kia Lục Địa và Vùng Đất Chết. Hướng, cự ly, bến nối còn mở. |
| Biết vùng, chờ tọa độ | Làng Phép Thuật ở Cao Nguyên Tuyết. Hợp Chủng Liên Minh Rừng Đông và Rừng Nguyên Sinh ở Rừng Đông. Viện nghiên cứu cao cấp ở Thành ngoài. Hai nông trại ở Vương Quốc Ánh Sáng. |
| Chờ gắn theo địa hình | Rừng Tây, Rừng Long Cốt, Công xưởng lục địa, Vùng Đất Của Rồng, Long Thành. Núi lửa và liên hệ rồng ở phía đông lục địa chưa xác định hình chiếu trên v005/v004. |
| Chờ tuyến và phạm vi | Cổng Tây, Cổng Bắc, hai doanh trại, Trạm trú ẩn, Xưởng Thép Ở Lòng Núi Lửa, Thung Lũng Magma, Đường Thép, Tiến về phía Nam. |

## Tài nguyên

So song song thư viện staged trong dự án, Patch, Sketchfab, BlendSwap, Poly Haven, AmbientCG, Fab/Quixel Megascans và Unity Asset Store theo hình, giấy phép và URP. Blender chạy cục bộ. Patch cloud chỉ theo yêu cầu riêng. Giữ nguồn, tác giả, giấy phép và hash. Lead dùng phiên đã đăng nhập nếu cần tải, cần tác giả đồng ý từng lần thêm vào My Assets hoặc chấp nhận EULA. [Kho tài nguyên](../../Environment/AssetInventory/README.md) · [Quy trình nguồn](../../../.agents/ASSET_MCP.md)
