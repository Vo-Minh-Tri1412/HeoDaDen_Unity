# HeoDaDen · Quy hoạch đảo v004 và tuyến The Blue

**Cập nhật nhiệm vụ A1–A6.** Sơ đồ thể hiện một hành lang dẫn dụ qua đồng bằng và hai cách công khai khả dĩ ở đầu kia. Phát hiện của lính vẫn mở nhánh chơi. Công chúng biết và tổng truy quét phụ thuộc nguồn tin hoặc điều kiện đặc biệt. [Quy tắc A1–A6](WORLD_AND_MISSION.md)

**25.11.2026 · Phương án khảo sát của World & Level Design.** Sơ đồ nhìn từ trên xuống, bắc ở phía trên. Thước 0–4 km theo lưới địa hình v004. Dấu và nét đứt chỉ hướng khảo sát, vị trí và phạm vi sơ bộ.

![Quy hoạch đảo v004 và tuyến The Blue](../CreativeDirection/WORLD_PLAN.png)

## Hai phần của bài thi

- **Mở màn · Cảnh 9.** Hình thoi tím định danh cảnh mở màn ở cấp **Kinh đô Ánh Sáng**. Tuxedo làm các việc nhỏ, có thể thu lịch NPC, rồi được Mèo mướp đưa đi chuẩn bị chiến dịch. Vòng thành và điểm mở màn cụ thể còn mở. [Quy hoạch ba vòng thành](CAPITAL.md)
- **Nhiệm vụ · Mượn chân của tôi từ người khổng lồ.** Tuxedo giấu trứng để dẫn The Blue từ vùng tuyết qua **Đồng Bằng Trung Tâm**. Làng cần áp lực dư luận để đàm phán tăng ngân sách phòng thủ. Tuxedo biết sẽ phải đánh chặn Titan khi nó tới gần thành. Tuyến vàng minh họa hành lang tới vai sườn khảo sát. Diễn biến đánh chặn phụ thuộc nhánh.
- **Công chúng biết.** Dân ngoài thành chứng kiến rồi mang tin, hoặc NPC uy tín chứng kiến ngoài thành, sống sót và trở về, đều có thể tạo nguồn tin công khai. Sườn là một nơi khả dĩ để dàn cảnh chứng kiến. Ô riêng **Tại tường** thể hiện cách khác: khi The Blue tới tường và dân trong thành nhìn thấy, điều kiện công khai tự hoàn thành. Ô ký hiệu này chưa đặt điểm trên tường.
- **Phát hiện và tổng truy quét.** Lính thấy Titan vẫn mở nhánh chơi. Giết lính thì nhiệm vụ tiếp tục. Tha lính dẫn tới đối đầu Mèo mướp. Lính thoát hoặc mang tin về thành, số lính chết vượt ngưỡng, hoặc lính cấp cao bị giết đều kích hoạt tổng truy quét. NPC có thể nhận ra dấu vết hoặc thấy Titan. Họ thiếu kiến thức để quy việc dẫn dụ cho Tuxedo. Ghi riêng phát hiện, nguồn tin thực sự về thành, ID nhóm dân, lính thoát hoặc tử vong và kết quả đối đầu Mèo mướp theo A6.

## Cơ sở chọn vị trí

| Vị trí trên sơ đồ | Cơ sở địa hình và phần còn mở |
| --- | --- |
| **Cao Nguyên Tuyết → Đồng Bằng Trung Tâm** | Phần đầu dựa trên `east_natural_valley` có sẵn trong dữ liệu v004. Thung lũng đông nối cao nguyên xuống rìa đông đồng bằng mà vẫn giữ Rừng Đông ở phía đông. Phần sau phác từ lưới cao độ, ưu tiên độ dốc thấp và giảm giao cắt với các lòng dẫn trên mask. Tuyến đi xuyên vùng thấp ở giữa đảo. Đường đã giản lược để đọc trên sơ đồ, nên bề rộng dành cho thân và bước Titan, đường vượt lòng dẫn, chỗ khuất trước trinh sát và thời lượng còn phải đo. `west_to_central_saddle` là hành lang đối chứng từ dữ liệu nguồn. |
| **Kinh đô Ánh Sáng · chân dải cao phía nam** | Kinh đô nằm ở phía nam là đề xuất của World & Level Design dựa trên địa hình. Dải đất thoải ở rìa nam đồng bằng tiếp giáp sườn dốc lên ở phía nam và đông nam. Các cửa sổ lấy mẫu khoảng 800 × 720 m ở dải thoải có độ dốc trung vị khoảng 9–12°. Địa thế thuận để thử một cụm kinh đô có cao độ thay đổi và mặt Thành ngoài hướng ra đồng bằng. Dấu tím chỉ cụm tìm vị trí, chưa quyết định footprint hay cổng. Cao địa gần giữa đảo trong file nguồn là mốc địa hình riêng. |
| **Sườn ngoài thành · phía đông bắc vị trí kinh đô** | Có vai sườn nhô lên từ đồng bằng trước khi địa hình dốc tiếp lên phía đông nam. Một cặp điểm mẫu giữa dải Thành ngoài và vai sườn có nền nguồn khoảng 245 m và 312 m. Mặt cắt địa hình trần của cặp này cho thấy có thể thử mở tầm nhìn. Các điểm đứng lùi sau gờ có thể mất tầm nhìn. Nét chấm cyan là hướng nhìn giả định trong khoảng trống giữa thành và Titan. Tầm mắt, tường, nhà, điểm dân đứng, đường tuần tra và silhouette Titan còn chờ blockout. |
| **Hồ và chợ ven hồ · phía tây Vòng 2** | Bố cục đã chốt đặt chợ dọc bờ hồ ở phía tây vành dân cư, theo [sơ đồ kinh đô](../CreativeDirection/CAPITAL_PLAN.png). Trên v004, chân dốc phía tây cụm kinh đô có một dải đất thấp hơn phần sườn kế bên, thuận để khảo sát vị trí hồ sát khu ở. Dấu lam chỉ quan hệ quy hoạch. Độ kín của bồn, nguồn và mực nước, đường bờ và nền chợ còn chờ khảo sát. Xa hơn về tây nam có một lòng trũng khác trong hõm núi lửa cổ, chưa xác nhận có nước. |
| **Rừng Đông và biên vùng** | Đặt nhãn Rừng Đông trên dải đồi có mask rừng phía đông Đồng Bằng Trung Tâm, đúng quan hệ trong ZIP. Các nhãn chỉ định hướng. Biên sinh thái, hành chính và gameplay còn mở. |

## Ngoài khung đảo hoặc chưa định vị

| Trạng thái | Địa danh và quan hệ giữ lại |
| --- | --- |
| **Ngoài khung thể hiện** | **Phía Bên Kia Lục Địa** và **Vùng Đất Chết** thuộc phần địa lý rộng hơn của hồ sơ. Hướng, cự ly và bến nối còn mở. |
| **Có vùng, chờ chọn địa điểm** | **Làng Phép Thuật** thuộc Cao Nguyên Tuyết. **Hợp Chủng Liên Minh Rừng Đông** và **Rừng Nguyên Sinh** thuộc Rừng Đông theo liên kết trong ZIP. **Viện nghiên cứu cao cấp** thuộc Thành ngoài. **Nông Trại Phía Bắc/Phía Nam** thuộc Vương Quốc Ánh Sáng. |
| **Chờ định vị trong kinh đô** | **Phố neon**, **thư viện** và điểm đặt cụ thể của **Cảnh 9**. |
| **Chờ đối chiếu với địa hình** | **Rừng Tây**, **Rừng Long Cốt**, **Công xưởng lục địa**, **Vùng Đất Của Rồng** và **Long Thành**. ZIP gắn Công xưởng với địa hình núi lửa và mô tả rồng có liên hệ với phía đông của lục địa. Hai chi tiết đó chưa đủ để gán địa danh lên dải núi lửa phía tây trong v004. |
| **Chờ đặt theo tuyến và phạm vi** | **Cổng Tây**, **Cổng Bắc**, **hai doanh trại phòng thủ**, **Trạm trú ẩn**, **Xưởng Thép Ở Lòng Núi Lửa**, **Thung Lũng Magma**, **Đường Thép** và **Tiến về phía Nam**. Các tên có hướng giữ theo tài liệu ở cấp địa danh, chưa quy thành điểm hay đường trên đảo. |

## Gợi ý bố cục scene thô

- **Hub ba trạm.** Dựng một vòng đi bộ ngắn trong hub có ranh giới rõ. Đặt chợ ven hồ tại phía tây Vòng 2 để tập lạnh và nhiệt bằng đóng băng nước, nấu ăn và sưởi. Dùng hai khối thử có thể dời cho phố neon (bóng tối che dấu vết) và thư viện (lịch sử và tình hình hiện tại). Rải tín hiệu về lịch đi và về của NPC trên vòng đi bộ. Sau các việc nhỏ, dùng một điểm hẹn chung cho Mèo mướp đưa Tuxedo sang briefing, tập đọc bản năng The Blue và làm quen phép tiện ích.
- **Hành lang dẫn dụ.** Dựng đầu tuyến ở vùng tuyết, một đoạn qua đồng bằng có lòng dẫn, chỗ giấu trứng và khoảng lùi an toàn, rồi một ngã tách thử giữa vai sườn và đoạn tiếp cận tường. Bố trí đường tuần tra và lối người mang tin về thành để chơi thử cả lúc lính phát hiện lẫn lúc dân hoặc NPC uy tín mang tin. Khi thử vượt nước hoặc dùng lửa, cho QA kiểm tra cả dấu cầu băng, ánh sáng, khói và mùi ảnh hưởng phát hiện thế nào.

## Trước khi khóa tuyến cho Art

1. Dùng proxy The Blue đúng tỉ lệ để khảo sát cả thung lũng đông và yên ngựa phía tây. Đo mặt cắt, độ dốc, khoảng quay và lối vượt lòng dẫn theo các ô địa hình. Ghi ID ô từ bản làm việc.
2. Blockout vai sườn, khối tường và cao độ mặt đất của Thành ngoài. Ghi ảnh ở tầm mắt cư dân, trinh sát và góc chơi. Thử nhận diện silhouette ngoài thành, đường về của nhân chứng và nhánh dân trong thành nhìn thấy Titan tới tường. Chạy riêng lượt lính phát hiện trước để kiểm tra nhiệm vụ tiếp tục theo nhánh tương ứng.
3. Khóa mặt cắt và hành lang với Lead, rồi giao Environment Art thể tích cần giữ trống, khối che cần giữ, tầm nhìn chủ đạo và điểm cảnh cần bảo toàn. Vị trí hay đường bờ hồ cần khảo sát riêng nếu hồ đi vào phạm vi chơi.

## Nguồn và cách kiểm tra

- [HeoDaDen.zip](../CreativeDirection/sources/HeoDaDen.zip), bản có SHA-256 trùng file trong Downloads. Đọc `Thế giới/Thế giới.md`, các mục Cao Nguyên Tuyết, Đồng Bằng Trung Tâm, Rừng Đông, Công xưởng lục địa, Vương Quốc Ánh Sáng, Thành ngoài và nháp trong `Misson_Draft/Mượn chân của tôi từ người khổng lồ.md`. Nguồn ZIP cho danh mục và quan hệ vùng. Vị trí kinh đô phía nam là đề xuất khảo sát từ địa hình v004.
- Chỉ đạo Project Lead ngày 25.11, kế hoạch nhiệm vụ (`Docs/HeoDaDen/active_plan.md`, không còn trong repo) và [ảnh ý đồ Cảnh 9](../CreativeDirection/references/09-light-kingdom-opening.png). Ảnh Cảnh 9 dùng để nhận diện cảnh mở màn và tinh thần thị giác của kinh đô.
- [Texture cartography](../../../Assets/MochiGrove/PlayerMap/Authoring/IslandV004Cartography.png), [overlay lòng dẫn](../../../Assets/MochiGrove/PlayerMap/Authoring/IslandV004Rivers.png), [thông số và tuyến khảo sát](../../../SourceArt/WorldIsland/v004/terrain.json), [heightmap](../../../SourceArt/WorldIsland/v004/Heightmap.png) và [ảnh địa hình đối chiếu](../../../SourceArt/WorldIsland/v004/Review_TopDown.png). Nền được giữ cùng tỉ lệ X/Z và phủ toàn lưới v004. Các lòng dẫn là lớp biểu diễn từ source. Quy hoạch dựa trên đọc địa hình 2D và lấy mẫu offline. Kiểm chứng đường đi, tầm nhìn có công trình và khả năng chứa nước thuộc bước blockout.
