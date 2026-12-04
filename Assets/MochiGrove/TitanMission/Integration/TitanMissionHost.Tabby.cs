using System;
using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using MochiGrove.Agents.Runtime.Companions;
using MochiGrove.Agents.Runtime.Contracts.Companions;
using MochiGrove.Agents.Runtime.Letters;
using MochiGrove.Agents.Runtime.Letters.Transport;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.Gameplay.Runtime.Interaction;
using MochiGrove.Gameplay.Runtime.Localization;
using MochiGrove.Gameplay.Runtime.Timing;
using MochiGrove.PlayerFoundation.Contracts;
using Unity.Profiling;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    public sealed partial class TitanMissionHost : ICompanionExecutionWorld, IOrbRouteWorld
    {
        private const string ScoutJob = "scout-waypoint", ScoutPlan = "walk-and-report", FalseAlarm = "false-flare";
        private static readonly SubjectRef TabbySubject = new(SubjectKind.Agent, "tabby", 0);
        private static readonly AgentId TabbyId = new(TabbySubject.InstanceId);
        internal static readonly ProfilerMarker TabbyMarker = new("MochiGrove.Sandbox.Tabby");
        private Transform tabbyAvatar;
        private MissionNavigation tabbyNavigator;
        private CompanionController tabby;
        private PerceptionProfile tabbySight;
        private OrbTransitLane tabbyOrb;
        private SandboxTabbySave tabbyState;
        private string confirmedFalseAlarm;
        internal Vector3 TabbyPosition => tabbyAvatar.position;
        internal string TabbyPacket => tabbyState.packetId;
        internal long TabbyReceivedTick => tabbyState.receivedTick;
        internal int TabbyAffinity => tabby.ReadAffinity(TabbyId, PlayerAgentId);

        private void BindTabby()
        {
            // TODO(author): stand-in rig, camp position, a single scouting job and trial affinity/risk values.
            tabbyState = agentCheckpoint?.tabby ?? new SandboxTabbySave
            {
                position = FieldStart + field.Heading.normalized * 4,
                lastFlareTick = -1
            };
            var standIn = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            standIn.name = "Tabby (temporary)";
            standIn.GetComponent<Collider>().enabled = false;
            tabbyAvatar = standIn.transform;
            tabbyAvatar.SetParent(transform, false);
            tabbyAvatar.position = tabbyState.position;
            tabbyAvatar.localScale = new Vector3(.58f, .88f, .58f);
            if (featureLab) featureLab.AttachTabby(tabbyAvatar);
            tabbyAvatar.gameObject.SetActive(false);
            tabbyNavigator = ((MissionField)field).CreateNavigation(blockers, false, .3f);
            tabbySight = BuildSightProfile(new AgentSenses { sightRange = 50, fieldOfView = 165 }, 60);
            var reasons = new Dictionary<CompanionConstraint, string>();
            foreach (CompanionConstraint constraint in Enum.GetValues(typeof(CompanionConstraint)))
                if (constraint != CompanionConstraint.None) reasons.Add(constraint, "notice.tabby_refused");
            var profile = new CompanionProfile("sandbox-tabby", 50, new CompanionRiskPolicy(.9f, .55f, .3f, 2),
                new[] { new CompanionJob(ScoutJob, 4800, new CompanionPlan(ScoutPlan, new[] { "walk", "report" })) },
                new[] { new CompanionChoicePolicy(FalseAlarm, "signal", "notice.tabby_false_flare", -5, 1) }, reasons);
            tabby = new CompanionController(Session.TraceRegion, profile, TabbyId, PlayerAgentId,
                new AgentId("tabby-horse"), "tabby-saddle", this);
            if (tabbyState.companion != null) tabby.RestoreSection(tabbyState.companion, AgentTick);
            tabby.AffinityChanged += (_, affinity, reason) => Say(GameStrings.Format(reason, affinity));
            var flight = new OrbTransitProfile(15, 1.8f, 20);
            tabbyOrb = new OrbTransitLane(attemptId, TabbySubject, TravellerSubject, this, flight, flight, flight);
            tabbyOrb.Received += receipt =>
            {
                tabbyState.receivedTick = receipt.ReceivedTick;
                RecordTabbyKnowledge(receipt.Message.MessageId, receipt.ReceivedTick);
            };
            if (tabbyState.packetId != null && !tabbyState.packetLost && tabbyState.receivedTick < 0 &&
                tabbyState.expiresTick > AgentTick)
                QueueSavedTabbyPacket(AgentTick);
        }

        internal void AddTabbyInteraction(List<WorldInteraction> actions)
        {
            if (featureLab && featureLab.Index != 3) return;
            actions.Add(new WorldInteraction("companion.scout", "interact.tabby_scout",
                () => tabbyAvatar && tabbyAvatar.gameObject.activeSelf ? tabbyAvatar.position : null,
                RequestTabbyScout));
        }

        internal bool RequestTabbyScout()
        {
            if (tabby == null || !tabbyAvatar.gameObject.activeSelf ||
                Vector3.Distance(actor.transform.position, tabbyAvatar.position) > 3) return false;
            if (!TryGetWaypointWorld(out var goal))
            {
                if (featureLab) labTabbyReply = "Refusal · no waypoint selected.";
                Say(GameStrings.Get("notice.tabby_waypoint"));
                return false;
            }
            var request = new CompanionRequest(PlayerAgentId, TabbyId, "tabby-job-" + ++sessionExecution,
                ScoutJob, ScoutPlan, null, 0, 1, AgentPoint(goal), AgentPoint(tabbyAvatar.position), AgentTick + 4800);
            if (!tabby.TryPropose(request, AgentTick, out var reply))
            {
                if (featureLab) labTabbyReply = "The companion controller rejected the request.";
                Say(GameStrings.Get("notice.tabby_refused"));
                return false;
            }
            if (reply.Answer != Answer.Accepted)
            {
                if (featureLab)
                    labTabbyReply = $"{reply.Answer} · {GameStrings.Get(reply.ReasonId ?? "notice.tabby_refused")}";
                if (!RaiseTabbyDialogue(false)) Say(GameStrings.Get("notice.tabby_refused"));
                return false;
            }
            if (featureLab) labTabbyReply = "Tabby accepted the scout request.";
            if (!RaiseTabbyDialogue(true)) Say(GameStrings.Get("notice.tabby_scouting"));
            return true;
        }

        private void StepTabby()
        {
            if (tabby == null) return;
            using var sample = TabbyMarker.Auto();
            var terrain = (MissionField)field;
            if (Session.IsField && !tabbyAvatar.gameObject.activeSelf &&
                terrain.TrySurface(tabbyState.position, out var ground))
            {
                tabbyAvatar.position = ground.point + Vector3.up * .85f;
                tabbyAvatar.gameObject.SetActive(true);
            }
            long tick = AgentTick;
            if (tabbyAvatar.gameObject.activeSelf && Session.IsField)
            {
                SenseTabbyFlare(tick);
                if (tabbyState.responding)
                {
                    if (MoveTabby(tabbyState.rendezvous, 4.8f))
                    {
                        tabbyState.responding = false;
                        if (!TabbyDetectsDanger())
                        {
                            confirmedFalseAlarm = tabbyState.flareId;
                            tabby.RecordKnownChoice(new KnownChoice(confirmedFalseAlarm, confirmedFalseAlarm,
                                FalseAlarm, PlayerAgentId, TabbyId, tick));
                            confirmedFalseAlarm = null;
                        }
                    }
                }
                else tabby.Step(TabbyId, tick);
            }
            tabbyOrb.Step(tick);
            if (!tabbyState.packetLost && tabbyState.packetId != null &&
                tabbyOrb.TryRead(tabbyState.packetId, TravellerSubject, out var packet) &&
                packet.Status == OrbTransitStatus.Lost)
            {
                tabbyState.packetLost = true;
                tabbyState.lostTick = packet.StatusTick;
            }
        }

        private void SenseTabbyFlare(long tick)
        {
            foreach (var flare in burstFlares)
            {
                long launch = tick - clock.Tick + flare.Plan.Tick - flare.ElapsedBeforeRestore;
                if (launch <= tabbyState.lastFlareTick) continue;
                Vector3 point = flare.PositionAt(clock.Tick);
                float distance = Vector3.Distance(tabbyAvatar.position, point);
                var signal = new AgentTrace(flare.TraceId, flare.TraceKindId, AgentPoint(point), default,
                    launch, tick, tick + 1, StimulusChannel.Sight, flare.Intensity, flare.Range, 0);
                missionPerception.SenseTrace(TabbySubject, new AgentTraceCandidate(signal, distance, flare.Range), tick);
                if (!missionPerception.TryReadTraceEstimate(TabbySubject, flare.TraceId, tick, out var estimate) ||
                    estimate.SampleTick != tick) continue;
                tabbyState.lastFlareTick = launch;
                tabbyState.flareId = flare.TraceId;
                tabbyState.rendezvous = flare.Plan.Origin;
                tabbyState.responding = true;
            }
        }

        private bool TabbyDetectsDanger()
        {
            Vector3 here = tabbyAvatar.position;
            var terrain = (MissionField)field;
            if (Session.Data.titanHp > 0 && (Session.Data.titan - here).sqrMagnitude < 24 * 24 &&
                terrain.IsUnoccluded(here, Session.Data.titan + Vector3.up * 2, blockers)) return true;
            foreach (var witness in witnesses)
                if (witness.Presence && witness.PlayerDecision.Attitude == AgentAttitude.Hostile &&
                    (witness.transform.position - here).sqrMagnitude < 12 * 12 &&
                    terrain.IsUnoccluded(here, witness.Eyes.position, blockers)) return true;
            return false;
        }

        private bool MoveTabby(Vector3 target, float speed)
        {
            Vector3 from = tabbyAvatar.position - Vector3.up * .85f;
            Vector3 offset = Vector3.ProjectOnPlane(target - from, Vector3.up);
            if (offset.sqrMagnitude <= 1) return true;
            if (tabbyNavigator.Advance(from, target, Session.Data.clock, speed * (float)SimulationClock.StepSeconds, out var supported))
            {
                Vector3 movement = Vector3.ProjectOnPlane(supported - from, Vector3.up);
                if (movement.sqrMagnitude > .000001f)
                    tabbyAvatar.SetPositionAndRotation(supported + Vector3.up * .85f, Quaternion.LookRotation(movement));
            }
            return false;
        }

        bool ICompanionWorld.TryRead(in CompanionRequest candidate, long tick, out PlanReading reading)
        {
            bool close = (actor.transform.position - tabbyAvatar.position).sqrMagnitude <= 9;
            bool ready = ((MissionField)field).StreamAt(candidate.Goal.Position, true) == FieldReadiness.Ready;
            bool danger = TabbyDetectsDanger();
            reading = new PlanReading(close, ready, false, danger, true, danger ? 1 : 0, 0, 0, 0, 0, true);
            return candidate.Recipient.Equals(TabbyId);
        }

        bool ICompanionWorld.HasEvidence(in KnownChoice choice) => confirmedFalseAlarm == choice.EvidenceId;
        bool ICompanionExecutionWorld.CanWork(AgentId companion, long tick) => Session.IsField;
        void ICompanionExecutionWorld.CancelUncommitted(in CompanionRequest request, long execution, long tick) { }
        void ICompanionExecutionWorld.ResumeRoutine(AgentId companion, long tick) { }
        StepResult ICompanionExecutionWorld.TryWithdraw(in CompanionRequest request, long execution, long tick) =>
            MoveTabby(request.Rendezvous.Position, 3) ? StepResult.Committed : StepResult.Waiting;

        StepResult ICompanionWorld.TryAdvance(in CompanionRequest request, string stepId, long execution, long tick,
            out string reasonId)
        {
            reasonId = null;
            if (stepId == "walk") return MoveTabby(request.Goal.Position, 3.8f) ? StepResult.Committed : StepResult.Waiting;
            if (tabbyState.packetId != null && tabbyState.receivedTick < 0 && !tabbyState.packetLost && tick < tabbyState.expiresTick) return StepResult.Waiting;
            tabbyState.packetId = request.RequestId;
            tabbyState.reportAt = tabbyAvatar.position;
            tabbyState.orbAt = tabbyAvatar.position;
            tabbyState.observedTick = tick;
            tabbyState.expiresTick = tick + 1800;
            tabbyState.receivedTick = -1;
            tabbyState.packetLost = false;
            tabbyState.lostTick = 0;
            return QueueSavedTabbyPacket(tick) ? StepResult.Committed : StepResult.Interrupted;
        }

        private bool QueueSavedTabbyPacket(long tick)
        {
            var message = new OrbMessageRef(attemptId, tabbyState.packetId, TabbySubject, TravellerSubject, OrbPurpose.Tactical, 1);
            var evidence = new AgentEvidence(tabbyState.packetId + ":seen", AgentEvidenceKind.ConfirmedSighting, "scout-waypoint",
                TabbyId, TabbyId, AgentPoint(tabbyState.reportAt), 0, StimulusChannel.Sight, 1,
                tabbyState.observedTick, tabbyState.expiresTick);
            return tabbyOrb.Queue(new OrbPayload(message, tabbyState.observedTick, tabbyState.expiresTick,
                tacticalEvidence: new[] { evidence }), tick) is LetterWriteResult.Accepted or LetterWriteResult.AlreadyApplied;
        }

        OrbRouteRead IOrbRouteWorld.Read(in OrbMessageRef message, AgentWorldPoint? position, long tick)
        {
            var origin = position ?? AgentPoint(tabbyState.orbAt);
            var recipient = AgentPoint(actor.transform.position + Vector3.up * 1.2f);
            float distance = Vector3.Distance(origin.Position, recipient.Position);
            if (distance > 500) return new OrbRouteRead(OrbRouteStatus.ChannelLost);
            var high = AgentPoint(new Vector3(origin.Position.x, Mathf.Max(origin.Position.y, recipient.Position.y + 3), origin.Position.z));
            var terrain = (MissionField)field;
            var next = terrain.IsUnoccluded(origin.Position, recipient.Position, blockers) ? recipient : high;
            if (next.Position == origin.Position && next.Position != recipient.Position) return new OrbRouteRead(OrbRouteStatus.Unknown);
            return new OrbRouteRead(OrbRouteStatus.Ready, origin, next, recipient,
                Vector3.Distance(origin.Position, next.Position) + Vector3.Distance(next.Position, recipient.Position), !recovering);
        }

        bool IOrbRouteWorld.CanDisclosePosition(in OrbMessageRef message, in SubjectRef viewer,
            in AgentWorldPoint position, long tick) => viewer.Equals(TravellerSubject);

        private void AppendTabbyMap(List<PlayerMapObservation> observations)
        {
            if (tabbyState?.packetId == null) return;
            bool received = tabbyState.receivedTick >= 0;
            Vector3 point = received ? tabbyState.reportAt : tabbyState.orbAt;
            string detail = GameStrings.Get(received ? "map.tabby_delivered" :
                tabbyState.packetLost || AgentTick >= tabbyState.expiresTick ? "map.tabby_lost" : "map.tabby_in_transit");
            if (!received && tabbyOrb.TryRead(tabbyState.packetId, TravellerSubject, out var flight) &&
                flight.DisclosedPosition is { } position) point = position.Position;
            observations.Add(new PlayerMapObservation(tabbyState.packetId, GameStrings.Get("map.tabby_packet"),
                point, detail, 0, false, tabbyState.observedTick * SimulationClock.StepSeconds, TabbyId.Value, 0,
                tabbyState.observedTick, received ? tabbyState.receivedTick : (long?)null));
        }

        private SandboxTabbySave CaptureTabby()
        {
            if (tabby == null) return null;
            tabbyState.position = tabbyAvatar.position;
            tabbyState.companion = tabby.CaptureSection();
            if (tabbyState.packetId != null && tabbyOrb.TryRead(tabbyState.packetId, TravellerSubject, out var flight) &&
                flight.DisclosedPosition is { } position) tabbyState.orbAt = position.Position;
            return tabbyState;
        }
    }
}
