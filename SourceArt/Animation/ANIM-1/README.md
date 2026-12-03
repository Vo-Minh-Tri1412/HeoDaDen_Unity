# ANIM-1 · Clip và kiểm tra P1

`retarget-catalog.json` ghi đúng các subasset đang trỏ từ `TuxedoClips.asset`. Avatar Tuxedo và lính trinh sát dùng cùng bộ clip Humanoid. Bản T4 cung cấp mốc chân và tọa độ sole cho Tuxedo. Lính dùng model Humanoid mẫu Explosive và chất liệu của lính trinh sát trong sandbox. Sole của lính được đặt theo mặt phẳng nghỉ của rig để thử; cần xác nhận tại camera chơi.

## Chạy trong sandbox

1. Mở **Boot**, Play, chọn **New Game** hoặc **Continue** của sandbox. Trong `TheBlueSandbox`, `Use Legacy Player Avatar` để tắt sẽ chọn Tuxedo. Bật tùy chọn này và tải lại để đối chiếu Knight.
2. Đứng yên rồi di chuyển bằng WASD. Nghiêng nhẹ cần trái trên tay cầm hoặc đi chậm để quan sát chuyển tiếp đi/chạy; giữ Shift khi di chuyển để thử nước rút. Nhấn Space và thả phím di chuyển để quan sát tiếp đất và nhả chân.
3. Bấm chuột trái để đấm. Giữ chuột phải và bấm chuột trái với nguyên tố có phép ngắm để thấy đúng một lần phóng phép. Giữ Alt trái trong lúc di chuyển để thử cúi/lén. Tư thế cúi tạm thời hạ hông trên clip đi hiện có.
4. Đến gần lính trinh sát `guard-route` khi anh ta đang trực hoặc di chuyển. Kiểm khi anh ta tuần tra và khi luật AI đã cho phép ra đòn. Rig được bật trong 32 m. Ra xa rồi quay lại để kiểm tra tư thế hiện tại. Lính này hiện chỉ có locomotion và cú đấm do gameplay điều khiển.

## Hiệu năng và tiếp xúc

`SandboxAnimationTests.ProfileTwoHumanoidsInTheSandbox` log `ANIM-1` với p50/p95/p99/max theo ms mỗi lần lấy mẫu pose ở hai mức chi tiết sau warm-up. Phép đo này bao gồm công việc đồng bộ của graph/IK và chi phí đi qua nhánh tắt graph. Thu CPU tổng, render/skinning và các đỉnh chuyển mức chi tiết ở lượt đo Profiler riêng.

Đối chiếu chân ở camera chơi, trên mặt phẳng và trên tuyến cỏ/tuyết T4. Ghi độ hở sole và khoảng dịch lớn nhất từ lúc đặt chân đến lúc nhả, kể cả lúc phanh. So sánh với mốc 5 cm. Kiểm `MochiGrove.Animation.Pose.Near` và `MochiGrove.Animation.Pose.Far` trong Profiler. Mốc punch tạm lấy 25% và 50% của độ dài clip, tương ứng tỷ lệ wind-up và cửa sổ đòn của profile melee hiện có. Clip rút kiếm chỉ là hình thế thay cho động tác phóng phép.

## Clip còn thiếu

- Cúi đứng và cúi bước, giữ và mang, cưỡi/tiếp cận/lên/xuống yên, các gait và tiếp xúc của ngựa.
- Chuẩn bị, vẽ, giữ và phóng phép bằng tay, Burst, trúng đòn và chết.
- Động tác có hai vai cho nắm/siết, kéo và bàn giao, cùng động tác tương tác dụng cụ/chế tạo/ăn.

Tiến độ lưu của gameplay quyết định những pha nào có thể dựng lại. Tư thế do timeline lấy mẫu từ pha, tick và sequence sau khi owner khôi phục. Cú đấm/phép thường của sandbox hiện là hành động tạm thời, nên sandbox tiếp tục dùng quy tắc hiện có khi tải lại. C02 có kiểm thử khôi phục pha kéo dài và không phát lại mốc đã qua.
