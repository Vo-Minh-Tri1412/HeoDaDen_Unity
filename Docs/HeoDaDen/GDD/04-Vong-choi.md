# Vòng chơi

Tuxedo có bản đồ chỉ chứa điều cậu biết, đồ mang được, các phép và sự hỗ trợ có điều kiện của Mèo mướp. Cậu muốn dẫn The Blue tới nơi dân thấy mà vẫn giữ được trứng và tránh lộ việc mình làm. [Nhiệm vụ The Blue](03-Nhiem-vu-The-Blue.md)

```mermaid
flowchart LR
    A["Thu tin và đọc địa hình"] --> B["Chọn giờ, đường, đồ và phép"]
    B --> C["Di chuyển trứng hoặc thay đổi điều kiện"]
    C --> D["Thế giới phản ứng, người thấy có thể chuyển tin"]
    D --> E["Đọc hậu quả, nghỉ và tiếp tế"]
    E --> A
    D --> F["Công chúng biết, đi vào hồi kết theo nhánh"]
```

## Bốn lớp của bài toán

| Lớp | Người chơi tính gì |
| --- | --- |
| Thông tin | Ai biết gì, biết bằng cách nào, tin đã tới đâu và cậu còn thiếu gì. |
| Thời điểm | Ca gác, lượt dân qua đường, thời gian tin đi, độ cũ của dấu và lúc The Blue tiến hoặc đổi hướng. |
| Không gian | Tầm nhìn, địa hình che, chốt, chỗ giấu trứng và lối qua sông. |
| Trạng thái và tài nguyên | Trứng còn dùng được, mana, đói/lạnh, tải, thiện cảm và mức cảnh giác. Dùng phép hay nghỉ đều có giá và dấu vết. |

Cách trình bày bốn lớp là cách đọc GDD. Mục tiêu bài toán thông tin và thời điểm, tự do theo quy luật và hành vi NPC tự quyết đã chốt ngày 03/12. [W1–W7](12-Nhat-ky-quyet-dinh.md#w1w32--sổ-thiết-kế-chiến-thuật)

## Trải nghiệm X1–X9

| ID | Mục | Quyết định | Trạng thái |
|---|---|---| --- |
| X1 | Đọc được ý định NPC | Động tác, câu nói ngắn, cung màu chỉ báo hướng | Đã chốt · 03/12/2026 |
| X2 | Công cụ lập kế hoạch | Bản đồ có thanh kéo thời gian, lịch lính | Đã chốt · 03/12/2026 |
| X3 | Hậu quả thấy được | Sau mỗi sự cố hiện **cảnh báo nhỏ ở góc màn hình**, ví dụ "Một người dân đã báo về bạn với lính canh" | Đã chốt · 03/12/2026 |
| X4 | Nhịp căng và thả | Xen lúc căng (băng qua chốt) với lúc nghỉ (trại, nấu ăn) | Đã chốt · 03/12/2026 |
| X5 | Nhiều cách giải | Lén, đánh, phép, đánh lạc hướng, chờ thời | Đã chốt · 03/12/2026 |
| X6 | Áp lực thời gian và tài nguyên | Trứng cũ dần, mana, thức ăn, độ lạnh, thiện cảm Mèo mướp | Đã chốt · 03/12/2026 |
| X7 | Khám phá luật chơi | Học tập tính The Blue, con vật, lính; ghi vào kiến thức | Đã chốt · 03/12/2026 |
| X8 | Câu chuyện tự nảy sinh | Từ luật hệ thống | Đã chốt · 03/12/2026 |
| X9 | Hướng dẫn tự nhiên | Người chơi học dần trong Chương 2, bắt đầu từ cảnh mở đầu (chuột trái, Q và thời gian chậm). Cách dạy các phần còn lại chưa thiết kế, tác giả và Lead làm cùng. Học ở kinh đô thuộc Chương 1 | Đã chốt · 04/12/2026 (sửa bản 03/12) |

Nhiệm vụ phụ đổi thời gian lấy năng lực hoặc thông tin. Một lần rẽ đường có thể cho công thức, vật phẩm, phép, kiến thức thú hoặc lịch tuần. Tác giả viết nội dung. Theo W31, phần sinh tồn làm trước là thu thịt và nấu. [Nhiệm vụ phụ](06-He-thong/Nhiem-vu-phu.md) · [Sinh tồn](06-He-thong/Sinh-ton-san-va-nau.md)
