# Trạng thái và nợ kỹ thuật sân tập

Sân tập luyện tự do tại nhà/sân Meadow trên đảo v004 đã triển khai. Đây không phải toàn bộ Opening; không có hội thoại truyện, objective bắt buộc, save đĩa hoặc cờ hoàn thành Opening.

## Đã có kiểm chứng

- Unity 6000.6.9f1: diagnostic 43/43 EditMode và 13/13 PlayMode; gồm World, gameplay, input, physics, cancellation và lifecycle.
- Windows diagnostic Player chạy thực tế 20 vòng vào–reset–thoát, xác nhận melee và phép trúng dummy, render offscreen 1920×1080. Đây không phải benchmark chơi windowed thông thường.
- Hai cấu hình nội dung/presentation, focus mượn, pause/slow leases và ranh giới assembly có integration tests.
- Biên bản candidate cuối, fingerprint, kết quả và build nằm ngoài runtime trong `D:/Starter Game/TrainingEvidence/20261115T195032Z/DeliveryValidation`. Chỉ các receipt có kết quả thành công mới là gate đã đạt.

## Giới hạn còn lại

- Chưa có Opening integration thực tế, combo, AI đánh trả, vật chất môi trường, đóng băng mục tiêu, save hoặc multiplayer.
- Quỹ đạo 3D suy từ nét màn hình với độ sâu tiến dần; chưa có chỉnh sửa 3D tự do.
- VFX và SFX phép/tiếng vung đòn chưa có mẫu phù hợp được xác nhận. Đường/sphere chỉ là gameplay indicators; nhà và model là placeholder.
- CC0 SFX/music đã import và có mixer. Chưa nghe được trong môi trường kiểm chứng này; `AudioPalette.ApprovedForRuntime` tắt cho tới khi nghe và duyệt loop trong Unity.
- Chưa có kiểm chứng thao tác Odin bằng tay hoặc đánh giá cảm giác điều khiển trong cửa sổ chơi có người vận hành. Odin/native asset authoring đã compile; PlayMode kiểm tra scene bindings.
- Chưa có independent review được cách ly cơ học: Codex CLI review probe bị từ chối model trước khi chạy. Đã thực hiện self-review và simplification; không gọi đây là crossworking đầy đủ.
- Nếu host phá hợp đồng giữ focus cũ, Stop chuyển Failed và giữ anchor bất hoạt để có thể phục hồi; đường host vi phạm này chưa được chứng nhận production.
- GPU frame timing chưa có mẫu hợp lệ trong Windows batch/offscreen. Không lấy GPU 0 ms hoặc working set 0 từ API không hỗ trợ để công bố hiệu năng. RAM tiến trình và VRAM toàn thiết bị được ghi riêng khi có external telemetry.

## Baseline và rủi ro tích hợp

- Baseline sửa `90e13487b76c6e7664cfd6a8481c343f233deb86` bảo toàn byte TerrainData/SourceArt, 1792 file và 894 GUID; đã push private origin/main theo yêu cầu.
- Cold Editor làm thay đổi một số metadata analytics/cloud và danh sách URP runtime settings sinh cho Player. Chỉ khôi phục byte gốc sau khi đối chiếu chính xác trường sinh tự động; diff và bằng chứng giữ ngoài project. Không sửa 64 Terrain hoặc nguồn đảo.
- Cinemachine thực tế của Unity 6000.6 là Core package 6.6.0, không phải 3.1.7 trong đề xuất ban đầu. UPM đã resolve/compile 6.6.0 và glTFast 6.21.0.
- Bộ clip Generic chỉ dùng với skeleton tương thích. Thay skeleton cần clip/retarget riêng và kiểm thử; không hứa retarget tùy ý.
- Hai Editor song song từng gây OOM; các lượt kiểm chứng sau chạy tuần tự. Crash evidence giữ ngoài repo.
