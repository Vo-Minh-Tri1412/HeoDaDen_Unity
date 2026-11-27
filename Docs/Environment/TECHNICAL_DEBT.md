# Environmental verification limits and debt

Status: implementation/validation in progress. Do not label this entire system production-ready. Evidence is outside runtime under D:/Starter Game/EnvironmentEvidence/20261116T225527Z.

## Verified development gates

- Baseline8517cad: exact Editor6000.6.9f1,45/45 EditMode,15/15 PlayMode,Windows build and20 native Player training cycles.
- Thermal core27/27 current analytic/lifecycle/spatial tests; all-system development regression72/72 EditMode and31/31 PlayMode after scene integration, before subsequent performance/harness changes. Rerun against final candidate.
- Authored-scene3/3 after fixing native presenter allocation timing and reloading definition reference after scene copy. Native movement/drawn influence affects dummy/air/ground, device cooling changes water phase,20trainingcycles preserve body/source/handle balance.
- Pure core Editor load16,384nodes,8sources,32,640contacts,1200measured steps: initialP95=6.6211ms, optimized0.4285ms,0B loop allocation. These are NOT full integration or normal Windows Player numbers.

## Gates still required

- Full geometry/integration performance envelope, normal windowed profiling, Windows environment scenario with20session and20streaming cycles, final isolated candidate validation and manual GUI/Odin inspection.
- Mechanically read-only independent reviewer unavailable: Codex CLI model/account rejection occurred before reviewer execution. Single writer review is not independent review; never mark this gate passed without new evidence.
- Full performance target2msP95/steady0GC/working64MiB/cache128MiB is a target, not implied by the pure-core benchmark.
- Development contact-cache diagnostic:512 bodies,17,664 samples,132 manual ticks (12 warm-up): source submission P95=4.6898ms and host P95=10.2017ms, reduced from608.0419ms host P95 before contact caching. This Editor diagnostic is not a passed performance gate; the later host-scoped geometry optimization requires a fresh Player measurement.
- Windows diagnostics5 and6 completed actual input/phase/terrain/air checks,20 training cycles,20 streaming cycles and1,200 measured windowed frames with512 bodies/17,664 samples/8 sources. Diagnostic5 Environment P95=3.8463ms; diagnostic6=7.1389ms with per-stage markers and0B Environment allocation after warm-up. Both failed the2ms target; contact refresh had an observed692.8253ms maximum in diagnostic6. Incremental contact work and geometry snapshot caching were introduced afterwards and must be measured again. Uncapped diagnostic frame loops do not substitute for30/60/120FPS tests.
- Later development suites:74/74 EditMode and37/37 PlayMode, plus1/1 runtime Terrain-invalidation regression. These are diagnostic source-checkout results, not isolated final-candidate certification.

## Modeling limits

- Lumped body temperature/local mixture equilibrium; no internal conduction gradient unless authored as multiple bodies. Surface tiles approximate a thin horizontal heightfield layer; steep surfaces/subgrid openings require further accuracy validation.
- Air free volume uses64 occupancy samples per voxel and an ambient reservoir for displacement. No CFD, advection, pressure, fluid movement, realistic thermal radiation or chemistry.
- Whole-island physical mapping is not canonical. TestTerrain mapping intentionally maps biome labels to calibration ground. Ocean/river matter volumes are not authored; do not infer their chemistry from render labels or sea level.
- Runtime height/alpha/holes callbacks now stop the host and retain state. Startup Terrain holes and subgrid cavities still need explicit compatibility validation; cached physics does not support live topology migration. Live collider reshaping is rejected. Body movement/disable/reactivation and observer cleanup faults have focused regressions.
- Persistent dynamic prop promotion/actor streaming, save serialization/migration and absent-region approximation are deferred. Runtime host owns dynamic GameObjects; Environment does not move them across Unity scenes or take streaming handles.
- Mana/control state and injury/burn/freeze balancing remain outside core. Fixture damage policy is disabled by default; water phase display does not create a complete ice-platform traversal system.

## Engineering follow-ups

Review source prewarm capacity transactions and diagnostic saturation recovery; no changed state may be silently evicted. Observer plugin exceptions must not prevent owned cleanup. Keep stable cache signatures and stale-generation tests when changing source/scene lifecycle.

Existing Unity6.6 obsolete API warnings in prior Training diagnostics/vendor packages are not a zero-warning certification. An Editor process stopped during development with transport/license traces; restarted successfully, cause unproven. Preserve logs rather than attributing it to gameplay.

Source/license provenance from existing assets is unchanged; no new downloaded art/audio/VFX is needed for this milestone. Build outputs, captures, reports and one-off scripts stay outside Assets/repo. Candidate/checkpoint evidence is intentionally retained for reproducibility; only task-owned obsolete scratch may be removed.

API references verified against Unity6.6: [Terrain texture-change callback](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/TerrainCallbacks.TextureChangedCallback.html), [TerrainData.IsHole](https://docs.unity.com/en-us/engine/6000.6/script-reference/unityengine/terraindata/ishole). Native compile and real Terrain callback tests are the evidence for the implemented guard.
