# Environmental interaction foundation

The source is split by authority, not by spell or element pair. `Environment.Runtime` owns SI thermal state, immutable material curves, sources and region generations. `Environment.Integration` adapts real Unity geometry, existing projectile execution and streamed cells. Training is the composition root. `Environment.Editor` authors native assets and Odin tools. Calibration scenes/prefabs are replaceable content.

```mermaid
flowchart TD
  Training[Training host / composition] --> Integration[Environment.Integration]
  Training --> Gameplay[Gameplay.Runtime]
  Training --> World[World.Runtime]
  Integration --> Core[Environment.Runtime]
  Integration --> Gameplay
  Integration --> World
  Editor[Environment.Editor / Odin] --> Core
  Editor --> Integration
  Gameplay -. neutral projectile observer .-> Observer[IProjectileObserverFactory]
```

No Gameplay-to-Environment reference, no Runtime-to-Training/World/OdinEditor reference, no new global clock/event bus/DI/physics engine. Environment diagnostics in Training are composition-specific, not core authority.

```mermaid
flowchart LR
  Source[Spell or nonmagic source] --> Trace[Actually traversed interval]
  Trace --> Geometry[Spatial candidates / volume / exposure]
  Geometry --> Gather[Signed external joules]
  Gather --> Solve[Conservative contact solve]
  Solve --> State[Enthalpy / temperature / phase]
  State --> Outcome[Post-commit snapshots]
  Outcome --> Damage[Existing damage pipeline adapter]
  Outcome --> Visual[GUI / material property block]
```

## Decisions

| Decision | Reason / trade-off |
|---|---|
| Sparse surface16x16 and air8x8x8 pages | World-scale coverage without millions of GameObjects or full-world allocation; finite spatial resolution remains an explicit approximation |
| Enthalpy plus immutable mixture curve | Sensible/latent energy and all material fractions survive new sources and phase rules; local equilibrium does not model internal gradients |
| One host60Hz clock, solve every6ticks | Pause/slow stay aligned; no per-object Update simulation; solver cadence is independent of render-frame partition |
| Scene views separate from RAM state | Suspend/reload retains accepted state and does not own Addressables handles; unloaded regions do not simulate or catch up |
| Neutral projectile observer | The same actual, collision-clipped segments feed any consumer; preview/prewarm cannot affect matter |
| Dense solver workspace after measurement | Editor pure-core P95 initially6.62ms at16k nodes; sparse source reductions and dense solve/cache reduced it to0.43ms with0B measured loop allocation,27/27 coretests. This excludes geometry/Player and is not a whole-system claim |
| Native data/Editor-only Odin | Unity serialization remains the contract, authoring can change without making runtime depend on editor code |
| Contact graph invalidation | Reuse existing contacts while node membership, body/region geometry and world generation remain unchanged. Membership has a monotonic version, including equal-count unbind/rebind transitions. Only fresh/awakened grid keys expand contacts; a small thermal front does not reprocess the full prepared grid. New neighbours are linked on the following thermal step |

During `EnvironmentWorldHost.Step`, geometry is synchronized before source submission. Sources fed by `BeforeThermalStep` and host-owned emitters use that snapshot; they must not move collider geometry in those callbacks. Inputs submitted outside the host step synchronize current body poses themselves. This avoids repeated body scans for simultaneous stationary emitters without skipping simulation ticks or changing their total energy.

## Ownership and lifecycle

```mermaid
sequenceDiagram
  participant Host
  participant E as Environment world
  participant W as WorldStreamer
  participant S as Source execution
  W->>E: CellReady after collider validation
  E->>E: Bind region / restore RAM state
  S->>E: Reserve source before ability budget commit
  S->>E: Submit actual motion/time intervals
  Host->>E: Advance shared gameplay tick
  E->>E: Gather / validate stability / solve / commit
  E-->>Host: Read snapshots / outcomes
  W->>E: CellUnloading before reference invalidation
  E->>E: Flush accepted energy / suspend region
  Note over W: WorldStreamer releases its own handles
```

WorldEnvironmentBinding enforces one environment state owner for a streamed world. Sessions borrow its services rather than create a second simulation. Source leases, subscriptions, bindings and spawned diagnostics have explicit cleanup. Disabling a body unbinds it without destruction; destroying a persistent instance records absence, while transient destruction removes its state. Reset Training preserves world heat; Reset World is capability-controlled by the owning host.

Air occupied by solids does not receive direct air influence. Reconciled free-volume changes use an explicit open-reservoir energy ledger; this is not a model of gas flow. Terrain material maps are independent of rendered biome names. Calibration all-ground mapping makes no geology claim.

Public integration contracts and time/energy semantics are in CONTRACTS.md. There is currently no separate authoring/workflow guide for this system. Tests use the same contracts, independent analytic energy references and real Unity physics/streaming/input. Final evidence must bind an isolated candidate tree/fingerprint, not merely a dirty development checkout.
