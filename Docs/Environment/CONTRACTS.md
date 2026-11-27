# Environmental runtime contracts

Status: implementation in progress. Gate receipts, rather than this document, identify verified paths. Approved defaults: moving aura, direct occlusion, suspended unloaded state in RAM, separate training/world reset.

## State and units

`ThermalWorld` owns state for one world instance; materials/profiles contain configuration only. No engine time, scene handles, mana, health or rendering authority exists in the thermal core. Temperature is Celsius, volume m³, energy J, power density W/m³, capacity J/(m³.K), conductivity W/(m.K), contact conductance W/K. Material values in validation assets are calibration data, not canonical worldbuilding.

`ThermalMixture` is immutable and retains all positive material fractions. It combines volumetric enthalpy curves in local thermal equilibrium. Sensible capacities can differ on either side of an optional transition; latent energy changes liquid fraction at the transition temperature. Reported liquid fraction describes the transition-capable fractions, not the fraction of the whole object that can flow. No flow, combustion or matter-control model is implied.

Material signature includes ID, revision, coefficients and normalized weights. Rebinding incompatible material/volume fails and retains cached state. Do not mutate shared assets to author per-object heat. Profile edits apply to a new binding/world or explicitly approved reset/migration.

Local terrain physical overrides are immutable world-XZ rectangles captured from the mapping asset. Their half-open bounds select simulation sample centres; overlapping regions are rejected. They replace the physical mixture of the selected samples without changing visual TerrainLayer weights. Runtime bound Terrain edits invalidate the host rather than silently reusing cached physics. Reset World resets energy, not geometry/configuration.

## World and region lifecycle

Create a world with `ThermalSimulationSettings.Default` or a validated profile snapshot and the host's initial tick. `default(ThermalSimulationSettings)` is invalid. Attach a region before active participation. Register nodes with stable keys, region, immutable material, volume and baseline temperature. Surface/air keys use integer sample coordinates in their world instance; body keys use authored instance/spawn GUIDs, never prefab GUID alone, hierarchy names or Unity entity IDs.

Region detach flushes accepted energy and suspends nodes without advancing elapsed simulation. Cached state and destroyed tombstones remain owned by the world. Reattach does not apply absent time. Moving dynamic state changes simulation region but never transfers the Unity GameObject's scene ownership. The host remains responsible for dynamic objects.

Training reset closes its source leases and actor bindings, preserving world heat. Reset World requires host ownership, invalidates sources/generations and restores baseline state. GameObject recreation for destroyed gameplay objects belongs to their owner, not the thermal solver. Reset validates restored capacity before modifying state.

## Source transactions and timing

Reserve a `SourceIdentity` (owner GUID + positive execution), obtaining a world-owned source lease. Deposits carry a strictly increasing source command sequence. Duplicate/stale commands are rejected. Suspended submissions consume their sequence without recording deferred energy, so they cannot become reload catch-up.

Closing a source is idempotent and stops new deposits immediately. Accepted deposits remain world-owned. End-of-host-tick `Step` or explicit `Flush` commits closing sources together; it does not undo energy already transferred. The host must flush before lifecycle completion. No source slot is reused while its accepted deposits remain uncommitted.

The host supplies monotonically increasing 60Hz gameplay ticks. Solver cadence defaults to every six ticks; closing/lifecycle flush can commit received energy earlier without advancing conduction. Pausing means no ticks; slow motion comes from the existing host clock. All missing ticks are processed, not discarded according to render-frame partition.

## Solve and outcomes

Validate contact stability before committing pending energy. Source reduction is ordered by stable source identity; nodes and contacts are ordered by stable keys. Simultaneous source energy is gathered before reactions. Conservative contact flux uses Jacobi snapshots and stable bounded substeps. Invalid stiffness is rejected with state retained, never repaired by arbitrary coefficient clamping.

Absolute zero is a declared physical floor; unabsorbed external energy is accounted separately, not silently lost. Changed snapshots are published after the full state commit. Reset/dispose invalidates old notification generations. Callbacks must not open/deposit new sources reentrantly; queue those inputs for the following host step.

## Integration policy

Projectile observers must report every collision-shortened path subsegment and its time fraction. Preview/prewarm cannot deposit energy. Environment source reservation must succeed before the existing ability budget commits. Impact damage continues through the existing receiver/resolver pipeline. Geometry/material coverage failure is explicit; missing VFX is never a reason to exclude matter.

WorldStreamer owns all Addressables handles. Environment adapters only borrow ready cells and receive invalidation before unload. Their failures cannot prevent streaming resource cleanup. Thermal state is independent of mana/control state and does not make lore decisions when material changes phase.
