# W5-Wildlife

`WildlifeBehaviour` runs once per mission session. The host owns the simulation clock and supplies the same `AgentRecord` per actor. Wildlife owns that record's `AgentAction` while it drives the actor. Entry, execution and commit advance on successive supplied ticks. A repeated or older tick is ignored.

## Authoring

- Bind the archetype by `ContentId`, grant the capabilities used by its intents and configure at least one perceived threat tag with a legal avoidance intent. Bind that intent to a retreat effect. While a reported threat remains current, the actor considers retreat alone, including when the host has no reachable escape to offer.
- Utility curves sum outputs for `hunger`, `thirst`, `fatigue`, `fear` and `confidence`. The host can qualify activities and locations through its opportunity sampler and `IWildlifeWorld`. A routine change invalidates the pending execution. A routine interrupted by another owner suspends ordinary wildlife actions.
- Pass the configured continuous trace kind IDs to `WildlifeBehaviour`. Circling over the same target can then refresh a still-current trace. Give continuous traces a lifetime longer than the time between commits. Each discrete action such as a stampede publishes a distinct trace.

## World adapter

- Supply local `AgentEvidence` and tags qualified by usable senses. A threat reading may have an empty interaction reference when no escape exists. For an actionable reading, bind the reference to the permitted effect and current world target or route. Evidence may locate a clue approximately. Use only the world owner's committed point to place a trace.
- Keep `CanExecute` free of side effects. In `TryCommit`, recheck the terrain, actor, access and current custody with the live owners. Commit by `(Actor, Execution)` and return the accepted world point. The adapter must allow only viability-preserving egg motion, reject wildlife attacks on The Blue and route feeding through the body/loot owners. A herd's movement effect can request track cover through the trace owner where actual movement overlaps tracks. Project emissions through W2 as sensory clues.
- Checkpoint B2's `AgentAction` execution together with the world effects and traces. On a fresh service, an entry or execution without its original handle is interrupted and replanned. Old traces retain their expiry. A continuing source starts a new trace after restore with this slice's session-local progress.
