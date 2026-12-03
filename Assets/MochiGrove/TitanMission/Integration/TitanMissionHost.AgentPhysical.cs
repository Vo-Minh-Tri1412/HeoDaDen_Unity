using System;
using System.Collections.Generic;
using System.IO;
using MochiGrove.Agents.Runtime;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.Gameplay.Runtime.Input;
using MochiGrove.Gameplay.Runtime.Interaction;
using MochiGrove.Gameplay.Runtime.Localization;
using MochiGrove.Inventory;
using MochiGrove.PlayerFoundation.Contracts;
using MochiGrove.TitanMission.Runtime;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    public sealed partial class TitanMissionHost : IPhysicalActionWorld
    {
        [SerializeField] private AgentArchetype playerPhysicalArchetype;
        [SerializeField] private PhysicalVerbDefinition[] physicalVerbs;
        [SerializeField, Min(1)] private int unconsciousTicks = 600;
        private readonly Dictionary<AgentId, MissionWitnessView> physicalWitnesses = new();
        private PhysicalActions physical;
        private long physicalExecution;
        private long heldPhysicalExecution;
        private bool restoredHoldAwaitingRelease;
        private bool sneaking;
        private MissionWitnessView carriedWitness;
        private string carriedBodyId;
        internal bool CarriesAgent => carriedWitness || carriedBodyId != null;

        private PhysicalActions PreparePhysicalActions(MissionSession candidate, AgentMissionCheckpoint checkpoint,
            AgentAppraisal attention, SandboxInformation reports, long tick)
        {
            var snapshot = checkpoint?.physicalActions;
            if (!playerPhysicalArchetype || attention == null || reports == null)
            {
                if (snapshot?.executions?.Length > 0 || checkpoint?.physicalActors?.Length > 0)
                    throw new InvalidDataException("The checkpoint requires missing physical action bindings.");
                return null;
            }
            playerPhysicalArchetype.Validate();
            var service = new PhysicalActions(this, attention, reports.Bodies);
            foreach (var verb in physicalVerbs)
                service.Register(verb);
            if (snapshot == null) return service;
            if (snapshot.tick > tick || snapshot.executions == null || !service.TryRestore(snapshot) ||
                checkpoint.physicalExecution < 0 || checkpoint.heldPhysicalExecution < 0)
                throw new InvalidDataException("The physical action checkpoint does not match the authored verbs or clock.");
            foreach (var progress in snapshot.executions)
                if (!IsPhysicalActor(candidate, progress.actor) || progress.execution > checkpoint.physicalExecution ||
                    (progress.targetActor.IsValid ? !IsPhysicalActor(candidate, progress.targetActor) :
                        !reports.Bodies.TryGetBody(progress.bodyId, out _)))
                    throw new InvalidDataException("A saved physical execution refers to an unknown actor or body.");
            if (checkpoint.heldPhysicalExecution > 0 && !Array.Exists(snapshot.executions,
                progress => progress.actor.Equals(PlayerAgentId) && progress.execution == checkpoint.heldPhysicalExecution &&
                    progress.verbId == "chokehold"))
                throw new InvalidDataException("The saved held contact has no matching execution.");
            return service;
        }

        private static bool IsPhysicalActor(MissionSession candidate, AgentId id) =>
            id.Equals(PlayerAgentId) || candidate.Fact(id.Value) != null;

        private void ValidatePhysicalCustody(MissionSession candidate, AgentMissionCheckpoint checkpoint, InventoryLedger ledger,
            SandboxInformation reports)
        {
            var actors = new HashSet<string>(StringComparer.Ordinal);
            var bodyContainers = new HashSet<string>(StringComparer.Ordinal);
            int heldByPlayer = 0;
            if (checkpoint?.physicalActors != null)
            {
                foreach (var state in checkpoint.physicalActors)
                {
                    var fact = candidate.Fact(state?.id);
                    if (fact == null || !actors.Add(state.id) || state.wakeAt < -1 || state.fireTicks < 0 ||
                        state.hasPose && (!field.Contains(state.position) || !FiniteRotation(state.rotation)))
                        throw new InvalidDataException("Invalid saved physical condition or pose.");
                    if (!string.IsNullOrEmpty(state.carrier))
                    {
                        if (state.carrier != PlayerAgentId.Value || fact.diedAt >= 0 || fact.arrivedAt >= 0 ||
                            fact.escapedAt >= 0 || fact.role == WitnessRole.WallPublic)
                            throw new InvalidDataException("Invalid saved living carry target.");
                        heldByPlayer++;
                    }
                }
            }
            if (reports != null)
            {
                foreach (var row in reports.Bodies.CaptureSnapshot().Bodies)
                {
                    var body = row.Body;
                    var fact = candidate.Fact(body.Deceased.Value);
                    if (fact == null || fact.diedAt < 0 || !bodyContainers.Add(body.LootContainerId) ||
                        body.Location.RegionId != candidate.TraceRegion || !field.Contains(body.Location.Position) ||
                        ledger.TryGet(body.LootContainerId, out var loot) && !ledger.LocationOf(loot).IsHeldBy(body.BodyId))
                        throw new InvalidDataException("Body evidence or its loot container has invalid custody.");
                    if (body.Disposition != BodyDisposition.Carried) continue;
                    if (!body.Carrier.Equals(PlayerAgentId))
                        throw new InvalidDataException("The saved body is carried by an unsupported holder.");
                    heldByPlayer++;
                }
            }
            if (heldByPlayer > 1 || heldByPlayer != 0 && (candidate.Expedition?.State.mounted == true ||
                candidate.Data.sandbox.eggOwner == SandboxEggOwner.Player))
                throw new InvalidDataException("The player has conflicting carried targets.");
        }

        private static bool FiniteRotation(Quaternion value) =>
            float.IsFinite(value.x) && float.IsFinite(value.y) && float.IsFinite(value.z) && float.IsFinite(value.w) &&
            Quaternion.Dot(value, value) > 0;

        private void BindPhysicalActions()
        {
            if (physical == null) return;
            var saved = agentCheckpoint?.physicalActors;
            foreach (var witness in witnesses)
            {
                var id = new AgentId(witness.Identity);
                witness.Physical = saved == null ? null : Array.Find(saved, value => value.id == witness.Identity);
                witness.Physical ??= new AgentPhysicalState { id = id.Value };
                physicalWitnesses.Add(id, witness);
                if (witness.Physical.carrier == PlayerAgentId.Value) carriedWitness = witness;
                else if (witness.Physical.hasPose && Session.Fact(witness.Identity).diedAt < 0 &&
                    (witness.Physical.bound || witness.Physical.wakeAt >= 0))
                    witness.transform.SetPositionAndRotation(witness.Physical.position, witness.Physical.rotation);
                if (information.Bodies.TryGetBody(SandboxInformation.BodyId(id.Value), out var body) &&
                    body.Disposition == BodyDisposition.Carried && body.Carrier.Equals(PlayerAgentId))
                {
                    carriedBodyId = body.BodyId;
                    witness.PresentBody(Session.Fact(witness.Identity));
                }
            }
            if (agentCheckpoint?.physicalActions == null) return;
            physicalExecution = agentCheckpoint.physicalExecution;
            sneaking = agentCheckpoint.sneaking;
            if (carriedWitness) carriedWitness.transform.position = CarryPoint();
            if (agentCheckpoint.heldPhysicalExecution > 0)
            {
                // A checkpoint keeps committed stages and recovery, but never restores a button press.
                physical.TryEnd(new ActionExecutionId(TravellerSubject, agentCheckpoint.heldPhysicalExecution),
                    PhysicalReleaseCause.Restore, AgentTick);
                restoredHoldAwaitingRelease = true;
            }
        }

        internal bool TryStartSandboxVerb(string verbId, MissionWitnessView target)
        {
            if (physical == null || (!CanUsePhysicalActions() && verbId != "stand")) return false;
            var id = target ? new AgentId(target.Identity) : PlayerAgentId;
            var targetRequest = target && Session.Fact(id.Value).diedAt >= 0
                ? new PhysicalActionTarget(default, SandboxInformation.BodyId(id.Value))
                : new PhysicalActionTarget(id, null);
            long execution = ++physicalExecution;
            bool started = physical.TryStart(new PhysicalActionRequest(PlayerAgentId, execution, targetRequest, verbId, AgentTick));
            if (featureLab && target && verbId is ("chokehold" or "knockout"))
                labTakedown = $"{verbId} on {target.name} · {(started ? "admitted" : "blocked by the physical-action gate")}";
            if (!started) return false;
            if (verbId == "chokehold") heldPhysicalExecution = execution;
            return true;
        }

        internal void ReleaseSandboxVerb(PhysicalReleaseCause cause = PhysicalReleaseCause.Voluntary)
        {
            if (heldPhysicalExecution == 0) return;
            physical.TryEnd(new ActionExecutionId(TravellerSubject, heldPhysicalExecution), cause, AgentTick);
            heldPhysicalExecution = 0;
        }

        private bool CanUsePhysicalActions() => !recovering && !Mounted && !sandbox.Orb.Active &&
            Session.IsField && panel == PlayerPanel.None && !TradeOpen && !actor.Interaction.IsCapturing &&
            Session.Data.restUntil <= Session.Data.clock;

        private void ReadPhysicalInput(ref GameplayInputFrame input)
        {
            if (physical == null) return;
            bool focus = CanUsePhysicalActions();
            bool contactHeld = commands.Held(MissionAction.PhysicalContact);
            if (!contactHeld) restoredHoldAwaitingRelease = false;
            bool hold = focus && contactHeld && !restoredHoldAwaitingRelease;
            bool sneak = focus && commands.Held(MissionAction.Sneak);
            if (heldPhysicalExecution != 0 && !hold)
                ReleaseSandboxVerb(focus ? PhysicalReleaseCause.Voluntary : PhysicalReleaseCause.Interrupted);
            if (sneak != sneaking && heldPhysicalExecution == 0)
            {
                if (TryStartSandboxVerb(sneak ? "sneak" : "stand", null)) physical.Step(PlayerAgentId, AgentTick);
            }
            if (!focus) return;
            if (hold && commands.Pressed(MissionAction.PhysicalContact) && FindPhysicalWitness() is { } contact)
            {
                bool guarded = contact.Role is WitnessRole.Guard or WitnessRole.SeniorGuard && !contact.Physical.disarmed;
                TryStartSandboxVerb(sneak ? "chokehold" : guarded ? "disarm" : "push", contact);
            }
            else if (commands.Pressed(MissionAction.Restrain) && FindPhysicalWitness() is { } restrained)
                TryStartSandboxVerb(restrained.Physical.gagged ? "tie" : "gag", restrained);
            else if (commands.Pressed(MissionAction.Scare) && FindPhysicalWitness() is { } frightened)
                TryStartSandboxVerb("scare", frightened);
            else if (sneak && input.Attack && !input.Aim && FindPhysicalWitness() is { } hit && TryStartSandboxVerb("knockout", hit))
                input = new GameplayInputFrame(input.Move, input.Pointer, false, input.Aim, input.DrawPressed,
                    input.DrawReleased, input.Jump, false, input.Pause, input.Dodge);
        }

        private MissionWitnessView FindPhysicalWitness()
        {
            MissionWitnessView selected = null;
            float best = ContainerReach * ContainerReach;
            Vector3 origin = actor.transform.position;
            Vector3 forward = Vector3.ProjectOnPlane(view.Forward, Vector3.up).normalized;
            foreach (var witness in witnesses)
            {
                if (!witness.CanReactPhysically(Session)) continue;
                Vector3 offset = Vector3.ProjectOnPlane(witness.transform.position - origin, Vector3.up);
                if (offset.sqrMagnitude >= best || Vector3.Dot(forward, offset.normalized) < .15f ||
                    !((MissionField)field).IsUnoccluded(origin + Vector3.up, witness.ContactPoint("body"), blockers)) continue;
                selected = witness;
                best = offset.sqrMagnitude;
            }
            return selected;
        }

        internal void AddAgentCarryInteractions(List<WorldInteraction> actions)
        {
            if (physical == null) return;
            foreach (var witness in witnesses)
            {
                actions.Add(new WorldInteraction("agent.carry", "interact.carry_agent",
                    () => CanCarry(witness) ? witness.transform.position : null,
                    () => TryStartSandboxVerb("carry", witness)));
            }
        }

        private bool CanCarry(MissionWitnessView witness)
        {
            if (CarriesAgent || Mounted || !witness.Presence || Session.Data.sandbox.eggOwner == SandboxEggOwner.Player)
                return false;
            return witness.Physical.wakeAt >= 0 || witness.Physical.bound ||
                information.Bodies.TryGetBody(SandboxInformation.BodyId(witness.Identity), out var body) &&
                body.Disposition == BodyDisposition.AtRest;
        }

        private bool PlaceCarriedAgent()
        {
            if (!CarriesAgent) return false;
            var target = carriedWitness ? new PhysicalActionTarget(new AgentId(carriedWitness.Identity), null)
                : new PhysicalActionTarget(default, carriedBodyId);
            physical.TryStart(new PhysicalActionRequest(PlayerAgentId, ++physicalExecution, target, "put-down", AgentTick));
            return true;
        }

        private void StepPhysicalActions()
        {
            if (physical == null) return;
            TransferCarriedDeath();
            long tick = AgentTick;
            physical.Step(PlayerAgentId, tick);
            foreach (var pair in physicalWitnesses)
            {
                physical.Step(pair.Key, tick);
                var witness = pair.Value;
                if (!information.Bodies.TryGetBody(SandboxInformation.BodyId(witness.Identity), out var body)) continue;
                if (body.Disposition == BodyDisposition.Carried && body.Carrier.Equals(PlayerAgentId))
                    MoveBody(body, carry: true, CarryPoint(), body.MaterialStateId);
                else if (body.Disposition == BodyDisposition.AtRest)
                    StepBodyHeat(witness, body);
            }
            TransferCarriedDeath();
            if (carriedWitness) carriedWitness.transform.position = CarryPoint();
        }

        private void TransferCarriedDeath()
        {
            if (!carriedWitness || Session.Fact(carriedWitness.Identity).diedAt < 0) return;
            information.ScanDeaths();
            string id = SandboxInformation.BodyId(carriedWitness.Identity);
            if (!information.Bodies.TryGetBody(id, out var body) ||
                !MoveBody(body, carry: true, CarryPoint(), body.MaterialStateId))
                throw new InvalidOperationException("Failed to transfer a carried witness to body evidence.");
            carriedWitness.Physical.carrier = null;
            carriedWitness = null;
            carriedBodyId = body.BodyId;
        }

        private Vector3 CarryPoint() => actor.transform.position + (sneaking
            ? -actor.transform.forward * .8f + Vector3.up * .25f
            : -actor.transform.forward * .45f + Vector3.up * 1.15f);

        private void StepBodyHeat(MissionWitnessView witness, BodyEvidence body)
        {
            var data = Session.Data;
            bool inFire = data.sandbox.fireUntil > data.clock &&
                (data.sandbox.firePosition - body.Location.Position).sqrMagnitude < 2.25f;
            if (!inFire) { witness.Physical.fireTicks = 0; return; }
            if (++witness.Physical.fireTicks < 180) return;
            var burned = new BodyEvidence(body.BodyId, body.Deceased, body.Location, body.Rotation, body.MassKg,
                "burned", body.LootContainerId, BodyDisposition.Destroyed, default, null, body.Revision + 1);
            if (information.Bodies.TryUpdateBody(burned, body.Revision)) Say(GameStrings.Get("agent.body_burned"));
        }

        internal bool MoveBody(BodyEvidence body, bool carry, Vector3 position, string material)
        {
            if (body.Location.Position == position && body.Disposition == (carry ? BodyDisposition.Carried : BodyDisposition.AtRest) &&
                body.MaterialStateId == material) return true;
            var moved = new BodyEvidence(body.BodyId, body.Deceased, AgentPoint(position), body.Rotation, body.MassKg,
                material, body.LootContainerId, carry ? BodyDisposition.Carried : BodyDisposition.AtRest,
                carry ? PlayerAgentId : default, carry ? "carry" : null, body.Revision + 1);
            return information.Bodies.TryUpdateBody(moved, body.Revision);
        }

        bool IPhysicalActionWorld.TryReadActor(AgentId id, out PhysicalActorReadings reading)
        {
            if (id.Equals(PlayerAgentId))
            {
                reading = new PhysicalActorReadings(playerPhysicalArchetype,
                    new PhysicalActorCondition(recovering, null, false, false, false, default, null),
                    null, null, 75, .5f);
                return true;
            }
            reading = default;
            if (!physicalWitnesses.TryGetValue(id, out var witness)) return false;
            bool soldier = witness.Role is WitnessRole.Guard or WitnessRole.SeniorGuard;
            var condition = witness.Physical.Condition(AgentTick, Session.Fact(id.Value).diedAt >= 0);
            reading = new PhysicalActorReadings(WitnessAppraisalProfile(witness).Archetype, condition, null,
                soldier && !witness.Physical.disarmed ? ArmedSocket : null, soldier ? 55 : 40, soldier ? .8f : .3f);
            return true;
        }

        private static readonly SocketAttachment[] ArmedSocket =
            { new SocketAttachment { socketId = "weapon", itemInstanceId = "issued-weapon" } };
        private static readonly string[] SeniorArmor = { "neck-armor", "helmet" };

        bool IPhysicalActionWorld.TryReadContact(in PhysicalActionRequest request, PhysicalVerbDefinition verb,
            out PhysicalContact contact)
        {
            contact = default;
            if (request.Actor.Equals(request.Target.Actor))
            {
                contact = new PhysicalContact(verb.ActorPartId, verb.TargetPartId, null, null);
                return true;
            }
            if (!request.Actor.Equals(PlayerAgentId) || !CanUsePhysicalActions()) return false;
            if (!request.Target.Actor.IsValid)
                return information.Bodies.TryGetBody(request.Target.BodyId, out var body) &&
                    (body.Carrier.Equals(PlayerAgentId) || Vector3.Distance(actor.transform.position, body.Location.Position) <= ContainerReach);
            if (!physicalWitnesses.TryGetValue(request.Target.Actor, out var target) || !target.CanReactPhysically(Session)) return false;
            Vector3 origin = actor.transform.position + Vector3.up;
            Vector3 point = target.ContactPoint(verb.TargetPartId);
            if ((point - origin).sqrMagnitude > ContainerReach * ContainerReach ||
                !((MissionField)field).IsUnoccluded(origin, point, blockers)) return false;
            contact = new PhysicalContact(verb.ActorPartId, verb.TargetPartId, verb.TargetSocketId,
                target.Role == WitnessRole.SeniorGuard ? SeniorArmor : null);
            return true;
        }

        bool IPhysicalActionWorld.TryCommit(in PhysicalActionEffect effect, out PhysicalActionOutcome outcome)
        {
            outcome = default;
            string verb = effect.EffectId;
            if (verb is "sneak" or "stand")
            {
                sneaking = verb == "sneak";
                outcome = new PhysicalActionOutcome(effect, null, null);
                return true;
            }
            if (!effect.Request.Target.Actor.IsValid) return CommitBodyAction(effect, out outcome);
            if (!physicalWitnesses.TryGetValue(effect.Request.Target.Actor, out var witness)) return false;
            if (!CommitWitnessAction(effect, witness)) return false;
            var fact = Session.Fact(witness.Identity);
            outcome = new PhysicalActionOutcome(effect, witness.Physical.Condition(effect.CommitTick, fact.diedAt >= 0), null);
            return true;
        }

        private bool CommitWitnessAction(in PhysicalActionEffect effect, MissionWitnessView witness)
        {
            var state = witness.Physical;
            switch (effect.EffectId)
            {
                case "unconscious":
                    if (state.wakeAt >= 0) return false;
                    state.wakeAt = effect.CommitTick + unconsciousTicks;
                    state.sleepActor = effect.Request.Actor.Value;
                    state.sleepExecution = effect.Request.Execution;
                    break;
                case "wake":
                    if (state.sleepExecution != effect.Request.Execution || state.sleepActor != effect.Request.Actor.Value) return false;
                    state.wakeAt = -1;
                    break;
                case "kill":
                    if (!Session.Kill(witness.Identity, witness.transform.position)) return false;
                    break;
                case "gag":
                    if (state.wakeAt < 0 && !state.bound || state.gagged) return false;
                    state.gagged = true;
                    break;
                case "tie":
                    if (state.wakeAt < 0 || state.bound) return false;
                    state.bound = true;
                    break;
                case "carry":
                    if (!CanCarry(witness)) return false;
                    state.carrier = PlayerAgentId.Value;
                    carriedWitness = witness;
                    break;
                case "put-down":
                    if (carriedWitness != witness || !TryAgentDropPoint(out var drop)) return false;
                    state.carrier = null;
                    state.hasPose = true;
                    carriedWitness = null;
                    witness.transform.position = drop + Vector3.up * .86f;
                    break;
                case "scare":
                    state.fleeUntil = effect.CommitTick + 240;
                    state.dangerOrigin = actor.transform.position;
                    break;
                case "disarm":
                    if (state.disarmed || !inventory.Items.ContainsKey("weapon.training-blade")) return false;
                    var pile = Ledger.CreatePile(witness.transform.position, 2, 2);
                    if (!Ledger.TryInsert("weapon.training-blade", 1, new[] { pile })) { Ledger.Destroy(pile); return false; }
                    state.disarmed = true;
                    break;
                case "push":
                    witness.ReactToPlayer(witness.transform.position * 2 - actor.transform.position, Session.Data.clock, 35);
                    break;
                default:
                    return false;
            }
            return true;
        }

        private void StartNpcFlight(MissionWitnessView witness)
        {
            if (physical == null || witness.Physical.fleeUntil > AgentTick) return;
            var id = new AgentId(witness.Identity);
            physical.TryStart(new PhysicalActionRequest(id, ++physicalExecution,
                new PhysicalActionTarget(id, null), "scare", AgentTick));
        }

        private bool CommitBodyAction(in PhysicalActionEffect effect, out PhysicalActionOutcome outcome)
        {
            outcome = default;
            if (!information.Bodies.TryGetBody(effect.Request.Target.BodyId, out var body)) return false;
            if (effect.EffectId == "carry" && !CarriesAgent && Session.Data.sandbox.eggOwner != SandboxEggOwner.Player &&
                body.Disposition == BodyDisposition.AtRest && MoveBody(body, true, CarryPoint(), "intact"))
                carriedBodyId = body.BodyId;
            else if (effect.EffectId == "put-down" && carriedBodyId == body.BodyId && TryAgentDropPoint(out var point) &&
                MoveBody(body, false, point, sneaking && HasBodyCover(point) ? "concealed" : "intact"))
                carriedBodyId = null;
            else return false;
            information.Bodies.TryGetBody(body.BodyId, out var updated);
            outcome = new PhysicalActionOutcome(effect, null, updated);
            return true;
        }

        private bool TryAgentDropPoint(out Vector3 point)
        {
            point = actor.transform.position - actor.transform.forward * .8f;
            if (!field.TrySurface(point, out var ground)) return false;
            point = ground.point;
            return true;
        }

        private static readonly Vector3[] CoverDirections = { Vector3.forward, Vector3.back, Vector3.left, Vector3.right };
        private bool HasBodyCover(Vector3 point)
        {
            foreach (var direction in CoverDirections)
                if (Physics.Raycast(point + Vector3.up * .4f, direction, 1.3f, blockers, QueryTriggerInteraction.Ignore))
                    return true;
            return false;
        }
    }
}
