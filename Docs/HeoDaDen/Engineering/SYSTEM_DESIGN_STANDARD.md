# System Design Standard (mandatory for every system design and implementation brief)

This standard applies to every agent that designs or builds a gameplay system in this repository. A design or implementation that skips a required section is **incomplete** and will be sent back. Read `AGENTS.md` and `.agents/RPG_ENGINEERING_RULES.md` first; this file adds precision, it does not replace them.

## 0. Vocabulary (use these words exactly)

| Term | Meaning in this project |
|---|---|
| **System** | A bounded owner of one gameplay concern (state + rules + contracts). It owns its data and is the only writer of that state. |
| **Contract** | A C# interface or immutable data type another system depends on. Contracts live in a `Contracts/` folder and change only through a reviewed contract change. |
| **Definition** | Authored, read-only data (ScriptableObject or table) describing *kinds* of things (an attack, an item, a recipe, a species). Identified by a stable string **Id**. |
| **Instance state** | Mutable runtime state of one thing, owned by one system, keyed by a stable **InstanceId**, serialisable. |
| **Rule** | A pure function or small service that decides an outcome from definitions + state + context. Rules hold no Unity scene references. |
| **Adapter / Integration** | The thin layer that binds a system to Unity (MonoBehaviours, scenes, prefabs, input, animation, physics). Lives in an `Integration` assembly. |
| **Event / Fact** | An immutable record a system publishes after it commits a change (e.g. `HitResolved`, `ItemCrafted`). Other systems react to facts; they never reach into another system's state. |
| **Agent** | Any embodied actor (player, Tabby, soldier, civilian, horse, wildlife, The Blue). Systems must work for any agent unless the design states why not. |
| **Trace** | Evidence left in the world (sound, light, smoke, tracks, blood, bodies) that perception can sense. Any system whose actions are noticeable must emit traces through the Information system. |
| **Detail level** | Near / far / unloaded simulation fidelity managed by the agent scheduler. |
| **Seam** | A named point where the integrator connects systems. |

## 1. Required sections of a system design document

1. **Gameplay purpose (character perspective).** Which decisions does the player make with this system, which consequences do they observe, which other agents care. Cite the author's wishes (`W#` in `.agents/plans/game-completion/tactical-design-notes.md`, decisions in the GDD `Docs/HeoDaDen/GDD/` (index `00-Muc-luc.md`, log `12-Nhat-ky-quyet-dinh.md`)). State non-goals and anti-goals.
2. **Domain model.** Entities, definitions, instance state, invariants (what must always be true), identity (Id/InstanceId rules), units (metres, seconds, °C, kg). A diagram (mermaid) of the model.
3. **Rules.** Each rule as inputs → output, with formulas or decision tables. No hidden special cases ("if player then…") — differences come from data (definitions, body plan, archetype, temperament).
4. **Contracts.** Exact C# signatures for interfaces, data types and facts this system **provides** and **consumes**. Who is the single writer of each piece of state.
5. **Authoring.** Which definitions designers create, their fields with ranges and defaults, validation rules (editor validators / tests), and how a new kind is added without code (prove it with **three concrete future examples** within the author's scope).
6. **Lifecycle.** Creation, loading, streaming/unloading, detail levels (near/far/unloaded), fast-forward after rest/death, destruction.
7. **Persistence.** What is saved, schema/version, migration from the current save version, behaviour for missing definitions.
8. **Integration seams.** Animation, input (rebindable via InputActionAsset), physics, UI/HUD (original look), audio cues, VFX phenomena, traces → Information, inventory, body plan/equipment, agents/appraisal, mission flow. Name each seam and its owner.
9. **Performance budget.** Target counts and ms per frame; allocation policy; what runs at far/unloaded detail.
10. **Migration from current code.** Which existing classes are replaced, kept as adapters or deleted; step order that keeps the sandbox playable; parity tests.
11. **Test plan.** EditMode tests for rules/contracts; PlayMode scenarios written from the character's perspective (what the player does → what the world shows). Every rule in §3 has at least one test.
12. **Open questions for the author** (only real decisions; creative content — names, dialogue, story, looks — belongs to the author).

## 1b. The design must convince the Lead

The designing agent owns the design, but the Lead (Claude, the author's technical representative) approves it. A design is accepted only when it **persuades** with evidence:
- at least two real alternatives with trade-offs, and why the chosen one serves the gameplay intent best;
- worked examples: walk through 2–3 concrete play situations (what the player does → which rules fire → what the world shows);
- proof of extension: the three future kinds from §1.5 added as data only;
- risks and what would make the design wrong.
The Lead may send the design back with questions; the agent revises the same document.

## 1c. Gameplay context every brief provides

Each design brief links: the author's wishes (`tactical-design-notes.md`, `GAMEPLAY_DECISIONS.md`), canon (`WORLD_AND_MISSION.md`, the lore vault `Docs/HeoDaDen/CreativeDirection/sources/HeoDaDen/`), the tactical model (information and timing puzzle: who knows what, when; traces; free NPCs), the systems it touches, and the playable milestone it serves (`Docs/HeoDaDen/PROGRESS.md`). Read them before designing.

## 2. Implementation rules

- Assemblies: `<Module>.Runtime` (definitions, state, rules, contracts; no scene references), `<Module>.Integration` (Unity binding), `<Module>.Tests.EditMode`, PlayMode scenarios in the mission test assembly. No dependency from Runtime to TitanMission.
- Single writer per state; others read through contracts or react to facts. No `FindObjectOfType`, no static mutable singletons for gameplay state, no string-typed lookups outside definition Ids.
- No hard-coded kinds (item ids, attack names, species, recipes, thresholds) in code — definitions and tuning assets only. Placeholder data is allowed and must be marked `TODO(author)` when it is creative or a balance decision.
- All in-game text through `GameStrings` (`Assets/MochiGrove/Gameplay/Content/Localization/en.json`).
- Deterministic rules (seeded randomness through an injected source) so scenarios replay.
- Parallel workers without Unity compile with `powershell -NoProfile -ExecutionPolicy Bypass -File Tools/Agents/Check-UnityCompile.ps1 -Assembly …`; only the named integrator runs Unity, one Unity on the checkout at a time (check `Temp/UnityLockfile` and `Unity.exe`).
- Before closing: compile clean, all EditMode + PlayMode tests pass (totals from XML), no new warnings in touched code, temporary files removed, report in the requested format.

## 3. Review checklist (the Lead rejects work that fails any line)

- [ ] Gameplay purpose stated from the character's perspective and traced to author wishes.
- [ ] Every state has exactly one writer; contracts compile; facts are immutable.
- [ ] Adding a new kind needs data only (three examples shown).
- [ ] Works for any agent, or the exception is justified.
- [ ] Emits traces where actions are noticeable; consumes perception through contracts.
- [ ] Save/load and detail levels covered; migration keeps old saves loading.
- [ ] Performance budget stated and measured in a scenario.
- [ ] Tests cover every rule; scenarios read like play.
