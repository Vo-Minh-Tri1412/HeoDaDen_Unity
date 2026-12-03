# HeoDaDen · Nhật ký quyết định gameplay

Cập nhật đến **03/12/2026**. **canon** là quyết định tác giả đã nêu, kể cả khi số liệu còn tạm. **đề xuất** là phương án Lead đưa ra để duyệt hoặc thử. **mở** là câu hỏi chưa chốt. Ngày là ngày quyết định hoặc ngày sớm nhất ghi nhận câu hỏi trong các nguồn đã đối chiếu. Quyết định có ngày muộn hơn được ưu tiên khi cùng nói về một quy tắc.

Tra tiền đề, nhánh A1–A6 và ma lực trong [Thế giới và nhiệm vụ](WORLD_AND_MISSION.md), bố cục trong [Kinh đô](CAPITAL.md) và [Quy hoạch đảo](WORLD_PLAN.md), chỉ đạo chung trong [Hồ sơ sáng tạo](README.md). Bản chuẩn hình ảnh được dẫn theo commit ở mục Môi trường.

## Tầm nhìn và bài toán chiến thuật

- **03/12/2026 · canon** — Gameplay là bài toán chiến thuật về thông tin và thời điểm. Mô hình hóa những yếu tố ảnh hưởng đến cách giải, thiết kế đặc tính NPC và vai trò động vật cùng nhau. Tầm nhìn sandbox RPG chơi đơn và phạm vi nhiệm vụ xem trong [Thế giới và nhiệm vụ](WORLD_AND_MISSION.md).
- **02/12/2026 · canon** — Đợt thống nhất gameplay ưu tiên hệ chạy được và dễ mở rộng. Lead được đặt số tạm cho chi tiết cân bằng.

## Tự do của người chơi và NPC

- **03/12/2026 · canon** — Người chơi có thể thử mọi cách hợp quy luật để đạt mục tiêu, kể cả tác động lên dân và lính. NPC tự quyết định theo điều kiện thế giới và điều họ biết. Can thiệp của người chơi thay đổi tình huống mà NPC phải xử lý. Danh sách NPC và động vật hiện có được tác giả chấp nhận tạm và sẽ bổ sung.
- **02/12/2026 · canon** — Sinh vật đều có thể chịu sát thương, đồ vật chịu tác động theo thuộc tính. Việc giết hay tha diễn ra qua hành động trong thế giới. Xem các điều kiện truy quét ở mục Tác nhân.

## Chết và hồi sinh

- **02/12/2026 · canon** — Chết đưa Tuxedo về điểm nghỉ đã dùng lần cuối. Hồi khoảng 35% máu là số tạm và nhân vật rất mệt. Thế giới tiến thêm một khoảng thời gian tạm với mô phỏng thật. Bản đồ nhỏ giữ thông tin từng quan sát và đánh dấu đã cũ. Trứng đang mang trên người rơi tại chỗ chết. Sinh tồn có thể gây chết. Xem nhánh thua Mèo mướp ở mục riêng.

## Túi đồ, balo, thanh nhanh và vòng chọn

- **02/12/2026 · canon** — Luôn có bốn ô trên người. Balo đang đeo mở bảng túi lưới 2D kiểu Tetris, có xếp chồng và hỗ trợ đồ chiếm nhiều ô. Đồ cồng kềnh có thể để trong balo nếu đủ chỗ và làm chậm di chuyển. Trọng lượng đã được chọn làm yếu tố ảnh hưởng tốc độ. Đồ tràn thành đống trên đất và được lưu.
- **02/12/2026 · canon** — Có thể thả, nhặt balo ở bất cứ đâu và đổi trang bị khi không đeo balo. Khi không đeo, giữ Tab mở vòng bốn ô, rê chọn rồi thả Tab để dùng. Thanh nhanh hoạt động độc lập với balo. Đồ trong balo có nút Dùng và cần thao tác qua bảng túi.
- **02/12/2026 · canon** — Ngựa có thể chở trứng. Trứng tiếp tục chịu mô phỏng nhiệt độ thực.

## Phép thuật

- **02/12/2026 · canon** — Bảy nguyên tố gồm lửa, lạnh, gió, đất, nước, ánh sáng và bóng tối. Mỗi nguyên tố chiếm một ô thanh nhanh, ô tám dành cho vật phẩm. Tuxedo có đủ bảy nguyên tố để thử M1 và việc mở khóa sẽ làm sau. Tổ hợp phép từng nguyên tố cần mở rộng được. Mỗi nguyên tố đều có thể dùng các cách vẽ, ngắm, đặt và duy trì. Kết quả đến từ tính chất nguyên tố kết hợp với mục tiêu và vật chất. Phép đặc biệt có thể được bổ sung qua dữ liệu hoặc cờ.
- **02/12/2026 · canon** — Bỏ phép tiện ích chuyên biệt kiểu dựng lửa trại hoặc làm lạnh sông. Áp dụng hành động chung, ví dụ lửa gặp nhiên liệu phù hợp sẽ tạo lửa trại. Mỗi kỹ năng có hồi chiêu riêng. Công thức mana tạm là mức cơ sở × độ dài nét × lượng vật chất, có giảm khi dùng vật chất sẵn có. Vẽ khi ở trên không làm chậm thời gian và nhân vật vẫn rơi.
- **02/12/2026 · canon** — Ánh sáng và bóng tối là mana thuần. Chúng tạo vùng tồn tại hữu hạn rồi tan, không tạo vật chất, đạn, va chạm, sát thương hay lực đẩy. Bóng tối làm giảm tầm nhìn và ánh lửa. Dấu chân, nhiệt, mùi và âm thanh vẫn tồn tại, và lính có thể thấy vùng tối đáng ngờ. Quy tắc cụ thể này cập nhật cách diễn đạt rộng «bóng tối che dấu vết» ở A5 ngày 25/11.
- **02/12/2026 · canon** — Dùng chung mô phỏng nhiệt của Environment. Tách phòng thủ khỏi cách nhiệt của giáp. Để sau phần liên kết vật chất khi chuyển từ trạng thái 2 sang 3. Xem nền ma lực trong [Thế giới và nhiệm vụ](WORLD_AND_MISSION.md).
- **02/12/2026 · canon** — Cho phép ngắm và thi triển trên lưng ngựa. Điều khiển tay và tự đi theo điểm đánh dấu đều có chỗ trong thiết kế.

## Tương tác và hành động vật lý

- **02/12/2026 · canon** — Dùng một hệ tương tác chung với động từ và điều kiện, chọn mục tiêu theo hướng nhìn, nhắc phím có thể bản địa hóa, đổi phím qua `InputActionAsset`. Có thể dùng layer riêng cho Player.
- **03/12/2026 · canon** — Lén lút, ôm siết, đánh ngất, bịt miệng, trói, vác người, dọa, tước vũ khí và đẩy là các hành động trong thế giới. Lựa chọn không giết được thể hiện bằng thao tác và hậu quả. Bộ phận cơ thể, đồ bảo hộ, sức và tính khí có thể quyết định kết quả. Tham khảo tính năng của [FS Stealth System 2](https://assetstore.unity.com/packages/package/407220) để thiết kế hệ của dự án.
- **03/12/2026 · đề xuất** — Dùng các pha hành động có kiểm tra tư thế, tiếp xúc với bộ phận, đồ bảo hộ, sức, mức chú ý và sự can đảm. Hiệu ứng được xác nhận theo từng pha và có thể bị ngắt. Nguồn Wave 1, W4.

## Tác nhân, lịch và thông tin

- **02/12/2026 · canon** — Tác giả muốn cơ thể tác nhân phân thành bộ phận và có trang bị/đồ gắn trên các loại cơ thể. Hệ dùng chung phục vụ các tác nhân trong nhiệm vụ.
- **03/12/2026 · canon** — Thiết kế kỹ lịch tuần tra và phản ứng của lính trước tình huống thực sự họ thấy (W1). Lính phản ứng mạnh hơn khi thấy Tuxedo niệm phép, còn nếu cậu cư xử bình thường họ có thể tới hỏi chuyện (W2). Lính và dân không nhận ra Tuxedo bằng mặt. Hành vi bất thường khiến cậu đáng ngờ (W7). Dân có thể chủ động tương tác khi thấy người chơi (W3). Việc học lịch ở kinh đô và vai trò nhân chứng xem [A2–A4](WORLD_AND_MISSION.md#a2--cảnh-9-và-mở-đầu-kinh-đô).
- **02/12/2026 · canon** — Thương vong lớn trong một sự cố, khoảng 10 lính trở lên, đủ vượt ngưỡng dù không còn nhân chứng sống. Với tổn thất nhỏ hơn, ít nhất một lính chết trong cửa sổ thời gian được tính khi bằng chứng tới chỉ huy. Nếu dưới ngưỡng và không còn nhân chứng sống, cần người khác phát hiện xác hoặc dấu vết đủ căn cứ rồi báo. B1b cập nhật các lối tắt dựa trên số chết cộng dồn hoặc riêng cấp bậc trong A4 và quy hoạch cũ. Lính nhận diện Titan, thoát an toàn hoặc truyền tin vẫn là tuyến sự kiện riêng của A4.
- **02/12/2026 · canon** — Người chơi có thể vác, giấu hoặc đốt xác và che hoặc xóa dấu vết qua quy luật thế giới. Xác là vật thể có thể tác động. Vụ việc đã được chứng kiến hoặc báo vẫn cần phân biệt với dấu vết còn ở hiện trường. Nguồn B1b.
- **03/12/2026 · canon** — Giữ cảnh chim ăn xác bay vòng trên nơi có xác. Vòng bay làm vị trí xác lộ từ xa (W4).
- **02/12/2026 · đề xuất** — Phân tầng giác quan và chứng cứ. Dấu vết, nhìn thấy chưa rõ, nhận diện trực tiếp, thoát, tới nơi và tin đã chuyển là những mốc khác nhau. Tin có thời gian, nguồn và chuỗi chuyển, người nhận tin vẫn khác nhân chứng trực tiếp. Mất báo danh có thể báo động đơn vị sau thương vong lớn. Thử 10 ca tử vong riêng trong một khu vực và một cửa sổ sự cố, tính từ ca đầu. Nguồn B1b và Wave 1.
- **02/12/2026 · đề xuất** — Xác nhận lính đã thoát khi tin vượt khỏi khả năng ngăn chặn của Tuxedo, ví dụ tới cổng, đồn hoặc đội tiếp sức được bảo vệ. Nguồn B1b.
- **03/12/2026 · đề xuất** — Dùng lịch theo khung giờ, tuyến, điểm dừng, hướng nhìn, đổi ca và báo danh. Phản ứng có thể ngắt lịch rồi quay lại. Tác nhân đánh giá các biểu hiện cảm nhận được theo bối cảnh, trí nhớ, quan hệ và tính khí, rồi chọn phản ứng. Có thể nhớ lần gặp hoặc mô tả hành vi qua báo cáo. NPC có thể tạo dấu vết qua hành vi. Nguồn đề xuất sau W1–W7.
- **02/12/2026 · đề xuất** — Khung Lead dùng sơ đồ bộ phận và điểm gắn riêng theo loài, cùng dữ liệu giác quan, bảo hộ, tải và nhiệt. Runtime tác nhân độc lập với nhiệm vụ, chọn hành động theo mức ưu tiên và mô phỏng theo mức chi tiết. Thiết kế và ngân sách thử nằm trong B1b.

## Động vật hoang dã

- **26/11/2026 · canon** — Động vật có thể rơi thức ăn và vật phẩm để người chơi tự tiếp tế. Xem [handoff gameplay](sources/HeoDaDen_Gameplay_Agent_Handoff.docx).
- **02/12/2026 · canon** — Động vật có thể di chuyển hoặc lăn quả trứng duy nhất, và để trứng còn sống. Đây là cách dựng động vật hiện tại. Handoff 26/11, đề xuất thú ăn trứng trong B1b và ý thú tranh trứng trong kế hoạch cũ cần đọc theo giới hạn này. Wave 1 ghi rõ bỏ phương án thú kiếm ăn nuốt trứng.
- **03/12/2026 · canon** — Thú phải sợ và tránh The Blue. Bỏ tình huống thú lớn đối đầu Titan. Bỏ kẻ săn trộm trứng vì nhiệm vụ bí mật, người Vương Quốc Ánh Sáng không biết có trứng Titan ở vùng tuyết (W6).
- **03/12/2026 · canon** — Nguồn mẫu thú tác giả thích qua hình và clip là Rip Vertices Studio trên Unity Asset Store (publisher 44941) và các mẫu miễn phí của Animated3D trên Fab (W9).
- **03/12/2026 · đề xuất** — Thử thú nhỏ lăn trứng, đàn tháo chạy có thể làm mờ dấu chân Titan, thú săn mồi tới vì mùi máu và chim ăn xác để lộ vị trí xác. Đây là vai trò thử, loài và cách bố trí còn chờ duyệt. Nguồn Wave 1, W5.

## The Blue và quả trứng

- **27/11/2026 · canon** — The Blue tìm trứng của chính mình và mang về vùng tuyết khi lấy lại. Lính chỉ thấy một quả trứng lạ. Hành vi khi bị đánh và tuyến dẫn dụ xem [A3](WORLD_AND_MISSION.md#a3--dẫn-dụ-bằng-trứng-và-thông-tin-mà-npc-có).
- **02/12/2026 · canon** — The Blue cao khoảng **25 m**. Số này cập nhật chỗ chưa xác nhận kích cỡ trong hồ sơ cũ. Khi quả trứng khả dụng cuối cùng bị ăn, hỏng hoặc vỡ, nhiệm vụ thất bại và phải chơi lại từ đầu. Lượt lưu kết thúc được giữ. Điều kiện thất bại này độc lập với việc Wave 1 giới hạn hành động của thú ở việc lăn trứng.
- **02/12/2026 · đề xuất** — Khép lượt thất bại bằng màn tổng kết, lưu và lưu trữ lượt đã kết thúc rồi mở lượt mới từ đầu. Trứng còn khả dụng ở tổ, ngoài tầm với hoặc ở ô chưa tải vẫn được tính. Nguồn B1b.

## Mèo mướp (Tabby)

- **02/12/2026 · canon** — Mèo mướp có kênh gửi tin trinh sát từ xa lên bản đồ Tuxedo. Độ thiện cảm thay đổi theo lựa chọn của người chơi, ví dụ cử cô vào chỗ nguy hiểm có thể làm giảm thiện cảm.
- **02/12/2026 · canon** — Thua trận với Mèo mướp có xét thiện cảm. Thấp thì Tuxedo bị giết, còn lại cô bỏ đi để cậu hồi phục. Hướng tích hợp ban đầu chỉ cần lưu thiện cảm và chỗ nối. Chi tiết sau mỗi kết quả vẫn chờ tác giả. Nhánh mở trận theo [A4](WORLD_AND_MISSION.md#a4--phát-hiện-nguồn-tin-và-nhánh).
- **02/12/2026 · đề xuất** — Thử lệnh trinh sát, canh, tiếp tế, hỗ trợ phép và theo/rút. Cân nhắc nguy hiểm, mật độ lính, mana dự trữ, xung đột mục tiêu và thiện cảm khi cô từ chối hoặc bỏ lệnh. Thử tin bản đồ ở 500 m, trễ 5 giây mô phỏng, giữ thời điểm quan sát và độ chắc chắn. Nguồn B1b.

## Ngựa

- **26/11/2026 · canon** — Tuxedo và Mèo mướp có ngựa riêng. Xem [handoff gameplay](sources/HeoDaDen_Gameplay_Agent_Handoff.docx).
- **02/12/2026 · canon** — Có cưỡi tay, tự đi tới điểm đánh dấu trên bản đồ, ngắm và thi triển khi cưỡi. Tác giả cho phép chọn phản ứng sợ hợp lý và đơn giản ở lượt đầu.
- **02/12/2026 · đề xuất** — Thử ngựa có người cưỡi giảm tốc và ngắt tự đi khi hoảng. Ngựa không có người cưỡi chạy lánh gần rồi đợi. Dáng đi phụ thuộc tải, sức bền, thương tích và nền đỡ. Nguồn B1b.

## Giao dịch

- **03/12/2026 · canon** — Dân có thể mua bán. Ví dụ tác giả nêu là đoàn buôn bán đồ, tiều phu bán củi, thợ săn bán thịt và học giả bán bình tăng sức. Sau này có nhiệm vụ phụ dọc đường (W3).
- **03/12/2026 · đề xuất** — Kho hàng, giá, giờ bán và giao dịch dùng dữ liệu và kho chung. Giao dịch là một lần gặp mà NPC có thể nhớ. Ngưỡng thử trong Wave 1 là Bình thường, mức thấp nhất. Còn chờ xác định xử lý người bán đang hoảng hoặc thù địch.

## Chế tạo và chiến đấu

- **03/12/2026 · canon** — Sandbox cần có chế tạo. Tác giả thêm [Crafting Mecanim Animation Pack FREE](https://assetstore.unity.com/packages/package/45047) để dùng làm nguồn động tác (W11). Hướng chiến đấu vẫn mở.

## UI

- **02/12/2026 · canon** — Giữ diện mạo PlayerUI gốc, gồm màu, khung vát, glow/gradient, biểu tượng, wordmark và ngôn ngữ bố cục. Nâng chất lượng chuyển động, phản hồi, chuyển màn, độ đọc, âm thanh và bổ sung màn hình cùng phong cách. Quyết định này thay phương án đổi bảng màu, khung và hướng mỹ thuật trong kế hoạch A.
- **03/12/2026 · canon** — Chỉ báo trên màn hình cho biết hướng bị nhìn hoặc bị đánh. Trắng là bị thấy bình thường, vàng là nghi ngờ, đỏ là hoảng hoặc coi người chơi nguy hiểm, đỏ đậm và dày hơn là đang bị đánh. Động tác NPC cũng thể hiện phản ứng (W5).
- **03/12/2026 · đề xuất** — Vẽ cung theo hướng ở mép màn hình, dùng mức phát hiện cho độ đầy và lấy hướng đòn từ nguồn đánh thực sự. Nguồn Wave 1, W6.

## VFX

- **03/12/2026 · canon** — Tổ chức VFX theo hiện tượng mô phỏng như cháy hoặc làm lạnh. Một nét phép có thể dẫn tới nhiều kết quả nên bộ hiệu ứng rời theo từng kỹ năng trong kế hoạch D được thay bằng hướng theo hiện tượng (W8).
- **03/12/2026 · canon** — Ưu tiên nguyên liệu VFX miễn phí có chất lượng như flipbook, texture, shader, graph hoặc hệ hạt mẫu để hiện tượng của game điều khiển. Tác giả chọn gói bằng mắt, Lead kiểm sự tương thích và làm mẫu để tác giả xem. Gác danh sách V1 vì tác giả chưa hài lòng về hình. Nguồn W8, V1, V2 và V4.
- **03/12/2026 · đề xuất** — Thiết kế VFX gồm lớp shader trạng thái bề mặt, bộ phát hiện tượng tham số hóa theo điểm/nét vẽ/bề mặt/thể tích và vệt nét phép đổi màu theo nguyên tố. Nguồn V2.

## Môi trường và tài nguyên

- **01/12/2026 · canon** — Model, vật liệu và texture theo Realistic PBR, ánh sáng rực rỡ, sáng trong và đọc được khi chơi. Quyết định này thay hướng stylized 25/11. Xem [hồ sơ sáng tạo](README.md) và [Chuẩn hình ảnh](VISUAL_TARGETS.md). File chuẩn hình ảnh đang vắng trong checkout khi lập nhật ký, bản đối chiếu nằm tại commit `f6524f14`.
- **01/12/2026 · canon** — Khi làm lại đảo, giữ đường bờ v004 nhìn từ trên cao và quan hệ tương đối giữa các vùng theo bản ZIP. Tập trung Rừng Đông, Đồng Bằng Trung Tâm và vùng tuyết, tận dụng thư viện sẵn có và liệt kê phần còn thiếu. Xem [Quy hoạch đảo](WORLD_PLAN.md) để phân biệt hướng tuyến và vị trí đề xuất.
- **02/12/2026 · canon** — Dừng Infinigen và dùng hệ phân bố sinh thái theo dữ liệu trong Unity. Luật phải tái lập được trên bản đồ thật. Tác giả thấy cây lớn đã ổn, còn cần cải thiện cây nhỏ, bụi, đá, sự đa dạng và độ sáng shader. Có yêu cầu dọn phần cài WSL Blender/Infinigen sau công việc.
- **03/12/2026 · canon** — Luật sinh thái, địa hình và lớp phủ áp dụng trên toàn đảo v005 ở mọi ô phù hợp. Cảnh cắt là bản xem trước của luật. Dùng bộ 16 ảnh thiên nhiên do tác giả gửi để đối chiếu sở thích tại `D:/Starter Game/References/Ecosystem/UserPreference-20261203`. Đối chiếu ảnh cảnh cắt trước khi build và gom các phản hồi để kiểm một lượt.
- **03/12/2026 · canon** — Dựng asset có thể phản ứng, dùng shader chung, nhãn vật chất và hiệu ứng có thể điều khiển lúc chạy. Texture gốc giữ bề mặt để tái sử dụng giữa các trạng thái (W8).
- **02/12/2026 · canon** — So nguồn tài nguyên song song theo độ phù hợp, giấy phép và khả năng dùng trong Unity. Bắt đầu từ các lựa chọn trong thư viện dự án, Patch, Sketchfab, BlendSwap, Poly Haven và AmbientCG ở cùng mức ưu tiên. Blender chạy cục bộ. Patch cloud chỉ dùng khi tác giả yêu cầu trong việc cụ thể. Dùng Git LFS cho `*.bin` trong đợt thống nhất.
- **03/12/2026 · canon** — Bổ sung Fab, gồm Quixel Megascans, và Unity Asset Store vào các nguồn được phép xem xét. Tác giả muốn Lead tìm gói miễn phí và dùng phiên trình duyệt đã đăng nhập cho phần cần tài khoản. Việc thêm mục vào My Assets hoặc chấp nhận EULA cần tác giả đồng ý theo từng gói. Xem [quy trình tài nguyên](../../../.agents/ASSET_MCP.md).

## Nhân vật

- **02/12/2026 · canon** — Tác giả duyệt concept nhân vật trước khi dựng 3D. Bộ icon V2 được duyệt dùng.
- **03/12/2026 · canon** — Tuxedo đã được duyệt diện mạo, giữ silhouette, tỷ lệ, mặt và màu lông. Tác giả bỏ đuôi và chọn làm lại qua Meshy quad remesh. Dùng bản auto-rig Meshy làm nền kỹ thuật cho rig hoàn thiện, bộ phận cơ thể, điểm gắn đồ và lông. Phê duyệt diện mạo và nghiệm thu model trong game là hai mốc riêng. Xem [kiểm kê Tuxedo](../../../SourceArt/Tuxedo/Audit/README.md).

## Quyền sáng tạo

- **02/12/2026 · canon** — Tác giả nắm quyền với cốt truyện, thoại, nội dung nhiệm vụ, ảnh, thiết kế nhân vật và các quyết định mỹ thuật. Tác giả tự viết prompt ảnh menu chính và màn tải. Lead xây hệ thoại, dữ liệu và lựa chọn; agent chuẩn bị công cụ và chỗ điền. Việc giao Codex làm toàn bộ art 2D và Antigravity viết thoại/lore trong kế hoạch 02/12 phải theo giới hạn này.
- **03/12/2026 · canon** — Lead có thể brainstorm loại NPC và vai trò thú. Tên, lore và diện mạo cuối cùng thuộc tác giả.

## Quy trình làm việc

- **02/12/2026 · canon** — Tác giả làm việc với phiên Claude Code Lead. Lead đặt kiến trúc và hợp đồng hệ thống, viết brief, tích hợp, xác minh và báo cáo. Codex (`gpt-6.2-sol`) phù hợp phần kỹ thuật có đặc tả chặt và công cụ mỹ thuật trong phạm vi được duyệt. Antigravity phù hợp UX, cảm giác chơi và chơi thử. Riêng đợt thống nhất, Lead làm lõi kho đồ, cách thi triển và tương tác, giao Antigravity phần dọn và công việc theo mẫu. Chat môi trường phụ trách đảo, sinh thái và ánh sáng. Vai trò cụ thể được đặt trong brief. Xem [quy trình giao việc](../../../.agents/DELEGATION.md).
- **02/12/2026 · canon** — Một Unity Editor hoặc batchmode tại một thời điểm trên checkout gameplay. Lead có quyền chạy batchmode khi làn trống. Kế hoạch đã duyệt cho chat môi trường dùng worktree và Library riêng. Commit từng pha trên nhánh làm việc, dừng báo ở cuối pha và không push.
- **02/12/2026 · canon** — Chỉ giữ một đường build `TheBlueSandbox` + `TitanMissionHost`. Phần còn dùng được chuyển vào đường này. Dọn mã host ngoài sandbox, PlayerFoundationHost và demo, PlayerEnvironment, Rpg, demo/lab và BT agent thừa của NpcReaction, công cụ dựng scene thừa và proof harness (dùng PlayMode thay thế). Bỏ AlderRun/RimePass, đưa điểm lắp mô phỏng nhiệt/vật chất của Environment sang đường build rồi bỏ Training. Giữ PatchEffects. Kiểm kê cách dùng Quaternius, BloxBits, Innerverse và cảnh Patch trước khi xin chốt xóa. Giữ tên module/namespace trong đợt này.
- **02/12/2026 · canon** — Bỏ save TheBlue-v004 cũ trong đợt thống nhất, tăng phiên bản save và đổi tên slot. Chữ trong game dùng tiếng Anh, để trong bảng chuỗi nhằm bản địa hóa sau.
- **02/12/2026 · canon** — Kế hoạch hoàn thiện đã duyệt đặt mục tiêu bản Windows chơi hết A1–A6, hạn nộp ghi **06:59 ngày 25/01/2027**. Nếu cắt phạm vi vẫn giữ vòng chơi dùng trứng. Xem [tuyến A1–A6](WORLD_AND_MISSION.md#mượn-chân-của-tôi-từ-người-khổng-lồ).
- **03/12/2026 · canon** — Tác giả nêu mong muốn, Lead ghi lại, đưa ra hệ tổng quát phục vụ mong muốn ấy và các trường hợp về sau, rồi báo thẳng phần quá khó. Trình thiết kế hệ tác nhân trước khi triển khai.
- **03/12/2026 · canon** — Chọn effort Codex theo brief. `medium` cho tra cứu, nghiên cứu và soát tài liệu, `high` cho triển khai thường, `xhigh` hoặc `max` cho kiến trúc, tích hợp nhiều hệ thống hoặc lỗi khó. Cập nhật này thay mặc định `high` áp chung trong kế hoạch 02/12. Antigravity dùng `gemini-pro-orchestrator-neon`, effort do Lead chọn theo việc.

## Dấu vết nguồn

Bản ghi đối chiếu dùng sổ W1–W11, B1b, kế hoạch hoàn thiện và Wave 1 trong thư mục kế hoạch cục bộ của Lead (`.agents/plans/game-completion/tactical-design-notes.md`, `agent-system-design.md`, `../game-completion.md`, `wave1-contracts.md`), cùng các brief V1, V2, V4 và T2. Các ghi nhớ Lead được đối chiếu theo tên `gameplay-unify-decisions-20261202.md`, `tactical-gameplay-decisions.md`, `brainstorm-workflow.md`, `ui-keep-original-look.md`, `creative-control-user.md`, `project-decisions-20261202.md`, `codex-collaboration.md`, `theblue-infinigen-direction.md`, `theblue-ecosystem-scatter.md`, `world-rules-mapwide.md`, `visual-reference-preferences.md`, `fab-asset-source.md` và `unity-asset-store-source.md`. Các tệp cục bộ này được ghi tên để Lead truy lại khi cần.

## Câu hỏi còn mở

- **02/12/2026 · mở** — Sau khi chết, thế giới tiến bao lâu và người chơi nhận lại quyền điều khiển thế nào để tránh chờ thụ động? Đồ nào chiếm nhiều ô, khi nào mở từng nguyên tố và số liệu mana, hồi chiêu cuối là gì?
- **02/12/2026 · mở** — Khi nào một lính được tính là thoát an toàn? Một sự cố tính thương vong trong cửa sổ nào? Bằng chứng còn hiệu lực bao lâu và chỉ huy triển khai sau khi đội lỡ báo danh nhanh đến mức nào?
- **02/12/2026 · mở** — Ngưỡng qua nước, leo dốc, tải lên băng, khoảng hở, tầm nhìn từ tường và khung camera cho The Blue cao khoảng 25 m là gì?
- **02/12/2026 · mở** — Điều kiện nào khiến Mèo mướp từ chối, rút lui hoặc thương lượng? Kênh bản đồ hoạt động ra sao trong lore, tầm và độ trễ bao nhiêu? Những lựa chọn nào khác đổi thiện cảm và các nhánh thua tiếp tục thế nào?
- **03/12/2026 · mở** — Chốt loài thú, nhóm dân, vị trí, tuyến tuần tra cụ thể và các hoạt động trên đường. Tên, câu thoại, nội dung kể chuyện và kết thúc chính thức chờ tác giả.
- **03/12/2026 · mở** — Dùng Ture, đổi hàng hay cách khác? Dân hoảng hoặc thù địch có còn giao dịch? Điều kiện và cân bằng giá thế nào?
- **03/12/2026 · mở** — Hướng chiến đấu và gói tham chiếu phù hợp là gì? Phạm vi công thức chế tạo nào sẽ vào bản chơi?
- **02/12/2026 · mở** — Tác giả có duyệt Meshy cho các nhân vật khác, chuyển bản nộp sang v005 khi đủ ô, dùng màn tổng kết tạm cho ending và tải âm thanh/nhạc/font theo các giấy phép dự kiến không? Phê duyệt Tuxedo ngày 03/12 áp dụng cho Tuxedo.
