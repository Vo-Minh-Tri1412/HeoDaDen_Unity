using System;
using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using MochiGrove.Agents.Runtime.Awareness;
using MochiGrove.Gameplay.Runtime.Actions;
using MochiGrove.Gameplay.Runtime.Localization;
using MochiGrove.Gameplay.Runtime.Timing;
using MochiGrove.PlayerFoundation.Contracts;
using MochiGrove.PlayerFoundation.Runtime;
using MochiGrove.PlayerUI;
using MochiGrove.TitanMission.Runtime;
using Unity.Profiling;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    public sealed partial class TitanMissionHost
    {
        private const float ConversationDistance = 2.4f;
        private const float ApproachDistance = 8f;
        private static readonly string[] TravellerDescription = { "traveller" };
        private static readonly string[] CasterDescription = { "traveller", "casting" };
        internal static readonly ProfilerMarker AppraisalMarker = new("MochiGrove.TitanMission.AgentAppraisal");
        internal static readonly AgentId PlayerAgentId = new("player");

        [SerializeField] private AgentSignalDefinition castingSignal;
        [SerializeField] private AgentSignalDefinition travellerWithTitanSignal;
        [SerializeField, Min(1)] private float travellerTitanRange = 6;
        [SerializeField] private AppraisalProfile patrolAppraisal, seniorAppraisal, civilianAppraisal;
        private readonly AgentSignalValue[] castSignalFrame = new AgentSignalValue[1];
        private readonly PerceivedSignal[] perceivedCast = new PerceivedSignal[1];
        private AgentSignalSource signals;
        private AgentAppraisal appraisal;
        private IAwarenessHud awarenessHud;
        private readonly List<AgentAttention> displayedAttention = new();
        private EncounterMemory encounterMemory;
        private long castExpiresTick;
        private string[] castQualifiers;
        private string[] channelQualifiers;
        private AgentId[] observerIds;
        private AgentRecord[] witnessRecords;

        internal long AgentTick => (long)Math.Round(Session.Data.clock * SimulationClock.TicksPerSecond);
        internal IAgentAttention Attention => appraisal;

        private void BindAgentHud()
        {
            if (observerIds is { Length: > 0 } && foundationUiInstance.TryGetComponent<PlayerUiView>(out var playerUi))
                awarenessHud = playerUi.BindAwareness(view.Camera, witnesses.Length);
        }

        private void PresentAgentHud()
        {
            if (awarenessHud == null) return;
            if (recovering || !Session.IsField || sandbox.Orb.Active || panel != PlayerPanel.None || TradeOpen || ShellPaused)
            {
                awarenessHud.Clear();
                return;
            }
            long tick = AgentTick;
            displayedAttention.Clear();
            appraisal.CollectObservers(PlayerAgentId, tick, displayedAttention);
            awarenessHud.Render(PlayerAgentId, AgentPoint(actor.transform.position), tick, displayedAttention);
        }

        private void ShowAgentHit(Vector3 source) =>
            awarenessHud?.ShowHit(new AwarenessHit(PlayerAgentId, AgentPoint(source), AgentTick));

        private AgentAppraisal PrepareAgentAppraisal(EncounterMemory memory, out AgentSignalSource source)
        {
            source = new AgentSignalSource();
            var service = new AgentAppraisal(source, memory);
            if (!castingSignal && !patrolAppraisal && !seniorAppraisal && !civilianAppraisal) return service;
            source.Register(castingSignal);
            if (travellerWithTitanSignal) source.Register(travellerWithTitanSignal);
            service.RegisterProfile(patrolAppraisal);
            service.RegisterProfile(seniorAppraisal);
            service.RegisterProfile(civilianAppraisal);
            return service;
        }

        private void BindAgentAppraisal()
        {
            if (!castingSignal) return;
            observerIds = Array.ConvertAll(witnesses, witness => new AgentId(witness.Identity));
            witnessRecords = Array.ConvertAll(witnesses, witness =>
                new AgentRecord(new AgentId(witness.Identity), WitnessAppraisalProfile(witness).Archetype.ContentId));
        }

        internal void RecordAgentCast(string elementId, CastDelivery delivery)
        {
            if (!castingSignal || signals == null) return;
            castExpiresTick = AgentTick + SimulationClock.TicksPerSecond;
            castQualifiers = new[] { elementId, DeliveryTag(delivery) };
        }

        private static string DeliveryTag(CastDelivery delivery) => delivery switch
        {
            CastDelivery.Drawn => "drawn",
            CastDelivery.Aimed => "aimed",
            CastDelivery.Placed => "placed",
            _ => "channelled"
        };

        private string[] ReadCastQualifiers(long tick) => channel != null ? channelQualifiers :
            tick < castExpiresTick ? castQualifiers : null;

        private void StepAgentAppraisal()
        {
            if (observerIds == null) return;
            using var sample = AppraisalMarker.Auto();
            long tick = AgentTick;
            Vector3 position = actor.transform.position;
            var player = AgentPoint(position);
            bool canBeObserved = !recovering && Session.IsField;
            var qualifiers = canBeObserved ? ReadCastQualifiers(tick) : null;
            bool casting = qualifiers != null;
            if (casting)
            {
                castSignalFrame[0] = new AgentSignalValue(castingSignal.Id, 1, qualifiers);
                if (signals.TryPublish(new AgentSignalFrame(PlayerAgentId, player, tick, castSignalFrame)) &&
                    signals.TryRead(PlayerAgentId, tick, out var frame))
                    perceivedCast[0] = new PerceivedSignal(frame.Signals[0], StimulusChannel.Sight);
            }

            for (int i = 0; i < witnesses.Length; i++)
            {
                var witness = witnesses[i];
                var profile = WitnessAppraisalProfile(witness);
                var record = witnessRecords[i];
                if (!canBeObserved || !witness.CanReactToPlayer(Session))
                {
                    AgentScheduler.Poll(tick, record, profile.Archetype.Schedule, AgentDetail.Unloaded);
                    EndPlayerTrack(witness, observerIds[i], tick);
                    continue;
                }
                var detail = WitnessDetail(witness, TravellerSubject);
                if ((AgentScheduler.Poll(tick, record, profile.Archetype.Schedule, detail) & AgentUpdate.Scan) != 0)
                    SamplePlayer(witness, profile, observerIds[i], player, tick, record.nextScanTick + 1);
                ExecutePlayerResponse(witness, i, position, tick);
            }
            appraisal.DiscardBefore(tick);
        }

        private void SamplePlayer(MissionWitnessView witness, AppraisalProfile profile, AgentId observer, AgentWorldPoint player,
            long tick, long expires)
        {
            var observerSubject = WitnessSubject(witness);
            if (travellerWithTitanSignal && Session.Data.titanHp > 0 &&
                (player.Position - Session.Data.titan).sqrMagnitude <= travellerTitanRange * travellerTitanRange)
                missionPerception.Scan(observerSubject, titanSubject, tick, expires);
            missionPerception.Scan(observerSubject, TravellerSubject, tick, expires);
            if (!missionPerception.TryReadActorSample(observerSubject, TravellerSubject, tick,
                    out var perception, out var tags))
            {
                EndPlayerTrack(witness, observer, tick);
                return;
            }
            if (witness.PlayerSightTrack != perception.TrackId) EndPlayerTrack(witness, observer, tick);
            witness.PlayerSightTrack = perception.TrackId;
            var context = new AppraisalContext("stranger", null, null, null, sandbox.WorldHour);
            var previous = witness.PlayerDecision;
            var decision = appraisal.EvaluateAt(tick, PlayerAgentId, AgentPoint(witness.transform.position),
                perception, context, profile, previous.IntentId, tags);
            witness.PlayerDecision = decision;
            if (perception.Signals.Count != 0 && decision.Attitude >= AgentAttitude.Suspicious &&
                previous.Attitude < AgentAttitude.Suspicious)
                RememberPlayer(observer, player, tick, perception.Detection01, tags);
            if (decision.Attitude >= AgentAttitude.Alarmed && previous.Attitude < AgentAttitude.Alarmed)
            {
                if (profile != civilianAppraisal && witness.Physical?.gagged != true)
                    RelayInvestigation(witness, player.Position, Session.Data.clock);
                if (!string.IsNullOrEmpty(decision.DialogueHookId)) Say(GameStrings.Get(decision.DialogueHookId));
            }
            if (decision.IntentId != previous.IntentId) witness.SpokenToPlayer = false;
        }

        private AppraisalProfile WitnessAppraisalProfile(MissionWitnessView witness) => witness.Role switch
        {
            WitnessRole.Guard => patrolAppraisal,
            WitnessRole.SeniorGuard => seniorAppraisal,
            _ => civilianAppraisal
        };

        private void ExecutePlayerResponse(MissionWitnessView witness, int index, Vector3 player, long tick)
        {
            var decision = witness.PlayerDecision;
            Vector3 offset = player - witness.transform.position;
            offset.y = 0;
            float distance = offset.magnitude;
            bool approach = witness.Objective == GuardObjective.Patrol && !WitnessSees(witness, titanSubject, tick) &&
                decision.IntentId == "question" && distance <= ApproachDistance;
            bool flee = witness.Objective != GuardObjective.Report && decision.IntentId is ("panic" or "flee");
            bool attack = witness.Objective != GuardObjective.Report && decision.IntentId == "attack";
            if (flee) StartNpcFlight(witness);
            bool frightened = witness.Physical != null && witness.Physical.fleeUntil > tick;
            witness.SetPlayerIntentMovement(approach || flee || frightened || attack);
            double now = Session.Data.clock;
            if ((flee || frightened) && distance < 20)
            {
                Vector3 away = frightened ? witness.transform.position - witness.Physical.dangerOrigin : -offset;
                away.y = 0;
                witness.ReactToPlayer(witness.transform.position + away.normalized * 8, now, 4.4f);
            }
            float approachDistance = attack ? actor.MeleeTuning.Reach : ConversationDistance;
            if ((approach || attack) && distance > approachDistance && witness.ActionGate.Kind == ActionKind.None)
                witness.ReactToPlayer(player, now, attack ? 4.4f : 2.4f);
            if (attack && distance <= approachDistance && tick >= witness.NextPlayerAttack)
                ApplyWitnessAttack(witness, player, tick);
            if (distance > ConversationDistance || witness.SpokenToPlayer || witness.Physical?.gagged == true ||
                string.IsNullOrEmpty(decision.DialogueHookId) ||
                decision.Attitude >= AgentAttitude.Alarmed) return;
            witness.SpokenToPlayer = true;
            if (!RaiseWitnessDialogue(witness, decision.DialogueHookId))
                Say(GameStrings.Get(decision.DialogueHookId));
            RememberPlayer(observerIds[index], AgentPoint(player), tick, 1, TravellerDescription);
        }

        private void ApplyWitnessAttack(MissionWitnessView witness, Vector3 player, long tick)
        {
            if (!WitnessSees(witness, TravellerSubject, tick)) return;
            if (witness.ActionGate.Kind != ActionKind.None) return;
            Vector3 direction = player - witness.transform.position;
            float yaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            witness.transform.rotation = Quaternion.Euler(0, yaw, 0);
            if (TrySubmitPunch(WitnessSubject(witness), ++sessionExecution, yaw))
                witness.NextPlayerAttack = tick + Mathf.CeilToInt(tuning.attackInterval * SimulationClock.TicksPerSecond);
        }

        private void EndPlayerTrack(MissionWitnessView witness, AgentId observer, long tick)
        {
            if (witness.PlayerSightTrack != null) appraisal.EndPerception(observer, witness.PlayerSightTrack, tick);
            witness.PlayerSightTrack = null;
            witness.PlayerDecision = default;
            witness.SpokenToPlayer = false;
            witness.SetPlayerIntentMovement(false);
        }

        private AgentWorldPoint AgentPoint(Vector3 point) => new(tuning.Layout ? tuning.Layout.ContentId : "sandbox", point);

        private void RememberPlayer(AgentId observer, AgentWorldPoint location, long tick, float confidence, IReadOnlyList<string> tags) =>
            encounterMemory.RecordFirsthand(new AgentEncounter($"encounter:{observer}:{tick}", observer, default, location,
                tick, tick + 300L * SimulationClock.TicksPerSecond, confidence, tags));
    }
}
