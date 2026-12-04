# Danh sách tải animation từ Mixamo (Lead · 04/12/2026)

Mục tiêu: đủ động tác cho di chuyển mượt 8 hướng, di chuyển nâng cao (lướt tới, bật lùi, nhảy lướt, lăn, trượt), cận chiến G1–G2 và phản ứng bị đánh theo vùng. Tên dưới đây là **từ khóa để gõ vào ô tìm của Mixamo**. Mixamo hay có vài biến thể cùng tên: xem thử và chọn bản sạch nhất (chân không trượt, không giật, đúng cảm giác nặng và chân thật). Không cần tải hết; mỗi dòng 1–2 bản là đủ.

## Cách tải

1. Vào mixamo.com, đăng nhập tài khoản Adobe miễn phí. Giữ nhân vật mặc định **Y Bot** (không cần tải Tuxedo lên).
2. Chọn động tác, bấm **Download** với: Format **FBX for Unity (.fbx)**, Skin **Without Skin**, Frames per Second **30** (riêng nhóm Cận chiến và Phản ứng chọn **60** để mốc chạm chính xác), Keyframe Reduction **none**.
3. **In Place:** tick cho nhóm Di chuyển cơ bản (đi, chạy, đi ngang, đi lùi). **Không tick** cho lướt, bật lùi, lăn, nhảy, đòn đánh, phản ứng: giữ nguyên quãng đường để Codex đọc đúng khoảng cách di chuyển.
4. Lưu tất cả vào `D:/Starter Game/My project (1)/SourceArt/Animations/Mixamo/`, chia thư mục con theo nhóm bên dưới (A-DiChuyen, B-NangCao, C-CanChien, D-PhanUng, E-Phep, F-TuongTac). Giữ nguyên tên file Mixamo.
5. Đọc lại điều khoản dùng Mixamo của Adobe khi tải (theo hiểu biết của Lead: dùng được trong game thương mại, không phát lại file gốc).

## A. Di chuyển cơ bản (In Place) — cho chuyển động mượt 8 hướng

| Từ khóa | Dùng cho |
| --- | --- |
| Idle (2–3 bản: thở, nhìn quanh) | Đứng yên, đổi bản cho đỡ lặp |
| Walking | Đi thẳng |
| Walking Backwards | Đi lùi (thay cái giật lùi kỳ lạ hiện tại) |
| Left Strafe Walking, Right Strafe Walking | Đi ngang trái/phải |
| Running | Chạy |
| Running Backward | Chạy lùi |
| Left Strafe, Right Strafe | Chạy ngang |
| Fast Run / Sprint | Chạy nước rút |
| Left Turn 90, Right Turn 90, Turn 180 (hoặc Standing Turn) | Quay tại chỗ, không xoay trượt chân |
| Crouched Walking, Crouch Idle, Sneaking | Lén |
| Crouch To Stand, Stand To Crouch | Chuyển tư thế |

## B. Di chuyển nâng cao (không tick In Place)

| Từ khóa | Dùng cho |
| --- | --- |
| Standing Dodge Backward | **Bật lùi** |
| Dodging Left, Dodging Right | Né ngang |
| Sprinting Forward Roll, Stand To Roll | **Lăn tới** |
| Running Slide | Trượt người tới |
| Running Jump | **Nhảy lướt tới** khi đang chạy |
| Jump (Standing Jump) | Nhảy tại chỗ |
| Jumping Up, Jumping Down | Nhảy lên bậc, nhảy xuống |
| Falling Idle | Đang rơi |
| Falling To Landing, Hard Landing | Tiếp đất nhẹ / tiếp đất mạnh |
| Jump Over / Vault | Vượt chướng ngại thấp |
| Climbing Up Wall / Climbing | Leo |
| Braced Hang, Hanging Idle, Climbing (ledge) | Bám mép, leo lên mép |
| Run To Stop / Running Stop | Dừng gấp khi chạy (bớt cảm giác trượt) |

Ghi chú: Mixamo không có động tác "lướt tới" (dash) riêng tên đó. Lướt tới sẽ ghép từ **Running Slide**, **Sprinting Forward Roll** hoặc đoạn đầu của **Running Jump**, cộng xử lý chuyển động gốc trong Unity.

## C. Cận chiến (60 fps, không tick In Place)

| Từ khóa | Dùng cho |
| --- | --- |
| Fighting Idle / Bouncing Fight Idle | Thế thủ |
| Jab / Lead Jab | Đấm thọc |
| Cross Punch | Đấm thẳng |
| Hook Punch | Đấm móc |
| Uppercut | Đấm móc lên |
| Elbow Punch | Khuỷu tay |
| Punch Combo / Jab Cross / Punching | Chuỗi đòn mẫu (để cắt và nối) |
| Knee Kick / Knee Strike | Gối |
| Mma Kick / Kicking / Low Kick | **Đá thấp** (đang thiếu cho G1) |
| Roundhouse Kick | Đá vòng |
| Front Kick / Push Kick | Đạp thẳng |
| Center Block, Body Block, Blocking | **Thế đỡ** (vào, giữ) |
| Fight dodge, Bouncing dodge (nếu có) | Né trong thế đấu |
| Shove / Push | Xô đẩy |

## D. Phản ứng bị đánh (60 fps) — cho thiết kế trúng vùng nào phản ứng nấy

| Từ khóa | Dùng cho |
| --- | --- |
| Head Hit | Trúng đầu, choáng nhẹ |
| Stomach Hit | Trúng bụng, hụt hơi |
| Kidney Hit / Side Hit | Trúng sườn |
| Hit Reaction (vài bản trước, sau, trái, phải) | Phản ứng chung |
| Stunned / Dizzy | Choáng |
| Stumble Backwards / Standing React Large | Bị đẩy lùi, loạng choạng |
| Kneeling / Falling To Knees | **Khuỵu gối** (đang thiếu cho G1) |
| Knocked Down / Falling Back | Ngã |
| Getting Up / Stand Up | Đứng dậy |
| Slipping / Slip | Trượt ngã (trên băng) |

## E. Phép thuật

| Từ khóa | Dùng cho |
| --- | --- |
| Standing 1H Magic Attack | Ra phép một tay |
| Standing 2H Magic Area Attack | Phóng tỏa quanh thân (Burst) |
| Standing 2H Cast Spell / Casting Spell | Vẽ và giữ phép |
| Magic attack while walking (nếu có) | Ra phép khi đang đi |

## F. Tương tác và sinh tồn

| Từ khóa | Dùng cho |
| --- | --- |
| Picking Up | Nhặt đồ |
| Pushing (đẩy vật nặng) | **Đẩy trứng** (đẩy tay gần như không nhúc nhích, vẫn cần động tác thử) |
| Pulling (kéo dây) | Kéo dây, ngựa kéo trứng |
| Drinking, Eating (nếu có) | Uống, ăn |
| Sitting Idle, Sit To Stand | Ngồi nghỉ |
| Lying Down / Sleeping Idle, Getting Up From Bed | Nằm nghỉ, thức dậy |
| Looking Around | Quan sát |
| Opening (cửa, rương) | Mở |

## Không có trên Mixamo (tìm nguồn khác sau)

- Động tác **hai người** đồng bộ: khóa cổ, quét chân cả hai phía, đập tường (G3). Gợi ý: quay video rồi đổi ra animation (Rokoko Vision, DeepMotion), hoặc gói trả phí.
- Động tác **người cưỡi ngựa** khớp với ngựa.
- Động tác cho **The Blue** (sinh vật 25 m): đi chậm, quay, giậm chân, ôm trứng. Cần gói thú/quái vật hai chân riêng.

## Sau khi tải

Báo Lead. Codex sẽ nhập vào Unity, đặt Humanoid, cắt clip, đặt mốc chạm cho đòn đánh, lập danh mục, và làm một lượt **tinh chỉnh chuyển động** (chuyển cảnh mượt giữa các clip, đi 8 hướng bằng blend tree, quay tại chỗ, khởi động và dừng, chân bám đất bằng IK, quãng đường lướt và lăn khớp gameplay), vì độ "chuyên nghiệp" phần lớn nằm ở khâu này chứ không chỉ ở clip.
