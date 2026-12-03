---
kind: npc-dialogue
status: nháp
role: TODO(author)
situation:
  - TODO(author)
alert:
attitude:
health:
company:
timeOfDay:
activity:
temperament: []
conditions: []
mode: Conversation
id: TODO(author)
hookId: TODO(author)
priority: 20
accessProfileId: TODO(author)
entry: line-1
cooldownSeconds: 10
once: false
deadlineSeconds: 45
graceSeconds: 0.5
---

# Khung hội thoại có lựa chọn

%%
Chọn vai trò N1 ở `role`. Ở `situation`, ghi điều NPC thấy hoặc nghe. Tra mã P1–P12 và các bảng tình huống trong [[Xưởng viết/Bắt đầu ở đây#Tra trục phản ứng|Tra trục phản ứng]].
N3a `alert` nhận C0–C3. N3b `attitude` nhận Bình thường, Chú ý, Nghi ngờ, Hoảng hoặc Thù địch.
N3c điền `health` (khỏe/bị thương), `company` (một mình/có đồng đội), `timeOfDay` (ngày/đêm), `activity` (gác/tuần/nghỉ) khi liên quan. N4 `temperament` ghi can đảm/nhút nhát, kỷ luật/lơ là khi tính khí làm khác cách nói.
Bark dùng một câu. Chọn Conversation nếu có nhiều lượt hoặc lựa chọn. Có thể viết bối cảnh và lời trước, rồi điền mã SD7 với Lead theo [[Xưởng viết/Bắt đầu ở đây#Bàn giao cho Lead|Bàn giao cho Lead]].
%%

## Lời thoại

### line-1

- speakerRole: Initiator
- stringKey: TODO(author)
- nextNodeId: choice-1
- voiceProfileId:
- cue:

TODO(author)

%%
Với Conversation, thêm một khối `### ID` cho mỗi câu. Nối `nextNodeId` tới một câu, nút lựa chọn hoặc nút kết thúc. Xem khung có lựa chọn trong bảng Câu thoại NPC.
%%

## Lựa chọn

### choice-1

- chooserRole: Partner
- fallbackNodeId: end-1

| Choice Id | String Key | Chữ hiện trên lựa chọn | Điều kiện | Đích node | Command Id |
| --- | --- | --- | --- | --- | --- |
| option-1 | TODO(author) | TODO(author) | | end-1 | |

## Kết thúc

### end-1
