# Đảo v004 trong Unity

Đây là nền địa hình để phát triển game: đảo gốc 16 × 16 km, thêm khoảng 127 m đáy biển mỗi cạnh, 64 ô Terrain và địa hình giản lược ở xa. Màu đất hiện tại dùng để kiểm tra phân vùng. Forest là lớp nền rừng, chưa phải cây đã được đặt. Mặt biển là mốc cao độ, chưa có mô phỏng nước hoặc bơi.

## Mở và đi thử

1. Mở project bằng Unity **6000.6.9f1**.
2. Chọn **MochiGrove → World Island → Open island**. Lưu cảnh đang chỉnh trước khi đổi cảnh.
3. Nhấn **Play**, chờ khu vực xuất phát tải xong rồi chọn cửa sổ Game.
4. **WASD** di chuyển; giữ chuột phải để nhìn; **Shift** tăng tốc; **Space** nhảy khi đi bộ.
5. Nhấn **F** đổi giữa đi bộ và bay. Khi bay, **Q/E** hạ/nâng độ cao.

Điều khiển thử tự chờ collider khi khu vực chưa tải. Muốn tích hợp nhân vật thật, truyền Transform của nhân vật cho `WorldStreamer.SetFocus`. Công cụ dịch chuyển hiện tại là tiện ích thử địa hình, không thay thế hệ thống dịch chuyển gameplay.

## Chỉnh địa hình hoặc paint tại một chỗ

1. Trong Project, mở `Assets/MochiGrove/World/Generated/v004/Cells`.
2. Chọn scene ô muốn chỉnh, rồi dùng **MochiGrove → World Island → Open selected cell for authoring**.
3. Chọn đối tượng **Terrain**. Dùng công cụ Sculpt/Paint Texture của Unity và Terrain Tools.
4. Đặt cây, đá, prefab sau này dưới **Content** của ô để chúng có cùng vòng đời tải/dỡ với ô đó.
5. Lưu thay đổi. Chọn **Rebake distant terrain from authored cells** để hình địa hình xa theo phần đã author.

Không di chuyển, xoay, đổi scale hoặc đổi kích thước của Terrain để chỉnh bố cục. Các ô có tọa độ và biên chung cố định. Dùng brush để thay đổi cao độ bên trong hệ tọa độ đó; sau khi sửa biên, mở ô liền kề để giữ đường nối.

## Gán bề mặt cho từng vùng

Chọn **MochiGrove → World Island → Select surface palette**.

Palette có bảy lớp ban đầu: **Snow** (tuyết), **Rock** (đá), **Arid** (đất khô), **Forest** (đất rừng), **Meadow** (đồng cỏ), **Sand** (cát), **Tundra** (đất vùng lạnh).

- Mở TerrainLayer mẫu trong `Authoring/v004/Surfaces`, thay Diffuse, Normal Map, Mask Map và kích thước lát theo mét.
- Normal Map phải được Unity import dưới dạng Normal Map. Với URP Terrain Lit, Mask Map dùng R: metallic, G: ambient occlusion, B: height, A: smoothness.
- Màu kiểm tra dùng Smoothness Source = **Constant Only**. Nếu chọn Diffuse Alpha Channel, alpha opaque có thể làm bề mặt bóng mạnh dù thanh Smoothness đang đặt thấp.
- Chọn **Apply palette and rebake distant terrain** để cập nhật các bản TerrainLayer theo ô. Lệnh giữ thứ tự và trọng số paint đang có; không vẽ lại mask nguồn.
- Muốn hai vùng rừng dùng bề mặt khác nhau, nhân bản TerrainLayer mẫu, thêm một mục palette với ID riêng, ví dụ `ForestEast`, rồi thêm layer đó bằng công cụ Paint Texture tại nơi cần thay đổi. Sau đó chạy Apply palette.
- ID dùng chữ, số, `_` hoặc `-`; mỗi biến thể phải có ID riêng. Không đổi tên hoặc sửa trực tiếp các layer sinh ra dưới `Generated/v004/Layers`.

Material tổng của Terrain phải hỗ trợ Terrain. Công cụ dựng màu địa hình xa hiện hỗ trợ **URP Terrain Lit**; nếu dùng shader riêng, cần bổ sung và kiểm chứng baker tương ứng trước. Material cho nước, đá hoặc công trình được gán trên mesh riêng.

## Nhập lại nguồn và tạo revision mới

Nguồn nguyên trạng nằm tại `SourceArt/WorldIsland/v004`, gồm provenance và hash. Cache RAW cho Editor nằm trong `Library/WorldIslandSource/v004`; game không đọc PNG, JSON nguồn hoặc Python lúc chạy.

Các lệnh thực hiện theo thứ tự: **Validate source → Build 2x2 pilot → Validate 2x2 pilot → Build complete island**. Cụm thử phải đạt trước khi dựng toàn đảo. Chạy lại cùng revision hoàn chỉnh là thao tác kiểm tra và giữ nguyên asset/GUID; nguồn thay đổi hoặc nội dung đã chỉnh tay sẽ chặn việc ghi đè.

Để nhập revision khác, giữ nguyên v004, tạo bản nguồn và ImportSettings riêng. Đổi Revision, Source Directory, Cache Directory và Generated Directory sang đường dẫn mới; chọn ImportSettings đó trước khi chạy các lệnh. Công cụ hiện kiểm tra định dạng nguồn 4033 × 4033 của pipeline v004, không tự suy diễn định dạng khác.

Nếu máy khác thiếu thư viện chuyển đổi, dùng Python và cài `Tools/WorldIsland/requirements.txt`. Unity cần Addressables **2.11.2**, Terrain Tools **5.3.3** và Test Framework của Editor.

## Các giới hạn được giữ rõ

- `Drainage.json` chưa có trong bộ giao: chưa dựng hệ thống sông, nước chảy hoặc suy diễn thủy hệ từ mask sông.
- Chưa có cây, thành phố, nhiệm vụ, NavMesh toàn đảo hay nội dung gameplay.
- Hang và vách nhô cần mesh bổ sung, kết hợp Terrain holes khi triển khai.
- Thay đổi paint/cao độ cần cập nhật proxy xa và build lại Addressables trước khi phát bản Player mới.
- Bằng chứng kiểm tra và receipt nằm tại `Docs/WorldIsland/Verification` và `Docs/WorldIsland/Receipts`. Các số liệu Editor và Player phải được đọc riêng.

Bản Windows để đi thử độc lập nằm tại `D:/Starter Game/IslandV004Evidence/20261114T202215Z/WindowsPlayer03/WorldIsland.exe`. Chạy bình thường để tự điều khiển; tham số `-worldBenchmark` chỉ dành cho lượt tự động đo rồi thoát.
