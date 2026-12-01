# Giao việc cho agent thực thi

Người dùng làm việc với **Claude Code** (phiên Project Lead). Lead chia việc, giao cho agent thực thi chạy headless qua CLI, đọc báo cáo, kiểm tra bằng chứng và báo lại cho người dùng. Agent thực thi không giao việc tiếp cho agent khác.

| Agent | CLI | Provider / tài khoản | Ghi chú |
| --- | --- | --- | --- |
| Codex | `codex exec -p delegate` (v0.139) | Proxy **CLIProxyAPI** `127.0.0.1:8317`, provider `cliproxyapi`, giống Codex Desktop | Profile `~/.codex/delegate.config.toml` tắt plugin/app/MCP chỉ dùng trong Desktop |
| Antigravity | `agy -p` (v1.5.x) | Tài khoản Google đã đăng nhập trong `agy` | Quyền headless theo allow-rule, xem bên dưới |

Cả hai agent tự nạp `AGENTS.md` của repo. Claude Code nạp qua `CLAUDE.md`.

## Cách giao một việc

Lead viết brief rồi chạy:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File Tools\Agents\Invoke-AgentTask.ps1 -Agent codex -Name <ten-viec> -BriefFile <brief.md> -Access edit
```

| Tham số | Ý nghĩa |
| --- | --- |
| `-Agent` | `codex` hoặc `agy` |
| `-Name` | Tên ngắn, chữ/số/`.-_` |
| `-BriefFile` / `-Brief` | Nội dung nhiệm vụ (UTF-8) |
| `-Access` | `read` chỉ đọc · `edit` (mặc định) sửa trong thư mục làm việc · `full` không giới hạn |
| `-Resume <id>` | Tiếp tục session/conversation cũ (lấy `sessionId` trong `meta.json`) |
| `-WorkDir`, `-AddDir` | Thư mục làm việc (mặc định repo) và thư mục bổ sung |
| `-Model`, `-Effort`, `-TimeoutMinutes` | Ghi đè model, mức suy luận, thời gian tối đa (mặc định 90 phút) |

Mỗi lượt có thư mục `.agents/runs/<thời-điểm>-<agent>-<tên>/` (không đưa vào Git) gồm `brief.md`, `result.md` (báo cáo cuối của agent), `meta.json` (trạng thái, session id, thời gian) và log gốc. Script tự thêm [quy ước giao việc](../Tools/Agents/brief-footer.md) vào cuối brief: không commit/push, chỉ sửa trong phạm vi, không mở Unity khi chưa được phép, báo cáo theo năm mục.

Trạng thái trong `meta.json`: `ok`, `ok-with-denials` (agy bị từ chối một số lệnh, xem `deniedActions`), `quota` (hết hạn mức tài khoản), `failed`, `timeout`, `ok-no-report`.

## Brief tối thiểu

1. **Vai** (khi cần): Lead mô tả vai ngay trong brief, ví dụ "bạn làm Architect cho hệ inventory". Project không còn brief vai thường trực.
2. **Mục tiêu** và **tiêu chí nghiệm thu** kiểm tra được.
3. **Phạm vi ghi**: file/thư mục được sửa; những gì không được chạm.
4. **Đầu vào**: tài liệu, quyết định, đường dẫn liên quan.
5. **Kiểm tra cần chạy** (compile, test, script) hoặc lý do không chạy.

## Quyền

- **Codex**: `read` → sandbox `read-only`; `edit` → `workspace-write`; `full` → `danger-full-access` (mức Codex Desktop đang dùng). `approval_policy = "never"` nên lệnh vượt sandbox sẽ thất bại thay vì hỏi.
- **Antigravity**: `read` → allow-rule đọc và rule `deny write_file(<thư mục làm việc>)` (chặn công cụ ghi file; lệnh shell trong sandbox về lý thuyết vẫn ghi được, nên brief chỉ-đọc phải nói rõ không sửa file); không dùng `--mode plan` vì chế độ đó bắt xác nhận mọi lệnh và làm hỏng lượt headless. `edit` → thêm `write_file(<thư mục làm việc>)` và các lệnh trong [`agy-permissions.json`](../Tools/Agents/agy-permissions.json); cả hai chạy với `--sandbox`, nên lệnh ngoài danh sách vẫn chạy nhưng trong sandbox terminal của agy. `full` → `--dangerously-skip-permissions`, không sandbox.
- Ở chế độ headless, một hành động bị từ chối làm agy kết thúc lượt mà không có báo cáo (trạng thái `ok-with-denials`, `deniedActions` ghi loại hành động). Khi gặp, bổ sung rule vào file JSON rồi giao lại thay vì chuyển ngay sang `full`.

## Làm song song

Áp dụng mục *Multi-agent work* trong [`AGENTS.md`](../AGENTS.md). Hai agent chỉ ghi song song trên cùng checkout khi phạm vi file độc lập. Mỗi thời điểm chỉ một agent được chạy Unity trên project này. Việc cần cô lập chạy trong worktree riêng (`-WorkDir`), chấp nhận chi phí import lại `Library`.

## Proxy và hạn mức Codex

- `Tools/Agents/Start-CliProxy.ps1` tự khởi động CLIProxyAPI (`%LOCALAPPDATA%\CLIProxyAPI`, đổi bằng biến `CLIPROXY_HOME`) khi cổng 8317 đóng. Wrapper gọi script này trước mỗi lượt Codex.
- Proxy xoay vòng các tài khoản ChatGPT trong `auth/`. Khi mọi tài khoản hết hạn mức tuần, Codex trả `429 usage_limit_reached` và lượt chạy có trạng thái `quota`. Lead chuyển việc sang Antigravity hoặc chờ reset. Thêm tài khoản bằng `Add-Codex-Accounts.ps1` trong thư mục proxy.
- Key của proxy nằm trong `~/.codex/config.toml` và `config.yaml` của proxy, ngoài repo. Không chép key vào brief, log hay tài liệu.

## Session cũ

Các chat vai và chat Leader cũ trên Codex Desktop (26–28/11/2026) đã ngừng dùng vì ngữ cảnh lỗi thời; không resume chúng. Mỗi việc mới chạy session mới. `-Resume` chỉ dùng để giao tiếp vào session do chính Lead tạo trong `.agents/runs/`.
