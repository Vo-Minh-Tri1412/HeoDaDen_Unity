# Xưởng viết

Mở vault **HeoDaDen** trong Obsidian rồi chọn **Xưởng viết** từ [[HeoDaDen]]. Khi cần tra tên người, địa danh hay luật thế giới, gõ `[[` để nối ghi chú đang viết với lore trong vault.

## Viết một ghi chú mới

1. Bấm chuột phải vào thư mục tương ứng trong **Xưởng viết**, chọn **New note** và đặt tên dễ tìm.
2. Trong ghi chú trống, nhấn **Ctrl+P**, chọn **Templates: Insert template**, rồi chọn mẫu cùng loại.
3. Điền các ô ở đầu trang và thay `TODO(author)` trong phần viết. Giữ `status` là `nháp` khi còn viết. Đổi sang `xong` khi nội dung đã sẵn sàng cho Lead đọc.

## Bảng ghi chú

Mỗi bảng chia nhóm **nháp** và **xong**. Dùng **Filter** trên bảng để thu hẹp theo trạng thái, vai trò hoặc điều kiện. Bấm tên ghi chú để mở. Hai khung mẫu trong mỗi bảng có thể dùng để xem cách điền.

| Thư mục và bảng | Chọn mẫu |
| --- | --- |
| [[Xưởng viết/Bảng/Câu thoại NPC.base\|Câu thoại NPC]] | Mẫu câu thoại NPC |
| [[Xưởng viết/Bảng/Thư Mèo mướp.base\|Thư Mèo mướp]] | Mẫu thư Mèo mướp |
| [[Xưởng viết/Bảng/Nhiệm vụ phụ.base\|Nhiệm vụ phụ]] | Mẫu nhiệm vụ phụ |
| [[Xưởng viết/Bảng/Câu chuyện NPC.base\|Câu chuyện NPC]] | Mẫu câu chuyện NPC |
| [[Xưởng viết/Bảng/Mốc cốt truyện.base\|Mốc cốt truyện]] | Mẫu mốc cốt truyện |

## Những phần còn cần viết

- [ ] Lời lính tuần khi hỏi người đi đường, phản ứng với niệm phép và báo tình huống đã thấy (W1–W2, W21).
- [ ] Lời chào, mua bán và kể lại của dân. Kiểm tra nhân vật thực sự đã gặp ai hoặc đã nhận tin gì trước khi viết biến thể D7 (W3, W7, W23, W26).
- [ ] Lời Mèo mướp khi nhận việc, từ chối hoặc phản ứng với nguy hiểm và thiện cảm (T1–T10, W24–W25).
- [ ] Thư quả cầu về chuyện Mèo mướp gặp khi đi làm nhiệm vụ. Chọn ảnh, clip, tin đính kèm và hồi âm nếu cần (W29–W30).
- [ ] Nhiệm vụ phụ dọc đường có phần thưởng xứng với thời gian bỏ ra (W3, W25).
- [ ] Chuyện NPC dựa vào điều họ biết và người họ muốn kể. Viết các đoạn cốt truyện có thể xuất hiện theo tình hình thực tế (W28, W31).

## Tra trục phản ứng

Chọn những trục làm đổi lời nói. Một tình huống có thể dùng chung câu thoại nếu các khác biệt còn lại chưa ảnh hưởng cách nhân vật nói.

| Trục | Điền khi viết thoại |
| --- | --- |
| N1 · Vai trò | Lính tuần, lính chốt, trinh sát, người đưa tin, chỉ huy, nhóm dân, Mèo mướp hoặc thú. |
| N2 · Tình huống | Điều NPC thấy hoặc nghe. Với lính tuần tra tra bảng 1–9. Với dân tra D1–D7, Mèo mướp T1–T10, người đưa tin R1–R6, chỉ huy H1–H8 trong `INFORMATION_AND_REACTIONS.md`. |
| N3a · Cảnh giác | C0 bình thường · C1 bất an · C2 cảnh giác · C3 truy quét. |
| N3b · Thái độ với Tuxedo | Bình thường · Chú ý · Nghi ngờ · Hoảng · Thù địch. |
| N3c · Tình trạng của NPC | Khỏe hoặc bị thương · một mình hoặc có đồng đội · ngày hoặc đêm · gác, tuần hoặc nghỉ. |
| N4 · Tính khí | Can đảm hoặc nhút nhát · kỷ luật hoặc lơ là. Dùng để nắn cách phản ứng trong cùng tình huống. |

| Mã | Biểu hiện Tuxedo mà NPC có thể thấy |
| --- | --- |
| P1 · P2 · P3 | Đi bình thường · chạy hoặc đi vội · lén lút hoặc núp. |
| P4 · P5 · P6 | Niệm phép (ghi nguyên tố nếu cần) · cầm vũ khí · dính máu hoặc bị thương. |
| P7 · P8 · P9 | Vác người hoặc xác · mang trứng lạ · ở vùng cấm. |
| P10 · P11 · P12 | Đi đêm, không mang đèn · đi cùng Mèo mướp hoặc cưỡi ngựa · diễn phản ứng. |

## Bàn giao cho Lead

> [!note]- Các ô SD7 trong mẫu câu thoại
> `id` là **Dialogue Id** của biến thể. `hookId` dẫn tới Hook Definition đã bind. `mode`, `priority`, `accessProfileId`, `entry`, `cooldownSeconds`, `once`, `deadlineSeconds` và `graceSeconds` đi theo Dialogue Definition. Giữ ID ổn định khi đổi tiêu đề hoặc câu chữ. Tầm, kênh giao tiếp, thời lượng đọc và giọng mặc định lấy từ Access/Voice profile đã chọn. Deadline và grace áp dụng cho Conversation.
>
> Các ô N1–N4 ghi ngữ cảnh tác giả muốn. Lead chọn Hook đã bind và diễn đạt các điều kiện chạy được bằng `conditions` theo registry SD7. Mỗi mục trong danh sách có dạng `nhóm | preset | operandId | subjectRole | otherRole | negate`. Điều kiện phải cùng đúng trong một nhóm (1–3, tối đa 6 mục mỗi nhóm). Đạt một nhóm là đủ. `otherRole` có thể để trống và `negate` dùng `true` hoặc `false`. Phép phủ định đòi giá trị đã biết. Chẳng hạn dùng preset `RoutineActivity` cho ca làm, `AttitudeBand` cho thái độ và `SpeakerEvidence` cho điều nhân vật đã biết từ một nguồn. `[]` giữ các cổng mặc định của hệ.
>
> Trong **Lời thoại**, mỗi đề mục con `### ID` là Node Id của một Line. `speakerRole` là vai trong hook (`Initiator` hoặc `Partner`). `stringKey` là khóa String Table, đoạn văn là nháp lời. `nextNodeId` nối tới nút tiếp theo. `voiceProfileId` và `cue` có thể để trống để dùng profile mặc định. Bark dùng một Line và để trống đích.
>
> Với Conversation, khung có lựa chọn minh họa mục **Lựa chọn** (Choice) và **Kết thúc** (End). `chooserRole` là vai được chọn, `fallbackNodeId` dùng khi không còn lựa chọn. Mỗi hàng có Choice Id, String Key, chữ hiện trên lựa chọn, điều kiện theo quy ước nhóm (mỗi điều kiện cách nhau bằng `<br>`) và đúng một đích node hoặc Command Id đã được hệ sở hữu cấp. Nếu có dấu `|` trong ô bảng, thêm `\` trước dấu đó. End dừng lượt. Lead duyệt String Key và bản tiếng Anh trước khi đưa vào game.

> [!note]- Các ô của thư quả cầu
> Dùng Properties để ghi lúc thư phù hợp. **Nội dung thư** chứa lời Mèo mướp. Tệp ảnh và clip để trong `imageAttachments` và `clipAttachments`. **Tin đính kèm trên bản đồ** ghi điều Tuxedo sẽ nhận khi quả cầu tới. **Hồi âm của người chơi** ghi lời, điều kiện hiện và gợi ý hệ quả để Lead nối vào hệ thống. Thư có thể giữ lại hoặc thuật khác sự thật theo lựa chọn của tác giả (W30).
