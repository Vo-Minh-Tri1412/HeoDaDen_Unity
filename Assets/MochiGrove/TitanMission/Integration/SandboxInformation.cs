using System;
using System.Collections.Generic;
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
        private readonly EncounterMemory memory;
        internal event Action<ReportReceipt> CheckInReceived;
        internal BodyEvidenceStore Bodies { get; }
        internal IAgentCommand Command => command;
        private long Tick => At(mission.Data.clock);

        internal SandboxInformation(MissionSession mission, MissionWitnessView[] witnesses, SearchPolicy policy,
            ReportChannel handoff, EncounterMemory memory, AgentBodySave[] savedBodies)
        {
            this.mission = mission;
            this.handoff = handoff;
            this.memory = memory;
            retentionTicks = handoff.LifetimeTicks;
            views = witnesses.ToDictionary(view => view.Identity, StringComparer.Ordinal);
            routes = mission.Tuning.witnesses.ToDictionary(route => route.id, StringComparer.Ordinal);
            command = new AgentCommand(policy, new[] { new CommandNode(CommandSite, Commander, CommandSite, new[] { Unit }) },
                (witness, tick) => routes.TryGetValue(witness.Value, out var route) && route.Military,
                escape => mission.Fact(escape.Sighting.Observer.Value)?.escapedAt == mission.Data.clock,
                checkIn => Area(checkIn.AssignedArea.Position));
            delivery = new AgentReportDelivery(this, new[] { handoff });
            delivery.Received += Receive;
            command.SearchDeployed += Deploy;
            Bodies = savedBodies == null ? new BodyEvidenceStore() : BodyEvidenceStore.Restore(
                new BodyEvidenceSnapshot { Bodies = Array.ConvertAll(savedBodies, body => body.ToRecord()) });
            mission.AgentInformationOwnsSearch = true;
            foreach (var fact in mission.Data.witnesses.OrderBy(fact => fact.diedAt).ThenBy(fact => fact.id, StringComparer.Ordinal))
            {
                if (fact.hasConfirmedPosition && routes[fact.id].Military)
                    command.RecordFirsthandSighting(TitanSighting(fact));
                if (fact.diedAt >= 0) RecordDeath(fact);
                if (fact.bodyFoundAt >= 0 && fact.bodyReportedAt < 0 &&
                    mission.Fact(fact.bodyFoundBy)?.diedAt < 0 && fact.discoveryPosition != default)
                {
                    RecordBodyObservation(fact, fact.bodyFoundBy);
                    pendingBodyReports.TryAdd(fact.bodyFoundBy, fact);
                }
            }
        }

        internal void Close()
        {
            delivery.Received -= Receive;
            command.SearchDeployed -= Deploy;
        }

        internal void ObserveTitan(string witness)
        {
            if (!mission.Witness(witness)) return;
            var fact = mission.Fact(witness);
            fact.hasConfirmedPosition = true;
            fact.confirmedPosition = mission.Data.titan;
            if (routes[witness].Military) command.RecordFirsthandSighting(TitanSighting(fact));
        }

        internal void SecureEscape(string witness)
        {
            if (!mission.Escape(witness)) return;
            var fact = mission.Fact(witness);
            if (fact.hasConfirmedPosition)
                command.RecordSecureEscape(new SecureEscapeFact("escape:" + witness, TitanSighting(fact), CommandSite, Tick));
            else mission.StartSearch(MissionCause.GuardEscape, witness); // Validated pending sighting from a pre-Wave 1 checkpoint.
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
                if (!fact.hasConfirmedPosition)
                {
                    if (mission.Report(witness) && routes[witness].Military) mission.StartSearch(MissionCause.GuardReport, witness);
                    return true;
                }
                return Queue("sighting:" + witness, id, TitanSighting(fact));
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
            var reportId = receipt.Delivery.Report.ReportId;
            var sender = receipt.Delivery.Sender.Value;
            if (reportId.StartsWith("sighting:", StringComparison.Ordinal)) mission.Report(sender);
            else if (pendingBodyReports.Remove(sender, out var fact)) fact.bodyReportedAt = mission.Data.clock;
            command.AcceptReceipt(CommandSite, receipt);
            memory?.AcceptReport(receipt);
        }

        private void Deploy(SearchOrder order)
        {
            if (mission.SearchActive) return;
            string trigger = order.TriggerId;
            MissionCause cause;
            string source;
            if (trigger.StartsWith("escape:", StringComparison.Ordinal))
            {
                cause = MissionCause.GuardEscape;
                source = trigger.Substring("escape:".Length);
            }
            else if (trigger.StartsWith("sighting:", StringComparison.Ordinal))
            {
                cause = MissionCause.GuardReport;
                source = trigger.Substring("sighting:".Length, trigger.Length - "sighting:".Length - ":handoff".Length);
            }
            else
            {
                source = order.IncidentId.Substring("death:".Length);
                if (!trigger.StartsWith("discovery:", StringComparison.Ordinal))
                    cause = MissionCause.MassCasualties;
                else
                {
                    cause = MissionCause.CasualtyReport;
                    source = trigger.Substring("discovery:".Length, trigger.Length - "discovery:".Length - ":handoff".Length);
                }
            }
            mission.Data.searchTriggerTick = order.TriggerTick;
            mission.Data.searchDecisionTick = order.DecisionTick;
            mission.Data.searchDeploymentTick = order.DeployTick;
            mission.StartSearch(cause, source);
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
                return view.Presence && (view.transform.position - route.post).sqrMagnitude < 4;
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
