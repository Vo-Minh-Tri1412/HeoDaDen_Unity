# Hồ sơ tích hợp đảo v004

Ngày thực hiện: 15/11/2026. Hướng dẫn thao tác: [HUONG_DAN.md](HUONG_DAN.md).

## Trạng thái kiểm chứng

- Đã dựng 64 TerrainData, 64 scene ô, proxy xa, catalog, scene nền và build profile Windows.
- Editor: 9 EditMode và 3 PlayMode đạt ở lượt cuối sau rà soát.
- Bản Windows cuối: Succeeded, **0 lỗi**, 34 cảnh báo shader/package có sẵn; Build Layout có **0 asset bị nhân đôi**.
- Player cuối chạy đủ **20 vòng / 80 dịch chuyển**, 4.800 frame mẫu; tối đa 15 ô resident trong hành trình đo, 0 thao tác chờ và cân bằng handle bằng 0. Một lượt chẩn đoán độc lập 20 vòng cũng đạt.

## Nguồn và hình học

Nguồn do người dùng cung cấp tại `D:/Desktop/MochiGrove_KiemKe_2026-11-13/04_Hinh_dang_dao_v004`. Bản giữ nguyên byte và provenance nằm trong `SourceArt/WorldIsland/v004`. Không có asset mua thêm hoặc hình ảnh sinh mới trong lượt này.

Heightmap gốc 4033 × 4033, grayscale 16-bit, rộng 16.000 m. Pipeline giữ nguyên mẫu, thêm 32 mẫu đáy biển mỗi cạnh thành 4097 × 4097. Lưới 8 × 8 ô, mỗi ô 513 × 513; một đơn vị Unity bằng một mét, Bắc là +Z. Encoding −180..3020 m, mực biển Y=0.

Cụm 2 × 2 đã kiểm tra 1.024 ray collider. Sai số lớn nhất: cao độ 0,0395069122 m, collider 0,03950119 m; độ lệch biên 0 m. Phép thử render GPU xác nhận pha UV nối liên tục, chênh màu lớn nhất qua đường biên 1/255. Báo cáo: `Verification/pilot-v004.json` và `Verification/pilot-uv-probe.png`.

## Quyền sở hữu và chỗ mở rộng

- **IslandDefinition** giữ hệ tọa độ, lưới, điểm xuất phát và cấu hình tải. Tham số địa hình được kiểm tra với nguồn trước khi dựng.
- **WorldCellCatalog** giữ ID, bounds và AssetReference scene. Scene nền có 0 dependency TerrainData; metadata không giữ cả đảo trong RAM.
- **WorldStreamer** sở hữu handle tải/dỡ, collider sẵn sàng, nối Terrain và chuyển đổi giữa terrain thật/proxy. Mặc định tải 3 × 3, giữ trong 5 × 5, tối đa hai thao tác đồng thời.
- **TerrainSurfacePalette** giữ mẫu bề mặt. Biến thể vật liệu được thêm bằng asset và ID, rồi paint bằng công cụ Unity. Các bản layer theo ô có offset theo tọa độ thế giới.
- **Content** của từng ô là nơi author prefab tương lai để chúng tải/dỡ cùng ô. Chưa đưa hệ thống gameplay hoặc save mới vào project.
- Runtime không đọc nguồn PNG/JSON/Python. Importer, baker, công cụ palette và xác minh nằm trong assembly Editor; test được tách khỏi Player.

## Kiểm thử đã thực hiện

Sáu kiểm thử Python kiểm tra đọc PNG 16-bit, thứ tự hàng, padding, mẫu biên, lưu nguồn đúng byte và từ chối ghi đè bản nguồn đã chỉnh.

Chín kiểm thử EditMode bao gồm tọa độ lưới, từ chối cấu hình sai, hợp đồng material Terrain, biên proxy giữ đủ mẫu, cập nhật palette giữ nguyên toàn bộ trọng số paint/GUID và receipt chặn sửa đổi thủ công.

Ba kiểm thử PlayMode dùng scene thật: đi qua bốn vùng, capsule vượt biên ô và dừng bộ tải khi đang có yêu cầu tải. Chúng kiểm tra collider, giới hạn số ô và cân bằng handle; không dùng loader giả.

XML cuối: `D:/Starter Game/IslandV004Evidence/20261114T202215Z/EditMode-final.xml` và `PlayMode-final.xml`. Các lượt lỗi trước đó được giữ riêng, không ghi đè kết quả.

Sau sửa material/build policy, 9 EditMode được chạy lại tại `EditMode-buildfix.xml`. Bản sao XML trong `Verification` trỏ tới các lượt kiểm chứng phù hợp.

## Số đo Player

Đo bằng Development Player, Direct3D 12, 1920 × 1080, RTX 3050 Laptop 4 GB. Không áp dụng số này cho cảnh đã có foliage/công trình hoặc game hoàn chỉnh.

| Chỉ số | Lượt Player cuối |
|---|---:|
| Median frame | 8,35 ms |
| P95 frame | 17,68 ms |
| CPU frame trung bình | 9,01 ms |
| GPU frame trung bình | 2,75 ms |
| Bộ nhớ Unity cấp phát đỉnh | 328.425.259 byte |
| Bộ nhớ đồ họa driver do Unity báo | 465.812.431 byte |
| Working set process, bộ lấy mẫu ngoài | 975.331.328 byte |
| VRAM toàn thiết bị, bộ lấy mẫu ngoài | 1.716 MiB |

VRAM toàn thiết bị gồm cả Editor và ứng dụng khác. WorkingSet64 bên trong Mono trả 0 nên không dùng trường đó để tuyên bố RAM process. CSV bên ngoài là nguồn working set. Sau warm-up, hồi quy bộ nhớ theo từng điểm dừng không có xu hướng tăng tuyến tính; số liệu thô nằm tại `Verification/player-streaming.csv` và `player-validation.json`.

Lượt cửa sổ ẩn đầu tiên chỉ có giá trị kiểm tra tải/dỡ; nó không render đầy đủ, không có GPU timing và không được dùng để tuyên bố tốc độ hình ảnh. Lượt Player cuối có vài cảnh báo native JobTempAlloc về vòng đời bốn frame; lượt chạy lại với cờ chẩn đoán 20 vòng không tái hiện. Không có managed exception hoặc lỗi bộ điều phối trong các lượt đạt. Cảnh báo native không được tuyên bố là đã sửa dứt điểm.

## Rà soát và đơn giản hóa

Đã rà soát đường tải/dỡ, callback sau disable/re-enable, trường hợp lỗi, tham chiếu scene, UV, biên proxy, asmdef và chặn ghi đè dữ liệu. Đã sửa việc giữ ownership khi unload lỗi và việc frame ô trong Scene View theo tọa độ thế giới.

Các vòng lặp catalog trong đường chạy thường xuyên dùng truy cập theo chỉ số để tránh boxing enumerator qua IReadOnlyList. Giữ các helper nhập nguồn, receipt, texture readback và scene bake vì chúng bảo vệ các ranh giới thực tế. Không mở rộng refactor sang code có sẵn.

Đây là quy trình một người ghi, tự rà soát và kiểm chứng trực tiếp. Repo chưa có HEAD nên không có candidate worktree/tree SHA theo crossworking; không tuyên bố có review độc lập hoặc đã chạy đủ quy trình upstream đó. Staged content được đối chiếu với bản binary diff baseline; không stage, commit hoặc push. Git status có làm mới stat-cache trong index, nhưng toàn bộ staged diff giữ nguyên byte.

## Thay đổi môi trường phải ghi nhận

Hai package được thêm qua Package Manager: Addressables 2.11.2, Terrain Tools 5.3.3. Addressables thêm config object vào EditorBuildSettings, giữ cảnh SampleScene và các config object cũ.

Khi mở project, mã cài đặt Odin có sẵn hoàn tất việc chuyển các file `_tmp`, khai báo symbol và tự dọn upgrader. Agent không sửa mã vendor. URP tự cập nhật các trường version/prefilter shader khi render/build; delta được lưu cùng baseline để phân biệt với thay đổi thủ công.

Build có bật Frame Timing Stats để đo CPU/GPU và khôi phục giá trị cũ trong `finally`. Giá trị sau build phải được đối chiếu trước bàn giao.

Đã đối chiếu: Frame Timing Stats về 0. Nhập lại cùng nguồn giữ nguyên cả 670 file `.meta` của revision. Nguồn giữ nguyên byte, đủ metadata, không GUID trùng và nội dung staging Git không đổi; xem `Verification/final-static-validation.json`.

Build đầu phát hiện ba shader detail Terrain bị nhân 64 lần và compute shader Inference báo hết bộ nhớ khi biên dịch. Ba shader được đăng ký dùng chung. Build policy riêng cho world chỉ loại compute kernel AI khi kiểm tra dependency xác nhận không có model AI được world tham chiếu; package AI không bị gỡ hoặc chỉnh sửa. Bản cuối loại 752 kernel không dùng, không còn lỗi build. Mẫu bề mặt cũng đặt rõ `ConstantOnly` cho smoothness để texture alpha opaque không làm đất bóng gương.

## Mặc định có chủ ý và phần còn lại

- Converter phiên bản 1 kiểm tra riêng schema nguồn v004, kích thước 4033 và encoding đã giao. Không tự suy diễn định dạng khác.
- Bảy màu bề mặt là màu kiểm tra, được khởi tạo tập trung; asset palette là nơi chỉnh tiếp. Không phải mỹ thuật hoàn thiện.
- Các waypoint đo thử đại diện cho đồng cỏ, cao nguyên tuyết, vùng núi lửa và đồi rừng. Chúng là dữ liệu chẩn đoán, không phải spawn gameplay.
- Windows là nền tảng kiểm chứng hiện tại. Chưa nghiệm thu mobile, nội dung cây/công trình dày đặc hoặc ngân sách hiệu năng của game hoàn chỉnh.
- Graph sông `Drainage.json` thiếu trong bộ giao. Chưa có nước chảy, bơi, foliage, thành phố hay NavMesh toàn đảo.
- Baker xa hiện khớp hợp đồng URP Terrain Lit; shader riêng cần baker riêng được kiểm tra.

Nguồn gốc, receipt và bằng chứng được giữ có chủ ý. Cache RAW trong Library phục vụ nhập lại, có thể tái tạo bằng công cụ đã ghi nhận. Tài sản thử có ID riêng được dọn ngay sau kiểm thử; không xóa cache Unity hoặc tài sản của người dùng.

Bản Player cuối: `D:/Starter Game/IslandV004Evidence/20261114T202215Z/WindowsPlayer03/WorldIsland.exe`. Hai thư mục build cũ `WindowsPlayer` và `WindowsPlayer02` trong cùng vùng bằng chứng được giữ vì hệ thống tự động chặn thao tác xóa. Log, build layout, lượt thất bại, dữ liệu profiler và backup symbol của build được giữ để đối chiếu. Không có file scratch trong root project hoặc Assets ngoài tài sản/công cụ cần thiết.

Đã đóng Editor sau kiểm tra để flush thiết lập native: cả Frame Timing Stats và Unity Connect Enabled đã về 0 trên file, giữ giá trị baseline. Thư mục Build Profiles rỗng do API Unity tạo được giữ làm đích mặc định cho lần tạo profile kế tiếp.
