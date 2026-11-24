# Handoff · NPC Reaction Lab

**Architect → Project Lead và QA.** Mở **MochiGrove → NPC → Open Reaction Lab** trong Unity 6000.6.9f1, nhấn Play. Vàng là thường dân, xanh lá là trinh sát. Hình đỏ và xanh dương là mục tiêu thử kích thước. Màn hình hiện dữ kiện của từng NPC và các thông báo có thời điểm.

| Thao tác | Kết quả mong đợi |
| --- | --- |
| **R → 1** | Bỏ vách, bật mục tiêu nhỏ. Hai NPC bắt đầu thấy, nhưng chỉ xác nhận sau khoảng 0,5 giây nhìn liên tục. Dân cảnh báo rồi lùi, trinh sát dừng theo dõi và báo nội bộ. |
| **R → 2** | Vách 1,9 m che các điểm mẫu của mục tiêu nhỏ. Không phát xác nhận hay báo động. |
| **R → 3** | Cùng vách 1,9 m, mục tiêu cao 5,8 m lộ điểm mẫu phía trên. Hai NPC có thể xác nhận khi hướng nhìn phù hợp. |
| **R → 4 → N** | Vách 7 m che mục tiêu cao. Dấu hiệu vàng là vị trí ước lượng. Dân lùi, trinh sát điều tra. Không có danh tính hoặc báo xác nhận. Dấu hiệu hết sau 3 giây hoặc sau khi trinh sát đi tới vùng kiểm tra. |
| **1 → đợi xác nhận → H** | Ẩn mục tiêu. NPC giữ điểm cuối thực sự nhìn thấy khoảng 5 giây. Nhấn 1 để xuất hiện lại. Cần nhìn đủ thời gian để xác nhận lại, mốc chứng kiến đầu tiên được giữ tới lúc R. |

Trinh sát đi giữa hai waypoint, nên một lần xoay đi có thể làm thời điểm xác nhận khác với dân. Nhấn R trước mỗi lần đối chứng để về vị trí ban đầu, xóa tin báo, dấu vết, bộ nhớ và đồng hồ. Scene có trigger bàn phím trong module Demo. Runtime NPC nhận mục tiêu và dấu hiệu qua API nên nguồn kích thích game thật có thể nối sau.

## Authoring và contract

- Hai ScriptableObject **Civilian** và **Scout** trong `Assets/MochiGrove/NpcReaction/Content` giữ tầm nhìn, FOV, thời gian nhận diện, TTL dấu hiệu, TTL điểm nhìn cuối, nhịp scan và thứ tự rule. Mỗi rule là một **Sequence** gồm các điều kiện và một action. **Selector** quyết định lại từ trên xuống mỗi lần scan. Nhánh cuối phải là **Always**. Không cần đổi code để thêm NPC với cấu hình hiện có.
- Thêm **NpcReactionAgent**, gán Profile, Eyes (child nhìn theo trục +Z), Watched Target, Blocker Mask và waypoint Patrol hoặc Refuge nếu cần. **ReactionTarget** giữ identity ổn định và các child sample points. Tách collider của observer/target khỏi Blocker Mask. Scene lab dùng Default cho tường và Ignore Raycast cho actor.
- Mỗi agent sở hữu bộ nhớ và cây của mình. **Hear(clue, at)** nhận điểm dấu vết hoặc âm thanh ước lượng, bán kính và thời điểm trên đồng hồ host. Kiểu dữ liệu không có identity hay tham chiếu mục tiêu. **Watch(target)** chỉ đặt đối tượng cần dò. Chỉ mắt nhìn thấy sample trong tầm và FOV mới cập nhật điểm nhìn cuối. Mất tầm nhìn xóa xác nhận hiện hành và dừng cập nhật tọa độ.
- **Notice** phát trên Unity thread sau khi đủ dwell hoặc khi hành động báo của cây chạy. Payload có observer, loại tin, identity đã xác nhận, điểm nhìn thật, thời gian phát và mốc chứng kiến đầu. Tin cảnh báo công khai hoặc nội bộ phát một lần cho mỗi observer/identity trong một phiên. Quan sát xác nhận có thể phát lại khi tái nhận diện. Consumer đăng ký theo vòng đời và gỡ đăng ký khi tháo binding.
- **Tick(now, delta)** nhận thời điểm tuyệt đối từ cùng clock mô phỏng. Chế độ Automatic dùng `Time.timeAsDouble`. Lab giữ một clock chung và cấp cùng timestamp cho cả hai NPC. Disable cắt dwell, còn TTL vẫn tính theo clock khi enable lại. **ResetSession()** xóa bộ nhớ và trả agent về pose đầu phiên. Nếu host bắt đầu phiên mới từ 0, reset toàn bộ observers cùng clock.

Greybox dùng CharacterController và waypoint phẳng để thử phản ứng. Chưa xác minh pathfinding, tầm nhìn trên đảo streaming hoặc cảnh nhiệm vụ. Nội dung MVP này nằm trong module mới, dùng bộ điều khiển demo riêng.
