using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MochiGrove.Agents.Runtime;
using MochiGrove.Gameplay.Runtime.Timing;
using MochiGrove.TitanMission.Runtime;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    internal sealed class SandboxInformation : IReportChannelWorld
    {
        internal const string CommandSite = "route-command";
        internal const string Unit = "sandbox-route";
        private const string TitanEvidence = "the-blue-sighting";
        private const string BodyDiscovery = "body-discovery";
        internal static readonly AgentId Commander = new(CommandSite);
        private static readonly AgentId TheBlue = new("the-blue");
        private readonly MissionSession mission;
        private readonly Dictionary<string, MissionWitnessView> views;
        private readonly Dictionary<string, WitnessSchedule> routes;
        private readonly AgentReportDelivery delivery;
        private readonly AgentCommand command;
        private readonly ReportChannel handoff;
        private readonly int retentionTicks;
        private readonly Dictionary<string, WitnessFact> pendingBodyReports = new(StringComparer.Ordinal);
        private readonly HashSet<string> legacySightings = new(StringComparer.Ordinal);
        private readonly EncounterMemory memory;
        internal event Action<ReportReceipt> CheckInReceived;
        internal event Action<ReportReceipt> CivilianReportReceived;
        internal BodyEvidenceStore Bodies { get; }
        internal IAgentCommand Command => command;
        private long Tick => At(mission.Data.clock);

        internal SandboxInformation(MissionSession mission, MissionWitnessView[] witnesses, SearchPolicy policy,
            ReportChannel handoff, EncounterMemory memory, AgentMissionCheckpoint checkpoint)
        {
            this.mission = mission;
            this.handoff = handoff;
            this.memory = memory;
            if (!float.IsFinite(handoff.CheckInRangeMeters) || handoff.CheckInRangeMeters < 0)
                throw new InvalidOperationException("Check-in range must be finite and nonnegative.");
            retentionTicks = handoff.LifetimeTicks;
            views = witnesses.ToDictionary(view => view.Identity, StringComparer.Ordinal);
            routes = mission.Tuning.witnesses.ToDictionary(route => route.id, StringComparer.Ordinal);
            var nodes = new[] { new CommandNode(CommandSite, Commander, CommandSite, new[] { Unit }) };
            var channels = new[] { handoff };
            var saved = checkpoint?.information;
            bool legacy = checkpoint == null || checkpoint.version == 0;
            if (!legacy && (saved == null || saved.commandVersion == 0))
                throw new InvalidDataException("Missing sandbox information checkpoint.");
            var commandSnapshot = legacy ? null : saved.ToCommand();
            var deliverySnapshot = legacy ? null : saved.ToDelivery();
            if (!legacy) ValidateBindings(commandSnapshot, deliverySnapshot);
            command = legacy ? new AgentCommand(policy, nodes, Eligible, Secured, ResolveArea) :
                AgentCommand.Restore(commandSnapshot, policy, nodes, Eligible, Secured, ResolveArea);
            delivery = legacy ? new AgentReportDelivery(this, channels) :
                AgentReportDelivery.Restore(deliverySnapshot, this, channels);
            var savedBodies = checkpoint?.bodies;
            Bodies = savedBodies == null ? new BodyEvidenceStore() : BodyEvidenceStore.Restore(
                new BodyEvidenceSnapshot { Bodies = Array.ConvertAll(savedBodies, body => body.ToRecord()) });
            mission.AgentInformationOwnsSearch = true;
            if (legacy) ReconstructLegacyHistory();
            else
            {
                foreach (string id in saved.unreportedBodies)
                {
                    var body = mission.Fact(id);
                    if (body == null || body.bodyFoundAt < 0 || body.bodyReportedAt >= 0 ||
                        mission.Fact(body.bodyFoundBy)?.diedAt != -1 || !pendingBodyReports.TryAdd(body.bodyFoundBy, body))
                        throw new InvalidDataException("Invalid pending body report.");
                }
                foreach (string id in saved.legacySightings)
                {
                    var fact = mission.Fact(id);
                    if (fact == null || fact.seenAt < 0 || fact.hasConfirmedPosition || !legacySightings.Add(id))
                        throw new InvalidDataException("Invalid legacy witness history.");
                }
            }
        }

        private bool Eligible(AgentId witness, long tick) =>
            routes.TryGetValue(witness.Value, out var route) && route.Military;

        private bool Secured(SecureEscapeFact escape) =>
            mission.Fact(escape.Sighting.Observer.Value)?.escapedAt == mission.Data.clock;

        private static string ResolveArea(RoutineCheckIn checkIn) => Area(checkIn.AssignedArea.Position);

        private void ValidateBindings(AgentCommandSnapshot decisions, ReportDeliverySnapshot reports)
        {
            if (decisions.Deaths.Any(value => !views.ContainsKey(value.Deceased.Value) ||
                    value.Location.RegionId != mission.TraceRegion || value.UnitId != Unit) ||
                decisions.CasualtyProof.Any(value => !views.ContainsKey(value.Evidence.Observer.Value) ||
                    value.Evidence.Location.RegionId != mission.TraceRegion) ||
                decisions.FirsthandSightings.Any(value => !Eligible(value.Observer, value.ObservedTick) ||
                    value.Location.RegionId != mission.TraceRegion) ||
                decisions.MissedCheckIns.Any(value => !Eligible(value.Actor, value.MissedTick) ||
                    value.AssignedArea.RegionId != mission.TraceRegion) ||
                decisions.Orders.Any(value => value.BelievedArea.RegionId != mission.TraceRegion) ||
                reports.Reports.Any(value => !views.ContainsKey(value.OriginalObserver.Value)) ||
                reports.Pending.Any(value => !BoundDelivery(value.Delivery) || mission.Fact(value.Delivery.Sender.Value).diedAt >= 0) ||
                reports.Receipts.Any(value => !BoundDelivery(value.Delivery)) ||
                decisions.Receipts.Any(value => !BoundDelivery(value.Receipt.Delivery)))
                throw new InvalidDataException("Saved reports or search orders refer to unknown sandbox bindings.");
        }

        private bool BoundDelivery(ReportDelivery message) => message.Recipient.Equals(Commander) &&
            views.ContainsKey(message.Sender.Value) && message.ChannelId == handoff.Id;

        private void ReconstructLegacyHistory()
        {
            foreach (var fact in mission.Data.witnesses.OrderBy(fact => fact.diedAt).ThenBy(fact => fact.id, StringComparer.Ordinal))
            {
                if (fact.hasConfirmedPosition && routes[fact.id].Military)
                    command.RecordFirsthandSighting(TitanSighting(fact));
                if (fact.seenAt >= 0 && !fact.hasConfirmedPosition && fact.reportedAt < 0 && fact.diedAt < 0)
                    legacySightings.Add(fact.id);
                if (fact.diedAt >= 0) RecordDeath(fact);
                if (fact.bodyFoundAt >= 0 && fact.bodyReportedAt < 0 &&
                    mission.Fact(fact.bodyFoundBy)?.diedAt < 0 && fact.discoveryPosition != default)
                {
                    RecordBodyObservation(fact, fact.bodyFoundBy);
                    pendingBodyReports.TryAdd(fact.bodyFoundBy, fact);
                }
            }
        }

        internal AgentInformationSave Capture()
        {
            var snapshot = new AgentInformationSave(command.CaptureSnapshot(), delivery.CaptureSnapshot(),
                pendingBodyReports.Values.Select(fact => fact.id).OrderBy(id => id, StringComparer.Ordinal).ToArray());
            snapshot.legacySightings = legacySightings.OrderBy(id => id, StringComparer.Ordinal).ToArray();
            for (int i = 0; i < snapshot.inTransit.Length; i++)
                snapshot.inTransit[i].position = views[snapshot.inTransit[i].delivery.sender].transform.position;
            return snapshot;
        }

        internal void Listen()
        {
            delivery.Received += Receive;
            command.SearchDeployed += Deploy;
        }

        internal void RestoreCourierPositions(AgentInformationSave saved)
        {
            if (saved?.inTransit == null) return;
            foreach (var transit in saved.inTransit)
            {
                views[transit.delivery.sender].transform.position = transit.position;
            }
        }

        internal void Close()
        {
            delivery.Received -= Receive;
            command.SearchDeployed -= Deploy;
        }

        internal void ObserveTitan(string witness, Vector3? observedPosition = null)
        {
            if (!mission.Witness(witness)) return;
            var fact = mission.Fact(witness);
            fact.hasConfirmedPosition = true;
            fact.confirmedPosition = observedPosition ?? mission.Data.titan;
            if (routes[witness].Military) command.RecordFirsthandSighting(TitanSighting(fact));
        }

        internal void SecureEscape(string witness)
        {
            if (!mission.Escape(witness)) return;
            var fact = mission.Fact(witness);
            if (fact.hasConfirmedPosition)
                command.RecordSecureEscape(new SecureEscapeFact("escape:" + witness, TitanSighting(fact), CommandSite, Tick));
            else if (legacySightings.Contains(witness)) mission.StartSearch(MissionCause.GuardEscape, witness);
        }

        internal bool HasBodyReport(string witness) => pendingBodyReports.ContainsKey(witness);
        internal bool CanFindMoreEvidence(string witness) =>
            !pendingBodyReports.ContainsKey(witness) && mission.Fact(witness).seenAt < 0;

        internal void ScanDeaths()
        {
            foreach (var fact in mission.Data.witnesses)
                if (fact.diedAt >= 0 && !Bodies.TryGetBody(BodyId(fact.id), out _)) RecordDeath(fact);
        }

        internal void Step()
        {
            delivery.Step(Tick);
            command.Step(Tick);
        }

        internal void RecordMissedCheckIn(in RoutineCheckIn checkIn) => command.RecordMissedCheckIn(checkIn);

        internal void DeliverReports() => delivery.Step(Tick);

        internal void QueueCheckIn(in RoutineCheckIn checkIn)
        {
            string id = checkIn.CheckInId;
            var report = new AgentReport(id, checkIn.Actor, null, null, id, Tick, checkIn.DueTick + 1);
            delivery.TryQueue(new ReportDelivery(id + ":handoff", report, handoff.Id, checkIn.Actor, Commander, Tick, null));
        }

        private void RecordDeath(WitnessFact fact)
        {
            var id = new AgentId(fact.id);
            var location = Point(fact.bodyPosition);
            string bodyId = BodyId(fact.id);
            var casualty = new CasualtyFact(DeathId(fact.id), id, Unit, Area(fact.bodyPosition), bodyId, location, At(fact.diedAt));
            command.RecordCasualty(casualty);
            if (!Bodies.TryGetBody(bodyId, out _))
            {
                var rotation = Quaternion.Euler(0, views[fact.id].transform.eulerAngles.y, 90);
                Bodies.TryCreateBody(casualty, new BodyEvidence(bodyId, id, location, rotation, 55,
                    "intact", "loot:" + bodyId, BodyDisposition.AtRest, default, null, 0));
            }
            delivery.CancelCourier(id);
            pendingBodyReports.Remove(fact.id);
            legacySightings.Remove(fact.id);
        }

        internal bool DiscoverBody(in BodyEvidence body, string finder, Vector3 perceivedPosition)
        {
            if (pendingBodyReports.ContainsKey(finder) || !mission.DiscoverBody(body.Deceased.Value, finder)) return false;
            var fact = mission.Fact(body.Deceased.Value);
            fact.discoveryPosition = perceivedPosition;
            if (!RecordBodyObservation(fact, finder)) return false;
            pendingBodyReports.Add(finder, fact);
            return true;
        }

        private bool RecordBodyObservation(WitnessFact fact, string finder) => command.RecordCasualtyObservation(
            new CasualtyObservation(DeathId(fact.id), DiscoverReading(fact, new AgentId(finder))));

        internal bool DeliverAtHome(string witness, bool titan)
        {
            var id = new AgentId(witness);
            if (titan)
            {
                var fact = mission.Fact(witness);
                mission.Arrived(witness);
                if (fact.hasConfirmedPosition) return Queue("sighting:" + witness, id, TitanSighting(fact));
                if (!legacySightings.Remove(witness)) return false;
                if (mission.Report(witness) && routes[witness].Military) mission.StartSearch(MissionCause.GuardReport, witness);
                return true;
            }
            return pendingBodyReports.TryGetValue(witness, out var body) &&
                Queue("discovery:" + body.id, id, DiscoverReading(body, id));
        }

        private bool Queue(string reportId, AgentId sender, AgentEvidence evidence)
        {
            long tick = Tick;
            var report = new AgentReport(reportId, sender, evidence, null, null, tick, tick + retentionTicks);
            return delivery.TryQueue(new ReportDelivery(reportId + ":handoff", report, handoff.Id, sender, Commander, tick, null));
        }

        private void Receive(ReportReceipt receipt)
        {
            if (receipt.Delivery.Report.CheckInId != null)
            {
                CheckInReceived?.Invoke(receipt);
                return;
            }
            var sender = receipt.Delivery.Sender.Value;
            if (receipt.Delivery.Report.Evidence is { Kind: AgentEvidenceKind.ConfirmedSighting }) mission.Report(sender);
            else if (pendingBodyReports.Remove(sender, out var fact)) fact.bodyReportedAt = mission.Data.clock;
            command.AcceptReceipt(CommandSite, receipt);
            memory?.AcceptReport(receipt);
            if (!routes[sender].Military) CivilianReportReceived?.Invoke(receipt);
        }

        private void Deploy(SearchOrder order)
        {
            if (mission.SearchActive) return;
            MissionCause cause;
            string source;
            if (command.TryGetSecureEscape(order.TriggerId, out var escape))
            {
                cause = MissionCause.GuardEscape;
                source = escape.Sighting.Observer.Value;
            }
            else if (command.TryGetReceipt(order.TriggerId, out var receipt) &&
                receipt.Delivery.Report.Evidence is AgentEvidence evidence &&
                evidence.Kind == AgentEvidenceKind.ConfirmedSighting)
            {
                cause = MissionCause.GuardReport;
                source = evidence.Observer.Value;
            }
            else if (command.TryGetCasualty(order.IncidentId, out var casualty))
            {
                source = command.TryGetReceipt(order.TriggerId, out receipt) &&
                    receipt.Delivery.Report.Evidence is AgentEvidence discovery &&
                    discovery.ObservationId.StartsWith("body-sighting:", StringComparison.Ordinal)
                    ? discovery.ObservationId.Substring("body-sighting:".Length) : casualty.Deceased.Value;
                cause = receipt.Delivery.Report.Evidence.HasValue ? MissionCause.CasualtyReport : MissionCause.MassCasualties;
            }
            else throw new InvalidOperationException("The search order has no recorded trigger.");
            mission.DeploySearch(order, cause, source);
        }

        public bool CanSend(in ReportDelivery message, ReportChannel channel, long tick) => AtHandoff(message, channel);
        public bool CanReceive(in ReportDelivery message, ReportChannel channel, long tick) => AtHandoff(message, channel);

        private bool AtHandoff(in ReportDelivery message, ReportChannel channel)
        {
            string id = message.Sender.Value;
            if (!message.Recipient.Equals(Commander) || !views.TryGetValue(id, out var view) || mission.Fact(id).diedAt >= 0 ||
                view.Physical is { } condition && (condition.wakeAt >= 0 || condition.bound || condition.gagged))
                return false;
            var route = routes[id];
            if (message.Report.CheckInId != null)
                return view.Presence && (view.transform.position - route.post).sqrMagnitude <
                    channel.CheckInRangeMeters * channel.CheckInRangeMeters;
            var delta = view.transform.position - route.home;
            delta.y = 0;
            return delta.sqrMagnitude <= channel.RangeMeters * channel.RangeMeters;
        }

        private AgentEvidence TitanSighting(WitnessFact fact) => new("titan:" + fact.id, AgentEvidenceKind.ConfirmedSighting,
            TitanEvidence, new AgentId(fact.id), TheBlue, Point(fact.confirmedPosition), 0, StimulusChannel.Sight, 1,
            At(fact.seenAt), At(fact.seenAt) + retentionTicks);

        private AgentEvidence DiscoverReading(WitnessFact fact, AgentId observer) => new("body-sighting:" + fact.id,
            AgentEvidenceKind.IndirectClue, BodyDiscovery, observer, default, Point(fact.discoveryPosition), 0,
            StimulusChannel.Sight, 1, At(fact.bodyFoundAt), At(fact.bodyFoundAt) + retentionTicks);

        internal AgentWorldPoint Point(Vector3 point) => new(mission.TraceRegion, point);
        internal static string BodyId(string id) => "body:" + id;
        private static string DeathId(string id) => "death:" + id;
        private static long At(double time) => (long)Math.Round(time * SimulationClock.TicksPerSecond);
        internal static string Area(Vector3 point) => FormattableString.Invariant(
            $"route-area:{Mathf.FloorToInt(point.x / 100)}:{Mathf.FloorToInt(point.z / 100)}");
    }
}
