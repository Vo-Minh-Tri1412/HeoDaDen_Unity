# Trạng thái kiểm chứng Environment

Ngày17/11/2026. Chưa nghiệm thu production; không coi các gate đang chờ là đã đạt.

## Đã kiểm chứng trong checkout phát triển

- Unity6000.6.9f1: compile thành công;74/74 EditMode;37/37 PlayMode trước hai ca bổ sung cuối. Ca runtime Terrain invalidation đạt1/1. Sau simplification, nhóm bốn ca catch-up200ms, vật thể di chuyển/disable, tường che và Terrain invalidation đạt4/4.
- Cả ba lượt Windows Development Player có cửa sổ ở30/60/120FPS đều hoàn thành phép vẽ thật, phản ứng đất/không khí, chuyển pha nước,20 vòng phiên tập và20 vòng tải/dỡ vùng. Mỗi lượt đo1.200 frame,512 bodies,17.664 mẫu và8 nguồn đứng yên.

| Giới hạn frame | Environment P95 | Frame P95 | Cấp phát managed Environment sau warm-up |
|---|---:|---:|---:|
|30FPS|5,5422ms|33,4143ms|0B/frame|
|60FPS|2,9426ms|16,7164ms|0B/frame|
|120FPS|2,3890ms|8,3843ms|0B/frame|

Mục tiêu Environment P95≤2ms **chưa đạt**. Gate hiệu năng dừng ở trạng thái chưa nghiệm thu; không đổi budget, bỏ tick hoặc bỏ mục tiêu để làm báo cáo xanh. Nguồn chuyển động, mật độ stress và ngân sách bộ nhớ riêng của Environment cần đo tiếp. RAM của cả Player và VRAM driver có số đo riêng, không được dùng thay cho64MiB working set/128MiB cache của subsystem.

Các lượt trên dùng DiagnosticBuild7; sau đó có simplification bỏ ba giá trị cache trùng và thêm ca test200ms, không thay thuật toán. Chúng là bằng chứng chẩn đoán. Bản mã cố định cần chạy lại compile/test/build/player trong checkout riêng; tree/fingerprint và receipt cuối nằm ngoài runtime.

## Các gate còn thiếu

- Cổng CPU2ms chưa đạt; bộ nhớ riêng, stress nguồn chuyển động và profiler capture đầy đủ còn chờ.
- Review độc lập có sandbox chỉ đọc chưa chạy được: CLI từ chối model trước khi thực thi, cả khi thử model mặc định. Không thay bằng review tự thực hiện rồi gọi là độc lập.
- Có ảnh Player thực và kiểm thử input/uGUI. Chưa xác nhận thao tác thủ công trên cửa sổ Odin. Không tự xử lý hộp thoại Windows Security thay người dùng.
- Cần hoàn thiện admission/cache rollback khi preparation thất bại và kiểm chứng topology/subgrid holes trước khi mở rộng nội dung. Năng lượng đã thay đổi không được âm thầm xóa để vừa capacity.

## Hồ sơ

Evidence ngoài project: `D:/Starter Game/EnvironmentEvidence/20261116T225527Z`. Mỗi lần chạy giữ lệnh, XML/JSON, log và manifest; các lần thất bại không bị ghi thành đã qua. Bản mã nguồn, assets native và hướng dẫn được tách khỏi build/capture tạm. Không commit/push tự động.
