# Hồ sơ cần chốt · Sáng 03/12/2026

## 1. Tóm tắt đêm qua

- **Đảo v005.** Đã dựng ba vùng mẫu, với 15 góc đối chiếu lớp phủ, tán, sương và sườn tuyết. Kiểm thử World đạt 26/26 trong Editor và 4/4 khi chạy cảnh. Ca chạy cảnh dùng đảo v004. Biên giữa các ô và chi phí dựng toàn đảo v005 còn chờ kiểm. [Ảnh và kết quả](../Environment/Ecosystem/ENV1-AF-20261203.md)
- **Hiệu ứng V5.** Có tám cảnh thử, mỗi cảnh có GIF riêng và GIF trước/sau cùng góc máy, dài 5 giây. Chưa thử độ đọc trên tuyết, nước sáng hoặc chi phí đèn trong đảo. [Bộ V5](../../.agents/plans/game-completion/vfx-lab/V5/README.md)
- **Tuxedo.** Có 18 GIF, 18 video và 8 ảnh kiểm. Bảng nghiệm thu ghi 7 đạt, 11 trượt, 5 chờ chuẩn. Lỗi ưu tiên là mặt quay ngược hướng đi, chân nổi và trượt. Replay xác nhận nhảy, tiếp đất, đấm, né và phát đúng một đạn phép. [Bộ bằng chứng](../../SourceArt/Tuxedo/Evidence/README.md)
- **Sổ nợ và bản sửa DF1.** Ghi nhận 28 vấn đề, 2 mức khẩn cấp. DF1 đã đưa tin đang chuyển, lệnh tìm kiếm và dấu vết vào bản lưu v8, với nhiều mục sửa một phần. Cây mã cuối biên dịch 42/42 phần. Kết quả 323/323 ca EditMode thuộc mốc P0 trước các chỉnh sửa sau đó. PlayMode P0 và cả hai bộ kiểm P1 chưa chạy vì Unity còn khóa. [Sổ nợ](../../.agents/plans/game-completion/debt-register.md) · [DF1](../../.agents/runs/20261203-090031-codex-DF1-debt-fix/result.md)
- **Thiết kế.** Đã bàn giao sáu bản về chuyển động, lén lút, cận chiến, phóng tỏa, The Blue/trứng/ngựa và Mèo mướp. CR1 yêu cầu chỉnh cả sáu trước khi duyệt. Các tình huống mới chủ yếu được kiểm trên giấy và chưa thành phần chơi mới. [Rà soát và lộ trình](../../.agents/plans/game-completion/unified-contracts-roadmap.md)

## 2. Cần bạn xem bằng mắt

**Đảo v005 · 3 bảng.** Ba cột lần lượt là bản trước, bản mới và ảnh bạn chọn. Hai góc đầu của Tuyết đã dời khoảng 17 m và 9 m.

- **Rừng Đông.** Xem hàng 03–05 để duyệt tán, sương và ranh trảng. Hàng 01–02 hiện ở ngoài lõi tán, cần xem thêm một lượt đi sâu vào rừng. [Rừng Đông](<D:/Starter Game/Builds/TheBlue/Ecosystem-AF-20261203/Comparison-Forest.png>)
- **Đồng Bằng Trung Tâm.** Xem cụm cây và khoảng trống ở hàng 04–05. Hàng 02 còn tối và bị lá che, đồng cỏ còn thiếu dải hoa rộng. [Đồng Bằng](<D:/Starter Game/Builds/TheBlue/Ecosystem-AF-20261203/Comparison-Plains.png>)
- **Cao Nguyên Tuyết.** Xem độ liền của sườn ở hàng 03–05, lối đi ở hàng 01 và độ phủ tuyết trên tán. [Cao Nguyên Tuyết](<D:/Starter Game/Builds/TheBlue/Ecosystem-AF-20261203/Comparison-Snow.png>)

**Hiệu ứng · 8 GIF.** V4 bên trái, V5 bên phải.

- Lửa ngày: mép cháy có liền và bớt đều không? [Lửa ngày](../../.agents/plans/game-completion/vfx-lab/V5/01-lua-ban-ngay-truoc-sau.gif)
- Lửa chiều: còn đọc được nền và giữ sắc trời tím không? [Lửa chiều](../../.agents/plans/game-completion/vfx-lab/V5/02-lua-chieu-muon-truoc-sau.gif)
- Khói, hơi nước, sương: có phân biệt được từ màu và độ cao? [Ba loại hơi](../../.agents/plans/game-completion/vfx-lab/V5/03-khoi-hoi-suong-truoc-sau.gif)
- Điện: thấy lõi, nhánh và nhịp chớp mà vẫn đọc được nền đá? [Điện](../../.agents/plans/game-completion/vfx-lab/V5/04-dien-truoc-sau.gif)
- Gió: lá sát nền còn lẫn với cỏ vàng không? [Gió](../../.agents/plans/game-completion/vfx-lab/V5/05-gio-truoc-sau.gif)
- Mưa: đọc được hướng mưa, giọt nảy và sỏi ướt? [Mưa](../../.agents/plans/game-completion/vfx-lab/V5/06-mua-truoc-sau.gif)
- Máu: thấy cú trúng và tìm lại vết ở góc rộng? [Máu](../../.agents/plans/game-completion/vfx-lab/V5/07-vet-mau-truoc-sau.gif)
- Nét phép: lửa và đất còn lẫn khi nhìn nhỏ? [Nét phép](../../.agents/plans/game-completion/vfx-lab/V5/08-net-phep-truoc-sau.gif)

**Tuxedo · 5 mục xem.** Giữ diện mạo đã duyệt và quyết định bỏ đuôi.

- **Camera chơi.** Xem mặt/ngực hiện khi chạy tới và chân tiếp đất thế nào. [Tuyết](../../SourceArt/Tuxedo/Evidence/GIF/12-gameplay-snow.gif) · [Cỏ](../../SourceArt/Tuxedo/Evidence/GIF/13-gameplay-grass.gif)
- **So với Knight.** Duyệt độ rõ dáng Tuxedo ở cùng góc máy. [Tuxedo trái, Knight phải](../../SourceArt/Tuxedo/Evidence/GIF/14-knight-vs-tuxedo.gif)
- **Nhịp đánh và niệm.** Xem lúc lấy đà, chạm và thu thế của cú đấm. Động tác niệm hiện dùng clip rút kiếm tạm. [Đấm](../../SourceArt/Tuxedo/Evidence/GIF/16-gameplay-punch.gif) · [Niệm](../../SourceArt/Tuxedo/Evidence/GIF/17-gameplay-cast.gif)
- **Mặt và balo.** So mí mắt, ria, độ mở hàm và cách dây đeo cần ôm vai. [Mặt](../../SourceArt/Tuxedo/Evidence/GIF/10-face-blink-jaw.gif) · [Balo](../../SourceArt/Tuxedo/Evidence/GIF/11-backpack.gif)
- **Biến dạng và vùng trúng.** Xem gối khi xổm, nách khi giơ tay và khoảng lệch ở đầu/chân. [Xổm](../../SourceArt/Tuxedo/Evidence/Stills/pose-squat.png) · [Giơ tay](../../SourceArt/Tuxedo/Evidence/Stills/pose-arms-up.png) · [Vùng trúng](../../SourceArt/Tuxedo/Evidence/Stills/colliders-side.png)

## 3. Cần bạn chốt

**Sáng tạo** thuộc tác giả. Mặc định ở các mục này chỉ dùng cho bản thử hoặc giữ nội dung hiện tại để chờ duyệt. **Cân bằng/kỹ thuật** do Lead có thể cho chạy theo mặc định. Ba mục có ★ mở đường kiểm hoặc triển khai sớm nhất.

### Bản lưu và nền chơi

1. **★ Cân bằng/kỹ thuật · Continue giữa đòn giữ.** Giữ đòn qua tải hay yêu cầu bấm lại? Phục hồi sai có thể làm áp dụng lại hậu quả hoặc bỏ mất tin đang chuyển. DF1 đề xuất và đang mặc định nhả đòn, giữ hậu quả đã xảy ra và thời điểm tỉnh, yêu cầu bấm lại. Dùng v8, kiểm đủ dữ liệu trước khi dựng cảnh, thử bản dự phòng hợp lệ nếu bản chính hỏng và giữ nguyên bản mới hơn cho trình đọc tương thích. Lead duyệt thứ tự xử lý trong cùng nhịp và điều kiện chuyển từ luật cũ sau khi kiểm Boot/Continue.

### Chuyển động, Tuxedo và cận chiến

2. **★ Sáng tạo · Động tác chuẩn cho cận chiến.** Ưu tiên cú đấm, pha giữ–thả hay nhát chém? Chọn đoạn tham chiếu cho sức nặng ở góc chơi vì nó định cách đọc đòn và cơ hội chen vào. Đề xuất dùng trong bản thử là cùng một cú đấm cho Tuxedo và lính, sau đó một cặp giữ–thả, rồi chém và phản ứng trúng đòn.
3. **Cân bằng/kỹ thuật · Chuẩn nghiệm thu Tuxedo.** Duyệt ở camera chơi hay thêm cận cảnh, và trên máy nào? Điều này quyết mức chi tiết theo khoảng cách, ảnh 2K/4K, lông và chi phí vẽ. Đề xuất dùng mặc định là sửa hướng và đặt chân trước, lấy góc chơi hiện hành và máy đã quay làm mốc so, giữ Knight làm đường lui. Lead duyệt mức chi tiết và ngân sách sau khi đo trong bản Windows.
4. **Sáng tạo · Hạ sống và độ rõ của máu.** Đòn khống chế đủ điều kiện có luôn tránh giết ngay, hay vẫn gây chết khi quá mạnh? Vết máu nên dễ thấy tới đâu khi đánh và khi lần dấu? Đề xuất dùng trong bản thử là đòn hạ sống giữ tối thiểu 1 HP trước chính cú đánh, còn ngã, lửa và nước vẫn nguy hiểm. Máu lúc trúng thoáng qua, dấu còn đủ đọc để lần.
5. **Cân bằng/kỹ thuật · Tầm đánh và giáp.** Chọn độ cao riêng hay chọn đòn thấp/cao theo động tác? Cách chọn quyết độ phức tạp điều khiển và khả năng đọc chỗ hở. Đề xuất dùng mặc định là quỹ đạo thật của đòn quyết bộ phận trúng, vùng giáp và hướng chạm quyết mức giảm một lần. Giữ công thức sát thương cũ cho các đòn chưa chuyển. Duyệt khớp động tác và đo ở ca ba đối thủ.

[Thiết kế chuyển động](../../.agents/plans/game-completion/animation-system-design.md) · [Thiết kế cận chiến](../../.agents/plans/game-completion/melee-combat-design.md)

### Phóng tỏa, lén lút và báo động

6. **★ Cân bằng/kỹ thuật · Chọn Điện.** Giữ Nước và ô vật phẩm, nên dùng vòng đổi bộ hay cho gán Điện vào ô nguyên tố? Cách vào phải dễ thấy giữa giao chiến. Đề xuất cho gán ô để giữ thao tác quen. Bản thử mặc định dùng bộ phép có sẵn Điện. P2 cần đường chọn Điện thực sự được duyệt.
7. **Sáng tạo · Nhịp phóng tỏa và dấu hiệu tàng hình.** Cử chỉ nào phân biệt Shift + Q + E với vẽ/ngắm, và lúc ẩn Tuxedo tự thấy thân, viền hay chỉ thấy báo thời gian? Điều này quyết tín hiệu người chơi và lính đọc được trước khi phép phát. Đề xuất dùng trong bản thử là một cử chỉ chung, hiệu ứng nguyên tố hiện lúc giải phóng, đồng hồ báo thời gian ẩn.
8. **Sáng tạo · Áo tàng hình che tới đâu và hết khi nào?** Che thêm người/vật đang vác, hay chỉ che thân và trang bị gắn cùng dáng? Đánh hoặc niệm tiếp sẽ làm lộ người hay chỉ lộ hậu quả? Đề xuất dùng trong bản thử là che thân, đồ mặc và đồ cầm sát, để lộ ngựa, người vác, đồ rời, khói lửa. Giữ áo tới hết hạn khi đánh/niệm tiếp. Tiếng, dấu chân và mùi vẫn có thể làm lộ vị trí.
9. **Cân bằng/kỹ thuật · Vòng đất và mức chi mana.** Vòng kín bền hay cho khe thấy rõ, mau tan? Tự tính theo trần hay cho chỉnh sức? Điều này đổi cách tự che và chặn đường. Đề xuất dùng trong bản thử là nền hợp lệ thì dựng trọn vòng bền, thiếu chỗ thì từ chối trước khi thu mana. Chi tự động theo trần mỗi lần. Lead chốt hệ số vật chất sẵn có/mới và báo giá trước khi bật giảm giá D15. Tạm giữ giá hiện hành, vòng thử dùng mana tạo đất.
10. **Sáng tạo · Ranh chốt và nơi tin thoát.** Đoạn nào v005 cho đi công cộng sát chốt, và người báo phải tới cổng, đồn hay đội tiếp sức nào để hết cơ hội chặn? Đề xuất dùng trong bản thử là dùng tuyến v004 và điểm bàn giao được bảo vệ. Tác giả duyệt vị trí chính, tuyến tuần, nhóm dân/thú, lời cảnh cáo và cử chỉ.
11. **Cân bằng/kỹ thuật · Nhịp tìm kiếm.** Bao lâu tin còn giá trị, thương vong còn chung sự cố và lính lỡ báo danh bao lâu thì chỉ huy phản ứng? Ngưỡng đổi thời gian người chơi còn để giấu dấu hay chặn tin. Đề xuất dùng mặc định là giữ số thử hiện tại của bán kính báo danh, thao tác vật lý, mức che và nhiệt, kiểm ranh 9/10 qua lính đang hoạt động trong cảnh và giữ việc tin đến nơi tách với việc dân thấy Titan.

[Thiết kế phóng tỏa](../../.agents/plans/game-completion/magic-burst-design.md) · [Thiết kế lén lút](../../.agents/plans/game-completion/stealth-system-design.md)

### The Blue, quả trứng và ngựa

12. **Sáng tạo · Đọc lúc mẹ lơi canh.** Báo bằng dáng/ngủ, âm thanh hay cả hai? Mẹ mang trứng bằng tay hay miệng? Các lựa chọn đổi cơ hội tiếp cận và bộ phận mẹ còn rảnh để đánh trả. Đề xuất thử cả hai tín hiệu và so hai dáng mang. Trong lúc chờ, dùng dáng tạm trên tuyến hiện hành, chờ duyệt trước khi làm động tác chính thức.
13. **Sáng tạo · Tuyến Titan và khoảnh khắc lộ diện.** Đoạn nước/dốc/băng nào mẹ qua tự nhiên, đoạn nào Tuxedo phải đổi điều kiện, và từ Thành ngoài thấy đầu/vai hay thêm thân? Đây là chỗ người chơi lập bẫy và nhân chứng có thể nhìn thấy Titan. Đề xuất dùng trong bản thử là đo trên tuyến hiện hành với Titan khoảng 25 m, so cặp góc từ tường và góc chơi, rồi tác giả chọn đoạn và mức lộ, Lead đặt ngưỡng tải/độ sâu/khoảng hở.
14. **Cân bằng/kỹ thuật · Lượt kết thúc vì mất trứng.** Hiện tổng kết rồi mở lượt mới bằng nút hay chuyển thẳng? Xử lý dữ liệu giữ trứng còn thiếu ở bản lưu cũ thế nào để tránh xử thua oan? Đề xuất dùng trong bản thử là giữ lượt đã kết thúc, xác minh bản lưu rồi cho bấm chơi lại. Trứng sống ở tổ hoặc vùng chưa tải vẫn tính. Đối chiếu túi, yên và đất khi chuyển bản lưu cũ. Thiếu dữ liệu cần thiết thì thử khôi phục thay vì ghi trứng đã mất. Tác giả chốt lời tổng kết và cách kết thúc chính thức.
15. **Cân bằng/kỹ thuật · Ngựa hoảng và xuống yên.** Tay lái còn tác dụng tới đâu khi ngựa sợ? Ép xuống hay chờ nền an toàn? Đề xuất/mặc định đã được giao cho Lead thử: ngựa có người cưỡi chuyển sang dáng đi chậm hơn, ngắt tự đi và giữ người trên yên. Ngựa thả chạy lánh ngắn rồi đợi. Chỉ hoàn tất xuống yên ở chỗ có nền đỡ.
16. **Sáng tạo · Dáng cưỡi lượt đầu.** Chọn bên lên, dáng ngồi và số dáng chạy cần hoàn thiện cho hai nhân vật. Điều này quyết người chơi có đọc được lên yên, ngắm và xuống yên trên dốc. Đề xuất dùng trong bản thử là một bên, một mẫu ngựa và một chuỗi tiếp cận–lên–cưỡi–ngắm–xuống cho mỗi người, rồi mở rộng dáng chạy sau khi duyệt.

[Thiết kế The Blue, trứng và ngựa](../../.agents/plans/game-completion/mission-agents-design.md)

### Mèo mướp

17. **Sáng tạo · Tin bản đồ và pháo hẹn.** Vật hay phép nào chuyển tin, ai nhận hay phát hiện được, kênh chỉ báo trinh sát hay thêm tin tới chốt/điểm hẹn? Pháo có nghĩa “quay về” khi nào, ai biết quy ước? Điều này đổi rủi ro lộ kế hoạch. Đề xuất dùng trong bản thử là tin trinh sát riêng tới Tuxedo trong 500 m, trễ ít nhất 5 giây, có tuổi và vùng sai số. Pháo chưa hẹn chỉ cho hướng gần đúng. Chỉ thử gọi về khi hai người đã hẹn và cô thấy pháo, còn đường an toàn.
18. **Sáng tạo · Quyền từ chối và thiện cảm.** Khi nào cô quy nguy hiểm cho Tuxedo, việc gì bù lại, người chơi đọc qua thái độ/lời giải thích hay chỉ báo trên màn hình? Đề xuất dùng trong bản thử là giảm khi hậu quả nguy hiểm có căn cứ, tăng khi được hỗ trợ hoặc tôn trọng quyết định. Cô nêu lý do và đề nghị việc khác nếu khả thi. Lead cân ngưỡng nguy cơ, mật độ lính và mana dự trữ.
19. **Sáng tạo · Tha lính và bằng chứng mở trận A4.** Cố ý mở lối cho lính đi có tính như chủ động thả người? Cô tin điều tận mắt thấy hay cả lời báo có nguồn? Chọn này quyết một hành động nhân từ nào dẫn tới đối chất. Đề xuất dùng trong bản thử là chỉ tính chủ động thả sống đúng lính đã nhận diện The Blue, rồi cô nhận bằng chứng đủ và gặp Tuxedo. Bị đánh ngắt giữa lúc giữ chưa đủ.
20. **Sáng tạo · Sau trận A4.** Tuxedo tỉnh ở đâu, cô có trở lại không, và chuyện tiếp ra sao nếu cô chết trước trận, cả hai cùng gục hoặc hiệu ứng còn sót gây chết? Đề xuất dùng trong bản thử là dưới 30 thiện cảm đi theo nhánh bị kết liễu đã chốt, từ 30 cô bỏ đi và cậu tỉnh sau 60 giây mô phỏng tại chỗ nếu an toàn. Bên thứ ba ngắt trước phân xử thì chờ gặp lại. Ca chết bởi hiểm nguy đi theo cái chết thực, các kết thúc ngoại lệ và lần gặp lại chờ duyệt.

[Thiết kế Mèo mướp](../../.agents/plans/game-completion/tabby-companion-design.md)

### Mỹ thuật, tích hợp và nội dung

21. **Sáng tạo · Chất lượng hình trước khi đưa vào đảo.** Duyệt mức rực V5 hay chỉnh tiếp mép lửa, lá và nét lửa/đất? Với v005 ưu tiên tuyết bám tán, đường vào lõi rừng hay dải hoa? Đề xuất dùng mặc định là dùng V5 và A–F làm mốc duyệt, thử thêm lối vào lõi và tuyết bám tán. Chờ duyệt thay mỹ thuật chính thức hoặc bỏ tài nguyên nhà cung cấp đã kiểm kê.
22. **Cân bằng/kỹ thuật · Điều kiện mở rộng.** Dựng rộng ngay hay kiểm hai ô v005 kề nhau trước? Cần biết sai lệch biên, RAM và dung lượng cỏ trước khi dùng cho tuyến chơi. Đề xuất dùng mặc định là kiểm hai ô trước, Lead xác nhận công cụ dựng ô còn dùng, ngưỡng hình ảnh/hiệu năng và lịch đổi avatar. P1 thử chung một mốc chạm cho Tuxedo/lính, mỗi mẫu một bộ phát chuyển động, rồi mới mở ghép cặp, ngựa và Burst.
23. **Sáng tạo · Giao dịch và nội dung chính thức.** Dùng Ture hay đổi hàng, người bán hoảng/thù địch còn bán không, giá và lời thoại thế nào? Điều này quyết đường tiếp tế và phản ứng xã hội. Đề xuất dùng trong bản thử là giữ giao dịch mẫu khi người bán bình thường, giá tạm và lời hiện có, chờ duyệt đồng tiền và nội dung chính thức.

[Nhật ký các quyết định đã chốt](CreativeDirection/GAMEPLAY_DECISIONS.md) · [Các mục duyệt trong lộ trình CR1](../../.agents/plans/game-completion/unified-contracts-roadmap.md#decisions-to-resolve)

## 4. Kế hoạch tiếp theo

| Đợt | Khi nào có thể chơi và kiểm gì |
| --- | --- |
| **0 · Giữ bản đang chơi** | Hoàn tất phần DF1 còn mở. Chơi lại tuyến hiện tại và thử Continue lúc đang vác, giữ đòn hoặc chờ báo động. So kết quả nhân chứng, dấu vết, nhiệt, đồ mang và phím đổi được qua tải lại. |
| **1 · Xong nền chuyển động P1** | Vào game với Tuxedo và còn lựa chọn Knight. Thử đi, chạy, tiếp đất và cùng một cú đấm trên lính, kiểm chân, tiếng bước và thời điểm chạm. |
| **2 · Chơi thử lén lút, đánh và phóng tỏa** | Qua cùng một chốt bằng hai cách tự chọn, thử hạ sống hay rút, áo tàng hình và pháo sáng. Xem ai thật sự thấy, ai giữ chốt, ai nhận tin và lúc nào lệnh tìm kiếm bắt đầu. |
| **3 · Xong vòng nhiệm vụ P2** | Dẫn The Blue bằng trứng, đổi chỗ mang, cưỡi và niệm, thử đường có nhiệt và địa hình cản trở. Chơi tới lúc trứng cuối mất, thấy lượt thua được giữ và mở lượt mới. |
| **4 · Xong phần Mèo mướp P3** | Chia nhau trinh sát và cưỡi ngựa riêng, so tin gần/xa và cũ/mới trên bản đồ, thử pháo thấy được hoặc bị che. Chơi tha lính → đối chất → thắng hoặc hai kiểu thua, rồi tải lại để kiểm hậu quả. |

Các mốc cần cả lượt chơi tay do người kiểm tự chọn cách giải và lượt chạy lặp để đối chiếu. Đo chi phí trên cùng tuyến và cùng máy trước khi mở rộng. [Lộ trình chi tiết](../../.agents/plans/game-completion/unified-contracts-roadmap.md#implementation-roadmap)
