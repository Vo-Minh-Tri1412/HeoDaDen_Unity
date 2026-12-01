---
name: delegate
description: Giao một nhiệm vụ trong project này cho Codex CLI hoặc Antigravity CLI (agy) chạy headless, rồi đọc và kiểm tra báo cáo. Dùng khi người dùng bảo "giao cho Codex/Antigravity", "nhờ agent khác", "chia việc", hoặc khi Lead quyết định chia việc song song.
---

# Giao việc cho Codex / Antigravity

Bạn là Project Lead. Quy trình đầy đủ và bảng quyền nằm ở `.agents/DELEGATION.md`; đọc khi cần chi tiết.

## Các bước

1. **Chọn agent.**
   - Codex (`codex`): việc Unity/C# nhiều bước, refactor, test; mạnh về sửa code dài. Có thể hết hạn mức (`quota`).
   - Antigravity (`agy`): rà soát, nghiên cứu repo, tài liệu, script phụ, việc song song khi Codex hết hạn mức.
   - Việc nhỏ (vài lệnh, một chỗ sửa) thì tự làm, không giao.
2. **Kiểm tra xung đột** trước khi giao việc ghi: `git status --short` và các run đang chạy (`.agents/runs/*/meta.json` chưa có `finished`). Không giao hai việc ghi cùng file; chỉ một agent chạy Unity tại một thời điểm.
3. **Viết brief** vào file UTF-8 trong scratchpad: vai nếu cần (tự mô tả trong brief, không có brief vai sẵn), mục tiêu, tiêu chí nghiệm thu, phạm vi ghi, đầu vào, kiểm tra cần chạy. Viết đủ để agent không cần ngữ cảnh hội thoại này.
4. **Chạy nền** (Bash, `run_in_background: true`):

   ```bash
   powershell -NoProfile -ExecutionPolicy Bypass -File Tools/Agents/Invoke-AgentTask.ps1 -Agent <codex|agy> -Name <ten> -BriefFile "<path>" -Access <read|edit|full>
   ```

   Thêm `-Resume <sessionId>` (lấy từ `meta.json` của run trước) để giao tiếp vào cùng session. Không resume các chat vai/Leader cũ trên Codex Desktop. Không poll; chờ thông báo hoàn tất.
5. **Đọc kết quả**: dòng `STATUS=` và `result.md`. Với `quota` → chuyển sang agent kia hoặc báo người dùng thời điểm reset. Với `ok-with-denials` → xem `deniedActions`, cân nhắc bổ sung `Tools/Agents/agy-permissions.json` hoặc giao lại.
6. **Kiểm chứng trước khi báo**: xem `git diff` của các file agent báo đã sửa, chạy lại kiểm tra quan trọng khi có thể. Báo cáo của agent là lời khai, không phải bằng chứng.
7. **Báo người dùng** bằng tiếng Việt: agent nào làm gì, kết quả đã kiểm, phần chưa xác minh, quyết định cần người dùng.

## Không làm

- Không cho agent commit/push; Lead tổng hợp và chỉ commit khi người dùng yêu cầu.
- Không đưa key/token vào brief.
- Không dùng `-Access full` khi `edit` đủ; với `full` phải nêu lý do trong brief.
