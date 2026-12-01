# RPG engineering contract for coding agents

Scope: enduring engineering rules for a Unity C# project aiming at a large, evolving RPG world. These rules are not a game design document and do not prescribe Genshin Impact's internal architecture. Never infer actual project architecture from a genre comparison.

## System ownership and scale

- Inspect and document who owns each relevant mutable state; avoid multiple implicit mutation paths.
- State public contracts at subsystem boundaries and reject cyclic runtime dependencies. Prefer compile-enforced references (asmdefs) when appropriate to the existing layout; never create asmdefs indiscriminately.
- Aim for adding new data/content variants through authored assets or localized modules instead of changing unrelated controller code and large switch trees.
- Separation of gameplay rules, data, Unity integration, content authoring, presentation, and persistence must reflect the real codebase; do not invent empty layers just to meet a pattern.
- Prefer stable IDs for persistent/content objects where appropriate; consider versioning, migrations, missing assets and save compatibility before changing content contracts.
- Runtime code should respect world/region loading and unloading, AI/actor lifecycle, object pools when justified by measurement, and safe cancellation/cleanup of async operations.
- Profile before optimising. Evaluate update-loop cost, memory/GC pressure, culling, navmesh/pathfinding, streaming and cross-platform constraints as applicable. Do not claim that the game actually uses an online server or any specific render pipeline without evidence.

## Each feature's architectural review

For gameplay work, start with the character's choices in the situation and the world's response to those choices. Apply the shared gameplay design rule in `AGENTS.md` (section "Gameplay from the character's perspective") before turning a scenario into code or acceptance tests.

Ask internally, then show concise answers when the task is nontrivial:
1. What existing subsystem owns this behavior? What files/assets change?
2. What types/data are likely to vary with future content? What contracts must stay stable?
3. Does a new content variant require modifying unrelated modules? If yes, why, and what seam would avoid it?
4. Are constants legitimate invariants, local defaults, or harmful hardcodes? Explain meaningful exceptions.
5. What dependencies, initialization order, scene/prefab bindings and save data are affected?
6. How does the behavior change across loads, unloads, death, respawn, scene switches, save/load and test contexts, where applicable?
7. Can existing tests lock behavior before a refactor? What Editor/PlayMode checks can be run?

## Refactoring triggers

- Real extension friction: adding a valid variant requires changing many unrelated callers or duplicated conditions.
- A type or asset owns multiple unrelated reasons to change; a module leaks concrete implementation types across the intended boundary.
- Incorrect lifetime/state ownership, cross-scene assumptions, serialized references or asset IDs that are fragile under content growth.
- Changes repeatedly break behavior in adjacent systems or cannot be tested through a stable contract.
- Cyclic dependencies or configuration scattered across unrelated scenes/scripts.

Treat these as evidence to inspect, not as automatic justification for a large rewrite. Refactor within the feature's tested scope when warranted. For broad migration, present impact, compatibility, phased rollout, verification and rollback options.

## Protect existing project choices

- Do not rebuild all gameplay systems or generate unnecessary scaffolding just because this contract names domains such as combat, AI, quests and world streaming.
- Do not rewrite third-party packages or vendor files unless the user expressly requests it.
- Respect existing C# namespace conventions, asmdefs, Unity package versions and .meta files.
- If a referenced third-party Skill calls for a step unavailable in the current harness (subagents, worktrees, MCP, OS temp HTML viewer), report the limitation and perform only supported steps. Never spoof reviews or tests.
