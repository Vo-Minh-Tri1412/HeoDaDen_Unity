# ENV3 · Rìa Rừng Đông trong game · 03/12/2026

## Học được gì

| Vấn đề thấy ở ENV1 | Quy tắc dùng cho v005 |
| --- | --- |
| Nhìn trên cao, khoảng trống nhỏ lặp lại và xé vụn tán. Ảnh 4 và 7 cho thấy tán nối theo cả sườn. | Tăng kích thước mảng rừng từ 155 lên 225 m và tăng vai trò mask rừng. Độ lõm, hướng sườn và ẩm tiếp tục định vị các mảng rừng. |
| Cây cùng cỡ dễ đọc thành hàng. Đồng cỏ có nhiều cây lẻ nhìn như các cọc bằng nhau. | Rải ứng viên của lớp dày trên lưới nhỏ hơn, rồi lọc khoảng cách. Tán rừng có dải kích cỡ rộng hơn. Cây lẻ đồng bằng thưa hơn và dồn vào cụm lớn hơn. So với ảnh 15, phần cần kiểm là độ liền của bãi cỏ giữa các cụm. |
| Ngưỡng cũ đạt mật độ tối đa khi mask mới 40%. Ở giữa hai biome, cả hai có thể rải hết mật độ. | Profile rừng và đồng bằng tăng dần từ 15% tới 85% mask. Các lớp bìa vẫn theo độ phủ của tán. Dải chuyển tiếp áp dụng ở mọi vùng đánh giá hai profile này. |
| Đất thay màu theo từng dấu tán và nhiễu nhỏ, sinh đốm xanh khi cỏ xa bị cắt. | Màu nền chạy theo mảng ẩm cỡ 110 m và tán dự kiến. Dấu tán thật chỉ điều chỉnh nhẹ dưới cây. Dốc và gờ vẫn làm lộ đá. Khe ẩm vẫn có rêu. Xem lại ở các khoảng cách gần và xa như ảnh 3, 5 và 15. |

- **Procedural Terrain Painter.** Mã và tài liệu gói tải về ghép độ cao, độ dốc, độ cong, hướng sườn, nhiễu và texture mask với dải chuyển mềm. Pipeline của dự án đã có hai vòng lấy mẫu độ lõm và độ ẩm. Giữ chúng làm tín hiệu địa hình và giảm nhiễu màu ở cự ly ngắn. Độ ẩm này là ước lượng từ địa hình, chưa có dữ liệu dòng chảy.
- **MicroSplat.** Tài liệu kèm gói cho thấy cách đổi tần số lấy mẫu theo khoảng cách, noise theo texture và trộn stochastic để giảm lặp. Tách màu theo quy mô lớn trong alphamap, giảm độ lệch màu và đặt ba chu kỳ lặp khác nhau cho nền cỏ. Chống lặp UV ở shader còn cần ảnh trong game và số đo GPU.
- **Vista.** Cache Asset Store và thư mục đã kiểm thiếu Vista Personal. Tài liệu công khai mô tả dải chuyển của mask và quy tắc chồng hoặc thay thế cây/cỏ khi hai biome gặp nhau. Dải chuyển mật độ trong profile áp dụng nguyên tắc này. [Vista · Biome blending](https://docs.pinwheelstud.io/vista/docs/multi-biome-workflow/how-vista-blends-biomes.html) · [Vista · Population blending](https://docs.pinwheelstud.io/vista/docs/multi-biome-workflow/population-blending.html)

Hai gói có sẵn được trích mã và tài liệu vào thư mục tạm ngoài repo để đọc. Pipeline dùng URP và asset đã có của dự án. Hiệu quả sau sửa cần đối chiếu bằng ảnh trong game.

## Khu đi bộ

- Khu 1.280 × 1.280 m có tâm tại X 2746, Z −556 trên v005. Trong scene, tâm khu là X 0, Z 0. Bake đọc độ cao, mask, nhiễu và cây theo tọa độ đảo. Mã chỉ bake một vùng, với quy tắc chung cho toàn đảo.
- TODO(author) Hai trại, tổ, trứng, điểm lính/dân, ngựa, thú và hướng nhìn khi vào là vị trí tạm. Layout nguồn nằm ở Assets/MochiGrove/TitanMission/Content/Sandbox/V005 Mission Layout.asset. Khi bake, các vị trí được chiếu xuống terrain. ID tuyến giữ theo nhiệm vụ đang dùng. Các thử thách sông/băng thuộc cảnh v004.
- TerrainCollider của v005 nằm trong scene. WorldStreamer vẫn báo khi ô sẵn sàng và khi rời ô cho nhiệm vụ và môi trường. Khu này dùng một ô, cỏ lưới 4 m và khoảng vẽ 60 m, cây dùng LOD và khoảng vẽ 380 m. Chưa có số đo trên máy đích.
- Profile Windows riêng chứa BootV005 và TheBlueSandboxV005. Đường Boot gốc vẫn dẫn tới v004. Hai bản hiện dùng ba ô lưu chung. Dành một ô trống cho v005 và tiếp tục ô đó trong profile v005. Chưa có chuyển đổi tọa độ save giữa hai đảo.

## Cách chạy và lấy ảnh

1. Khi Unity rảnh, mở Unity 6000.6.9f1 với -force-d3d11. Chọn **MochiGrove → World Island → Ecosystem → Bake playable v005 area**. Batch dùng -executeMethod MochiGrove.TitanMission.Editor.V005PlayableScene.BakeFromCommandLine. Profile và cảnh sinh vào Assets/MochiGrove/World/Generated/Ecosystem/PlayableV005. Bake mặc định dùng profile đã lưu. MOCHI_ECOSYSTEM_RESET=1 nạp lại defaults. Tái dùng cache variant ENV2 khi còn khớp.
2. Trong **File → Build Profiles**, chuyển sang **TheBlueV005-Windows**. Mở BootV005.unity, bấm Play rồi chọn **New Game → một ô trống**. Dùng W để lên sườn phía đông và chuột để vòng vật cản. Về v004 bằng cách chuyển sang danh sách scene gốc rồi mở Boot.unity.
3. Với profile v005, chạy PlayMode NewGameOnV005SpawnsTuxedoAndWalksThirtyMetresOnTerrain. Chạy toàn bộ EditMode và PlayMode với profile gốc để kiểm hồi quy. Ghi tổng thực tế từ XML mỗi lượt.
4. Để lấy ảnh, chạy lại ca v005 có đồ họa, trỏ MOCHI_ENV3_WALK_OUT tới một thư mục mới ngoài repo. Ca kiểm dùng phím W và camera người chơi. Route thẳng hướng đông đi từ đồng cỏ qua rìa rừng. Nếu dốc hoặc cây cản, vòng qua khi chơi tay và ghi rõ route thực tế. Overview.png nhìn từ trên. Plain.png, Transition.png và Forest.png có thể đối chiếu với ảnh 15, 4/7 và 3/5 của tác giả.
5. Ghép các khung Walk-*.png thành Walk-v005.gif bằng FFmpeg. Kiểm GIF và ảnh overview trước khi gửi tác giả.
