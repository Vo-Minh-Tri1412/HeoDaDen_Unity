using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MochiGrove.Agents.Runtime;
using MochiGrove.Agents.Runtime.Letters.Transport;
using MochiGrove.Gameplay.Runtime.Input;
using MochiGrove.Gameplay.Runtime.Interaction;
using MochiGrove.Gameplay.Runtime.Localization;
using MochiGrove.Gameplay.Runtime.Timing;
using MochiGrove.PlayerFoundation.Contracts;
using MochiGrove.PlayerMap.Runtime;
using MochiGrove.PlayerMap.Runtime.Knowledge;
using MochiGrove.PlayerUI;
using MochiGrove.TitanMission.Runtime;
using Unity.Profiling;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    public sealed partial class TitanMissionHost
    {
        internal static readonly ProfilerMarker KnowledgeMarker = new("MochiGrove.Sandbox.Knowledge");
        [SerializeField] private SandboxRoutineDisclosure patrolDisclosure;
        private PlayerKnowledge knowledge;
        private bool patrolDisclosureRead;
        internal IPlayerKnowledgeRead PlayerKnowledgeRead => knowledge;
        private PlayerActing acting;
        private CornerNotifications cornerNotices;
        internal CornerNotifications IncidentNotices => cornerNotices;
        private IDisposable actingInput;
        private readonly Dictionary<string, KnowledgeSightSample> knowledgeSight = new(StringComparer.Ordinal);
        private readonly List<ScoutOrbPacket> knowledgePackets = new(1);

        // TODO(author): sandbox disclosure labels and retention tuning.
        private static readonly KnowledgeKindDefinition[] KnowledgeKinds =
        {
            new("titan", "map.knowledge.titan", MapAffiliation.Titan, MapIcon.Animal, "titan", true, 1800, 7200, 1, 150),
            new("guard", "map.knowledge.guard", MapAffiliation.Guard, MapIcon.Person, "guard", true, 1800, 7200, 1, 150),
            new("egg", "map.knowledge.egg", MapAffiliation.Titan, MapIcon.Trace, "egg", false, 1800, 7200, 0, 150),
            new("scout", "map.knowledge.scout", MapAffiliation.Ally, MapIcon.Area, "scout", false, 1800, 7200, 0, 150)
        };

        private static PlayerKnowledge PrepareKnowledge(MissionSession mission, AgentMissionCheckpoint saved,
            string attempt, long tick)
        {
            string recipient = PlayerAgentId.Value;
            if (saved?.knowledge != null)
            {
                var entries = new List<KnowledgeEntry>(saved.knowledge.Length);
                var samples = new Dictionary<string, KnowledgeSightSample>(StringComparer.Ordinal);
                foreach (var row in saved.knowledge)
                {
                    if (row == null || row.region != mission.TraceRegion ||
                        !Array.Exists(KnowledgeKinds, kind => kind.Id == row.kind) ||
                        row.source is not (KnowledgeSource.Legacy or KnowledgeSource.Direct or
                            KnowledgeSource.ScoutSensor or KnowledgeSource.DeliveredReport or KnowledgeSource.LearnedRoutine))
                        throw new InvalidDataException("Invalid sandbox knowledge record.");
                    entries.Add(row.Entry());
                    if (row.lastObserved >= 0 && !samples.TryAdd(row.origin, row.LastSight()))
                        throw new InvalidDataException("Duplicate sandbox knowledge sight sample.");
                }
                var snapshot = new KnowledgeSnapshot(KnowledgeSnapshot.CurrentVersion, attempt, recipient, tick, entries, samples);
                if (!PlayerKnowledge.TryRestore(snapshot, attempt, recipient, tick, KnowledgeKinds, out var restored))
                    throw new InvalidDataException("Invalid sandbox knowledge checkpoint.");
                return restored;
            }

            var legacy = new PlayerKnowledge(attempt, recipient, KnowledgeKinds);
            foreach (var observation in mission.Data.sandbox.observations)
            {
                long observed = (long)Math.Round(observation.observedAt * SimulationClock.TicksPerSecond);
                var area = new KnownArea(mission.TraceRegion, observation.position, 0,
                    observation.hasHeading ? observation.heading : null);
                legacy.Record(new KnowledgeEntry("legacy:" + observation.id, Kind(observation.kind), observation.id,
                    null, null, null, null, KnowledgeSource.Legacy, observed, observed, 1, 1, area, null), tick);
            }
            return legacy;
        }

        private SandboxKnowledgeSave[] CaptureKnowledge()
        {
            var snapshot = knowledge.Capture(AgentTick);
            var written = new HashSet<string>(StringComparer.Ordinal);
            return snapshot.Entries.Select(entry => new SandboxKnowledgeSave(entry,
                entry.OriginId != null && written.Add(entry.OriginId) &&
                snapshot.LastSight.TryGetValue(entry.OriginId, out var sample) ? sample : null)).ToArray();
        }

        private void BindKnowledge()
        {
            acting = new PlayerActing(new[]
            {
                // TODO(author): performance duration and available reactions.
                new ActingReactionDefinition("frightened", "map.acting.frightened", "acting", "frightened", 300)
            });
            patrolDisclosureRead = patrolDisclosure != null && agentCheckpoint?.knowledge != null &&
                Array.Exists(agentCheckpoint.knowledge, row => row.id == patrolDisclosure.Id);
            cornerNotices = new CornerNotifications(agentCheckpoint == null ? null : AgentTick);
            if (information != null) information.CivilianReportReceived += ShowCivilianReport;
            if (agentCheckpoint?.knowledge == null && tabbyState?.receivedTick >= 0)
                RecordTabbyKnowledge(tabbyState.packetId, tabbyState.receivedTick);
        }

        internal void AddPatrolDisclosureInteraction(List<WorldInteraction> actions)
        {
            if (patrolDisclosure == null || patrolDisclosure.RegionId != Session.TraceRegion ||
                string.IsNullOrWhiteSpace(patrolDisclosure.Id)) return;
            actions.Add(new WorldInteraction("knowledge.patrol", "interact.learn_patrol",
                () => DisclosureSpeaker() is { } speaker ? speaker.transform.position : null, LearnPatrolDisclosure));
        }

        private MissionWitnessView DisclosureSpeaker()
        {
            if (patrolDisclosureRead || patrolDisclosure == null || patrolDisclosure.RegionId != Session.TraceRegion || recovering ||
                !perceptionWitnesses.TryGetValue(new AgentId(patrolDisclosure.SourceId), out var witness) ||
                !witness.CanReactToPlayer(Session) || witness.Physical?.gagged == true ||
                witness.PlayerDecision.Attitude >= AgentAttitude.Alarmed)
                return null;
            return WitnessSees(witness, TravellerSubject, AgentTick) ? witness : null;
        }

        internal bool LearnPatrolDisclosure()
        {
            var speaker = DisclosureSpeaker();
            if (!speaker || (speaker.transform.position - actor.transform.position).sqrMagnitude > ContainerReach * ContainerReach)
                return false;
            long tick = AgentTick;
            if (routines == null || patrolDisclosure.StartMinute == patrolDisclosure.EndMinute ||
                patrolDisclosure.StartMinute is < 0 or >= 1440 || patrolDisclosure.EndMinute is < 0 or >= 1440)
                return false;
            var window = new KnownRoutineWindow(patrolDisclosure.Id, patrolDisclosure.Edition, null,
                patrolDisclosure.RoutineId, patrolDisclosure.BlockId, patrolDisclosure.Id,
                patrolDisclosure.StartMinute, patrolDisclosure.EndMinute);
            var route = new KnownRouteSegment(patrolDisclosure.Points);
            var area = new KnownArea(Session.TraceRegion, route.Points[0], 0, null);
            var entry = new KnowledgeEntry(patrolDisclosure.Id, "guard", null,
                speaker.Identity, null, null, null, KnowledgeSource.LearnedRoutine, null, tick, 1, 1, area, window,
                new KnowledgeDetails(nameKey: "map.knowledge.patrol", route: route));
            var learning = new LearnedRoutine(PlayerAgentId, new AgentId(patrolDisclosure.SubjectId),
                patrolDisclosure.RoutineId, patrolDisclosure.BlockId, new AgentId(speaker.Identity), tick);
            if (!routines.RecordLearning(learning)) return false;
            patrolDisclosureRead = knowledge.Record(entry, tick) == KnowledgeRecordResult.Recorded;
            if (patrolDisclosureRead) Say(GameStrings.Get("map.knowledge.patrol_learned"));
            return patrolDisclosureRead;
        }

        private void BindKnowledgeView()
        {
            if (foundationView is not PlayerUiView playerUi) return;
            playerUi.BindKnowledge(new PlayerKnowledgeMap(knowledge, GameStrings.Get),
                new ScoutOrbMap(attemptId, PlayerAgentId.Value, TabbyId.Value), cornerNotices, acting,
                () => AgentTick, () => Mathf.Clamp((int)(sandbox.WorldHour * 60), 0, 1439),
                knowledgeSight, knowledgePackets,
                (region, point) => region == Session.TraceRegion ? Map.WorldToUv(point) : null,
                tick => TimeSpan.FromSeconds(tick * SimulationClock.StepSeconds).ToString(@"hh\:mm\:ss"),
                ReadTabbyLetter, CanAct);
        }

        private void BeginKnowledgeSight() => knowledgeSight.Clear();

        private void RecordKnowledgeSight(string id, SandboxObservationKind kind, Vector3 point, float? heading)
        {
            using var profile = KnowledgeMarker.Auto();
            long tick = AgentTick;
            var area = new KnownArea(Session.TraceRegion, point, 0, heading);
            var sample = new KnowledgeSightSample(tick, area);
            var source = sandbox.Orb.Active ? KnowledgeSource.ScoutSensor : KnowledgeSource.Direct;
            var entry = new KnowledgeEntry(source + ":" + id, Kind(kind), id, PlayerAgentId.Value, id,
                null, null, source, tick, tick, 1, 1, area, null);
            knowledge.Record(entry, tick);
            knowledge.RememberSight(id, sample, tick);
            knowledgeSight[id] = sample;
        }

        private static string Kind(SandboxObservationKind kind) => kind switch
        {
            SandboxObservationKind.TheBlue => "titan",
            SandboxObservationKind.Guard => "guard",
            _ => "egg"
        };

        private void RecordTabbyKnowledge(string report, long received)
        {
            var receipt = new CommittedScoutReceipt(attemptId, report, PlayerAgentId.Value, true, received);
            var entry = new KnowledgeEntry("orb:" + report, "scout", null, TabbyId.Value, report, report,
                "map.tabby_delivered", KnowledgeSource.DeliveredReport, tabbyState.observedTick,
                received, 1, 1, new KnownArea(Session.TraceRegion, tabbyState.reportAt, 0, null), null);
            knowledge.RecordReceipt(receipt, entry, AgentTick);
        }

        private void ReadKnowledgePackets()
        {
            knowledgePackets.Clear();
            if (tabbyState?.packetId is not string packet) return;
            var area = (KnownArea?)null;
            long sent = tabbyState.observedTick;
            long statusTick = sent;
            long? eta = null;
            var status = ScoutOrbPacketStatus.InTransit;
            if (tabbyState.receivedTick >= 0)
            {
                status = ScoutOrbPacketStatus.Delivered;
                statusTick = tabbyState.receivedTick;
            }
            else if (tabbyState.packetLost)
            {
                status = ScoutOrbPacketStatus.Lost;
                statusTick = tabbyState.lostTick;
            }
            else if (tabbyOrb.TryRead(packet, TravellerSubject, out var flight))
            {
                if (!flight.SentTick.HasValue && flight.Status == OrbTransitStatus.Queued) return;
                sent = flight.SentTick ?? sent;
                statusTick = Math.Max(sent, flight.StatusTick);
                eta = flight.EstimatedArrivalTick;
                if (flight.Status == OrbTransitStatus.Lost) status = ScoutOrbPacketStatus.Lost;
                if (flight.DisclosedPosition is { } disclosed)
                    area = new KnownArea(disclosed.RegionId, disclosed.Position, 0, null);
            }
            else if (AgentTick >= tabbyState.expiresTick)
            {
                status = ScoutOrbPacketStatus.Lost;
                statusTick = tabbyState.expiresTick;
            }
            else return;
            knowledgePackets.Add(new ScoutOrbPacket(attemptId, packet, TabbyId.Value, PlayerAgentId.Value,
                status, sent, statusTick, eta, area));
        }

        private (string TitleKey, string BodyKey) ReadTabbyLetter(string report)
        {
            if (tabbyState?.packetId != report || tabbyState.receivedTick < 0) return default;
            return ("map.tabby_packet", "map.knowledge.tabby_letter");
        }

        private void ShowCivilianReport(ReportReceipt receipt)
        {
            cornerNotices.Record(new CornerNotice(receipt.Delivery.DeliveryId,
                CornerNotifications.CivilianReportedToGuardsKey, receipt.ReceivedTick, 360), AgentTick);
        }

        private bool CanAct() => Ready && !EggAttemptEnded && !recovering && !TradeOpen && !ShellPaused &&
            panel == PlayerPanel.None && !sandbox.Orb.Active && !actor.Interaction.IsCapturing;

        internal void ToggleActing(string control)
        {
            if (foundationView is not PlayerUiView playerUi) return;
            playerUi.ToggleActing(control);
            if (acting.PaletteOpen && actingInput == null) actingInput = modes.Acquire(InputMode.UI);
            SyncActingInput();
        }

        private void CloseActing()
        {
            if (foundationView is PlayerUiView playerUi) playerUi.CloseActing();
            SyncActingInput();
        }

        private void SyncActingInput()
        {
            if (acting?.PaletteOpen == true || actingInput == null) return;
            actingInput.Dispose();
            actingInput = null;
        }
    }
}
