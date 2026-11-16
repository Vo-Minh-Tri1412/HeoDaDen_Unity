# Hợp đồng tích hợp sân tập

## TrainingSession

- `Begin(TrainingContext)` là coroutine chỉ được gọi một lần trên mỗi instance.
- `Reset(clearStatistics = true)` hủy hành động/đạn, chuyển focus về area để đợi collider, đặt lại actor/dummy rồi trả focus cho actor. Không reset clock của host.
- `Stop(reason)` vô hiệu hóa generation, ngừng input/action, trả focus, hủy đối tượng sở hữu và đợi destruction trước khi phát `Ended` đúng một lần.
- `Abort` dành cho shutdown host: trả ngay các resource/scopes quan trọng và xếp destruction theo semantics của Unity. Nếu host vi phạm hợp đồng giữ return focus, các anchor bất hoạt được giữ và báo lỗi, không tự giải phóng handles của host.
- `TrainingResult` chỉ có reason và thống kê; không chứa cờ hoàn thành Opening hoặc save schema.

Host cấp WorldStreamer đang chạy, return focus/camera target còn sống, clock đơn điệu, time/input/view services và content root. Trong thời gian mượn focus, host không tự SetFocus/Teleport hoặc hủy return target. WorldStreamer là chủ sở hữu duy nhất của Terrain handles.

Standalone `TrainingEntry` sở hữu world trong cùng scene và vòng đời global services. Opening sau này tích hợp `TrainingSession` trực tiếp với services hiện có; không chồng thêm một standalone entry lên world đang chạy.

## Gameplay Core

`MochiGrove.Gameplay.Runtime` không tham chiếu World, Training hoặc Opening. Motor nhận `IMovementGate`; Scene/World implementation nằm ở Training. Profile/configuration dùng Unity serialization; runtime state nằm trên actor/execution/session.

- `ActionCoordinator` cấp token gắn với đúng coordinator và sequence. Cooldown không chiếm action slot.
- `AbilityExecutor.TryBegin/Commit/Cancel` dùng handle theo owner/generation. Chỉ commit mana/cooldown sau khi factory chuẩn bị reservation thành công.
- `IProjectileReservation.Dispose` chỉ trả reservation chưa activate. Sau activate, launcher sở hữu projectile; actor/session phải cancel/dispose launcher khi reset/thoát.
- `HitResolver` chống hit trùng theo receiver trong execution và từ chối identity cũ. `IDamageReceiver` sở hữu health; presentation không tự sửa health/thống kê.
- `TrajectoryProcessor.Build` dùng workspace cho preview; `Freeze` tạo snapshot riêng cho đạn. Preview tiếp theo không được làm đổi đường đã commit.

## Input, time và presentation

- Một input source clone action asset; không bật/tắt asset dùng chung. Gameplay actions có cùng map, Pause nằm trong map luôn bật. UI map có các role Point/Click/Navigate/Submit/Cancel đã được công cụ authoring tạo.
- Camera/Drawing đều khóa cursor OS. Router chuyển một delta tới đúng một context và bỏ delta lúc đổi context. Drawing dùng virtual cursor, camera giữ pose/FOV; resize viewport hủy gesture.
- Time service của host giữ giá trị gốc; leases lấy hệ số nhỏ nhất. Pause không bị hủy bởi việc release slow motion. Dispose khôi phục đúng giá trị trước đó.
- Animation graph được đánh giá từ clock/timeline gameplay. Melee motion kết thúc trước exit blend; action slot chỉ trả sau cả hai. Các clip chỉ diễn đạt hành động, không tạo gameplay event.

Các tích hợp quan trọng phải giữ integration tests cho world mượn, cancellation trong loading/drawing, resource cleanup, content variants và Windows Player. Chỉ công bố những đường chạy có evidence; renderer, audio audition và artistic approval là các bằng chứng khác nhau.
