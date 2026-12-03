# Điền dữ liệu hội thoại SD7

Sau khi Lead nhập assembly, tạo **MochiGrove → Dialogue → Catalog** trong Inspector. Các ID giữ ổn định qua chỉnh lời, đổi vị trí hàng và lưu game. Dùng ID phân biệt hoa thường. Nhập lời và lựa chọn trong GameStrings EN. Mọi chữ trong ví dụ dưới đây là `TODO(author)`.

| Mục trong catalog | Dữ liệu cần điền |
| --- | --- |
| Hooks | ID, các nguồn đã bind trong host, ambient hoặc hai vai, lời mời hoặc mở từ Interact, TTL và chính sách chờ khi bận. |
| Variants | Hook ID, mode, priority, voice profile để xác định tầm, entry, giới hạn phiên, grace, cooldown và once. Bark có một Line. Conversation có thể có cue mời và các node Line, Choice, End. |
| Voices | ID, tầm mét, duration và min-read tính bằng giây, Trace Definition do Information cấp và cue ID nếu cần. Giá trị mặc định trong Inspector là `TODO(author)`. |
| Điều kiện | Một hàng gồm các điều kiện AND. Nhiều hàng là OR. AlertLevel dùng C0, C1, C2, C3 theo đọc hiện hành của NPC. AttitudeBand dùng tên trong AgentAttitude qua track đủ điều kiện. SpeakerEvidence kiểm nguồn cho người mở hook. Tập toán hạng của các predicate còn lại do owner bind. |
| Choices | Key hiển thị, ID ổn định, điều kiện và một đích node hoặc Command ID. Khi mọi lựa chọn bị ẩn, runtime dùng fallback đã nhập hoặc kết thúc lượt. |
| Commands | Loại OpenTrade, QuestResponse hoặc CompanionProposal, ID bên owner, option ID nếu cần và ba role sender, recipient, owner. Owner kiểm lại khi người chơi chọn. |
| History aliases | Map trực tiếp ID Dialogue đã bỏ sang ID đang tồn tại theo duyệt của Lead. Alias tác động khi đọc lịch sử. |

Viết GameStrings theo định dạng `entries/id/text`. Mỗi row thuộc Dialogue có đúng một key. Ví dụ bản nháp:

```json
{
  "entries": [
    { "id": "draft.dialogue.vendor.open", "text": "TODO(author)" },
    { "id": "draft.dialogue.vendor.choice", "text": "TODO(author)" }
  ]
}
```

- Với lời chào trong ca bán hàng, thêm hook Bark có RoutineActivity và một Conversation có OpenTrade. Dùng profile stock do Trade quản lý.
- Với lính nhận mô tả, thêm variant priority cao có SpeakerEvidence thuộc nguồn đã duyệt. Variant phổ thông dùng khi các cổng hội thoại chung vẫn đạt.
- Với offer phụ, thêm biến thể có OwnerOffer và lựa chọn QuestResponse. Quest giữ trạng thái offer và receipt.
- Với phản hồi Mèo mướp, host map Answer hoặc reason từ ReplyFact đã commit vào hook đã bind. Nội dung phản hồi và key do tác giả điền.

`DialogueCatalogAsset.Bake` kiểm cấu trúc rồi lập chỉ mục. `FindPriorityOverlaps` liệt kê các cặp cùng priority để soát. `ValidateStrings` nhận các hàng EN trước khi GameStrings gộp key và danh sách reason key từ owner. Release báo lỗi cho key thiếu, trùng và còn `TODO(author)`. Presenter dùng `DialogueStrings.TryResolve` cho line, lựa chọn và reason, với bảng EN làm fallback.

Host bind nguồn vào `DialogueHookSource` tại thời điểm Agent đã chọn tiếp cận, `IVendorTrade.Traded` hoặc `ICompanion.Decided` đã commit. Đồng bộ quyền C01, perception và ngắt trước `Step`. Bàn giao shop do adapter chuyển focus. Information nhận Trace qua checked writer. Host lưu `DialogueHistorySnapshot` trong checkpoint, nghỉ bằng `SetFastForward` và tạo runtime mới khi đổi attempt. Khi không tìm được line hoặc option đã duyệt ở cả hai locale, presenter bỏ đoạn đó và gửi yêu cầu đóng lượt. Key lý do thiếu thì bỏ thông báo lý do. Các màn preview, duyệt, merge EN và ghép scene thuộc phần tích hợp.
