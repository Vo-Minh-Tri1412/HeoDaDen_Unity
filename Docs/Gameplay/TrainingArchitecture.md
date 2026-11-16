# Kiến trúc sân tập đồng cỏ

Trạng thái: đã triển khai sân tập; phạm vi kiểm chứng và các giới hạn xem TrainingDebt.md và receipt candidate bên ngoài runtime.

```mermaid
flowchart TD
  Entry[Training Entry / Composition Root] --> Training[Training.Runtime]
  Entry --> World[World.Runtime]
  Entry --> Gameplay[Gameplay.Runtime]
  Training --> Gameplay
  Training --> Bridge[Training World Bridge]
  Bridge --> World
  Editor[Training.Editor / Odin] --> Training
  Editor --> Gameplay
  Opening[Opening sau này] -. Begin / Stop / Result .-> Training
```

Gameplay.Runtime không tham chiếu World, Training hoặc Opening. Luật hành động, damage, tài nguyên và quỹ đạo phải dùng được trong fixture không có sân tập. Training sở hữu nội dung của phiên; WorldStreamer hiện có vẫn là chủ sở hữu duy nhất của Terrain Addressables handles.

## Các trục trạng thái

| Chủ sở hữu | Trạng thái hoặc dữ liệu |
|---|---|
| Session | Loading, Active, Paused, Stopping, Failed |
| Motor | Grounded/Airborne và chính sách cho phép di chuyển |
| Action coordinator | Action slot cho Melee hoặc Ability execution |
| Input router | Camera, Drawing, UI |
| Ability instance | Mana và thời điểm từng ability hết cooldown |
| Presentation | Clip/mixer/socket; không quyết định damage hoặc mở khóa hành động |

Cooldown không chiếm action slot. Ngắm không chiếm action slot. Animation không tự phát gameplay event. Cấu hình dùng Unity serialization; trạng thái runtime không ghi vào ScriptableObject dùng chung.

## Ownership và vòng đời

```mermaid
sequenceDiagram
  participant H as Host / Entry
  participant S as TrainingSession
  participant W as World Bridge
  participant A as Action / Ability
  H->>S: Begin(context)
  S->>W: Mượn focus, đợi collider và sàn
  S->>S: Tạo actor, dummy, UI bindings
  H->>S: Reset hoặc Stop
  S->>S: Chặn lệnh và tăng generation
  S->>A: Cancel, đóng hit window
  A->>A: Release slow lease và projectile
  S->>S: Release input/UI scopes, gỡ subscriptions
  S->>W: Trả focus trước khi hủy actor
  S-->>H: Ended(result) đúng một lần khi Stop hoàn tất
```

Host sở hữu time service và input router. Slow motion và pause giữ lease riêng; hệ số hiệu lực là giá trị nhỏ nhất. Dispose lease có tính idempotent và không ghi đè lease còn hiệu lực. Khôi phục giá trị timeScale/fixedDeltaTime/cursor/input đã mượn; không giả định giá trị trước đó là 1.

World mượn phải có focus cũ còn sống và không đang teleport. Training không disable world mượn, không lấy hoặc release handles của WorldStreamer. Entry chỉ shutdown world mà chính nó tạo trong scene độc lập.

## Thay nội dung

- Thay model bằng presentation prefab cùng clip set tương thích, không sửa motor/combat.
- Thay thông số đòn/phép bằng asset; thay kiểu thực thi bằng strategy cục bộ.
- Thay TrainingDefinition/area prefab không cần sửa Gameplay.Runtime.
- Không dùng tên object, scene-wide search hoặc asset fallback để sửa bindings bị thiếu.

Các integration tests và báo cáo kiểm chứng phải đi cùng thay đổi tại các ranh giới này.
