# Project instructions for coding agents - Unity Open-world RPG

These instructions apply to every agent working in this repository: Claude Code (the lead session the user talks to), Codex and Antigravity (worker agents started by the lead). Claude Code loads this file through `CLAUDE.md`; Codex and Antigravity load it directly.

This project is an original, extensible open-world RPG built in Unity/C#. The desired scale and long-term evolution may be comparable to large live-service open-world RPGs. Do not assume that this project uses Genshin Impact's internal architecture, features, assets, gameplay or production pipeline. Inspect this repository and the user's explicit requirements first.

Read `.agents/RPG_ENGINEERING_RULES.md` before writing or refactoring gameplay code. Its rules apply to every code-related task in this repository.

## Project facts

- Engine: Unity **6000.6.9f1**, URP **17.6.0**. Verify other package versions in `Packages/manifest.json`.
- Visual direction (author decision of 01/12/2026, replacing the earlier "anime stylized" direction): **realistic PBR** models, materials and textures, lit with **bright, vivid, clear lighting** (colourful skies and shadows, never murky). VFX stay readable gameplay signals on top of that look.
- The author's creative decisions (world, mission, map plan, visual targets) live in [`Docs/HeoDaDen/CreativeDirection/README.md`](Docs/HeoDaDen/CreativeDirection/README.md). The latest dated decision wins; proposals stay proposals until the author confirms them.
- The user sets the current milestone and scope. Do not infer a milestone from old documents or from examples.

## Glossary

| Name | Meaning |
| --- | --- |
| **MochiGrove** | The Unity codebase: project folders, assemblies and C# namespaces (`MochiGrove.*`). |
| **HeoDaDen** | The game and its world (IP, lore, regions). |
| **The Blue** | The Titan creature and the mission built around it. |
| **Đảo v004 / v005** | The island map, named by terrain revision (`Assets/MochiGrove/World/...`). Do not call the island "TheBlue". |

## Gameplay from the character's perspective

Áp dụng trước khi thiết kế, code hoặc viết ca kiểm cho một tương tác:

Trước khi thiết kế hoặc code một tương tác, đặt mình vào vai nhân vật ở đúng tình huống trong thế giới. Xác định nhân vật biết gì, muốn làm gì, có công cụ nào và sẽ thử cách nào. Từ đó mô tả lựa chọn thực tế của người chơi và cách họ nhận ra hậu quả.

Chuyển lựa chọn và hậu quả thành quy luật thuộc đúng hệ thống. Ví dụ, Tuxedo tạo lửa ở chỗ phù hợp thì nguồn nhiệt đó vừa sưởi người vừa làm chín thức ăn đặt gần. Lính có thể phản ứng với ánh lửa hoặc khói. Với trường hợp như vậy, vị trí là quyết định của người chơi và luật thế giới xác định kết quả. Các điểm đặt sẵn trong ca kiểm phục vụ việc dựng lại tình huống. Quyền tương tác trong bản chơi đến từ luật thế giới.

Khi tài liệu cho phép nhiều cách giải, người kiểm thử cần tự chọn vài cách đại diện khi chơi tay rồi kiểm hậu quả. Ghi rõ những gì đã thử bằng tay và những gì đã xác minh bằng replay hoặc ca kiểm tự động. Khi có điểm mơ hồ ảnh hưởng đến trải nghiệm hoặc lore, ghi rõ giả định để Lead chốt.

## Multi-agent work

- The user works only with the **Claude Code lead session**. The lead splits work, delegates it to Codex or Antigravity with `Tools/Agents/Invoke-AgentTask.ps1`, verifies results and reports to the user. See [`.agents/DELEGATION.md`](.agents/DELEGATION.md).
- There are no standing role chats or role briefs. When a task needs a role (for example architect, environment artist, QA), the lead defines it inside that task's brief.
- A worker agent does exactly the delegated task, stays inside the brief's write scope, does not delegate further, and ends with the report format the brief requests. Decisions that belong to the user go back to the lead.
- **Before editing**, check `git status` and the current changes. Two agents write in the same checkout in parallel only when their file sets are truly independent and they do not write the same plan files (`.agents/plans/`). Only one agent runs the Unity Editor or Unity batchmode on this project at a time. Shared scenes/prefabs/contracts have one named integrator per task; others deliver separate prefabs or preview scenes.
- Never commit, push, switch branches or rewrite history unless the user asks the lead to.

## Existing third-party skills (do not fabricate any)

When installed, the primary entry skills are:
- `$improve-codebase-architecture` (Matt Pocock): explicitly invoked, **read-only architecture survey**. It does not implement refactors.
- `$arch-audit` (ilezhnin): module-architecture audit and dependency-ordered refactor backlog; planning only.
- `$crossworking` (ilezhnin): implementation -> behavior-preserving simplification -> validation -> review, subject to its prerequisites and safety gates.

Supporting original upstream skills such as `$planning`, `$simplify-change`, `$unity-implement`, `$unity-validate`, `$unity-review`, and related dependencies are installed by `INSTALL_SKILLS.cmd`; only use them when their `SKILL.md` actually exists. Follow each skill's genuine instructions and dependencies; do not claim a skill was executed if it was not loaded.

If `.agents/skills/` is absent or the required skills are missing, do not invent their content or pretend they work. Ask the user to run `INSTALL_SKILLS.cmd` once (requires internet), or offer to proceed using the project rules without Skills.

## Default engineering behavior

1. Discover the existing project layout, Unity version, assembly definitions, scenes/prefabs, serialised data, tests, and architectural decisions before proposing a design. Do not assume any system exists merely because the game is an RPG.
2. For each feature, identify the owning subsystem, its contract, configuration/data, dependencies, lifecycle (creation/loading/unloading/saving), and extension requirements. For future expansions, consider plausible changes **within the user's stated scope**, without inventing features.
3. Identify code/data hardcoding that blocks reasonable extension: e.g., item/enemy IDs, stats, scene paths, world coordinates, quest definitions, dialogue, spawn settings, or asset references hardcoded across systems. Prefer the repository's actual configuration/authoring pipeline; choose ScriptableObjects, serialized assets, tables, or other mechanisms only when they fit that project.
4. Preserve bounded ownership and explicit interaction seams for world streaming/regions, actors/abilities, AI, combat, interaction, inventory, quests, save state, UI, content pipelines, and runtime performance **where these subsystems exist**. No speculative implementation of nonexistent subsystems.
5. Before closing a task, inspect the concrete change for extension friction, duplicated rule ownership, coupling, and serialization/scene/prefab issues. If a bounded refactor is needed to implement the task safely, refactor with behavior-preserving checks and report it. For high-risk, cross-system or schema-changing refactors, produce an impact/migration plan and request approval before touching unrelated areas.
6. Do not treat lower code complexity or fewer modules as a project objective. Good architecture may demand substantial complexity, APIs, tools, tests and migration work. Judge architecture by responsibility ownership, future change locality, extensibility, compatibility, correctness and measurable runtime constraints.
7. Do not silently create scene/prefab/meta/asmdef breaks, delete assets, change gameplay balancing or mutate save formats. Back up/plan migrations for serialized and persistent data changes.
8. Validate honestly: identify Unity Editor availability and its version; run relevant compile / EditMode / PlayMode tests when possible, and distinguish verified results from tests that could not run. Avoid promising frame rates or memory budgets without profiling data.
9. Do not modify unrelated user work or auto-commit/push. Follow source-control and sandbox safety controls from the invoked upstream skills.
10. **Continuous workspace cleanup (mandatory, not just at handoff):** Keep the repository tidy throughout the task. Track temporary files and directories created by the agent (scratch scripts, one-off test assets, debug output, screenshots, exports, intermediate reports, generated demos and obsolete backups). As soon as a temporary artifact is no longer needed for the **current** step, remove it or move required evidence into the designated project location; perform cleanup at each logical milestone, even while the task is still in progress and has not been handed off. Never defer all cleanup to the final response. Do not litter the repository root or `Assets/` with scratch files. Prefer the OS temp directory or an agreed scratch location outside the project for genuinely temporary work.
11. **Safe deletion and retention:** Delete only artifacts the agent can positively identify as created by this task and no longer required. Never mass-delete with `git clean`, `git reset`, broad wildcards, or indiscriminate folder cleanup. Never delete or silently rewrite pre-existing user files, assets, `.meta` files, scenes, prefabs, project settings, save data, third-party files, or generated Unity caches used by the current workflow. Preserve required plans, test evidence, review packets, source-control state, and other upstream Skill artifacts for as long as the workflow actually needs them. If ownership or retention is uncertain, leave the file intact and report it; ask before deleting user-owned or ambiguous content. For any kept temporary artifact, say why it is still needed and where it lives.
12. After each implementation, report: affected modules, new extension points, intentional hardcoding, refactors done/deferred with reasons, asset/serialization risks, test evidence, remaining architecture debt, and whether temporary artifacts created by the task have been cleaned or intentionally retained.

For a request to **survey the project architecture**, begin with `$improve-codebase-architecture` or `$arch-audit` as explicitly requested. For a request to **implement a feature**, plan its boundaries, then use `$crossworking` if its dependencies, git workspace gates and validator prerequisites can be satisfied. If they cannot, explain the blocker and use a safe single-agent edit/test/review process without claiming the upstream workflow ran. A headless worker agent runs such skills only inside its own session (its own subagents, if the skill uses them) and never hands work to Codex, Antigravity or another CLI agent; cross-agent delegation belongs to the lead.

## Assets and Blender

- Before searching for, downloading, or importing external assets, read `.agents/ASSET_MCP.md`.
- **Search sources side by side; none has priority.** Compare the project's own staged library (`SourceArt/Vendor/`), Patch, Sketchfab, BlendSwap, Poly Haven, AmbientCG, Fab/Quixel Megascans and the Unity Asset Store on fit, license, quality and Unity/URP compatibility. Patch is one provider among these, not the first stop.
- **Blender runs locally** for every task in this project. Use Patch cloud Blender only when the user asks for it in that task.
- Keep API tokens outside the repository. Preserve author, source URL, license, and file hashes with admitted content. Sketchfab MCP 1.0.10 omits license information in its responses, so fetch the original Sketchfab model metadata before choosing or downloading an asset. Downloadable does not mean suitable for this game.
