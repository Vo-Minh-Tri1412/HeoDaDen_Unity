using System;
using System.Collections.Generic;

namespace MochiGrove.Agents.Runtime
{
    public sealed class AgentCommand : IAgentCommand
    {
        private readonly Dictionary<string, CommandNode> nodes = new(StringComparer.Ordinal);
        private readonly int massCount;
        private readonly int incidentWindow;
        private readonly int reportWindow;
        private readonly int deployDelay;
        private readonly float minimumConfidence;
        private readonly HashSet<string> sightingTypes;
        private readonly HashSet<string> casualtyTypes;
        private readonly Func<AgentId, long, bool> isEligibleWitness;
        private readonly Func<SecureEscapeFact, bool> verifySecureRelay;
        private readonly Func<RoutineCheckIn, string> resolveEncounterArea;

        private readonly Dictionary<string, CasualtyFact> deaths = new(StringComparer.Ordinal);
        private readonly HashSet<string> casualtyBodies = new(StringComparer.Ordinal);
        private readonly Dictionary<(string Unit, string Area, string Region), List<CasualtyIncident>> incidents = new();
        private readonly Dictionary<string, CasualtyIncident> incidentByDeath = new(StringComparer.Ordinal);
        private readonly Dictionary<(AgentId, string), CasualtyObservation> casualtyProof = new();
        private readonly Dictionary<(AgentId, string), AgentEvidence> sightings = new();
        private readonly Dictionary<string, (string NodeId, ReportReceipt Receipt)> receipts = new(StringComparer.Ordinal);
        private readonly Dictionary<string, RoutineCheckIn> missed = new(StringComparer.Ordinal);
        private readonly Dictionary<string, SecureEscapeFact> escapes = new(StringComparer.Ordinal);
        private readonly HashSet<(AgentId, string)> escapedSightings = new();
        private readonly Dictionary<string, SearchOrder> orders = new(StringComparer.Ordinal);
        private readonly SortedSet<(long Tick, string Id, bool Deploy)> scheduled = new(
            Comparer<(long Tick, string Id, bool Deploy)>.Create(CompareEvents));
        private long steppedThrough = -1;
        private bool stepping;

        public event Action<SearchOrder> SearchDecided;
        public event Action<SearchOrder> SearchDeployed;

        public AgentCommand(SearchPolicy policy, IEnumerable<CommandNode> commandNodes,
            Func<AgentId, long, bool> isEligibleWitness, Func<SecureEscapeFact, bool> verifySecureRelay,
            Func<RoutineCheckIn, string> resolveEncounterArea)
        {
            if (policy == null)
                throw new ArgumentNullException(nameof(policy));
            if (policy.MassCasualtyCount <= 0 || policy.IncidentWindowTicks <= 0 ||
                policy.CasualtyReportWindowTicks <= 0 || policy.DeploymentDelayTicks < 0 ||
                !InformationReadings.Normalized(policy.MinimumEvidenceConfidence))
                throw new ArgumentException("Invalid search policy.", nameof(policy));
            if (commandNodes == null)
                throw new ArgumentNullException(nameof(commandNodes));

            this.isEligibleWitness = isEligibleWitness ?? throw new ArgumentNullException(nameof(isEligibleWitness));
            this.verifySecureRelay = verifySecureRelay ?? throw new ArgumentNullException(nameof(verifySecureRelay));
            this.resolveEncounterArea = resolveEncounterArea ?? throw new ArgumentNullException(nameof(resolveEncounterArea));
            massCount = policy.MassCasualtyCount;
            incidentWindow = policy.IncidentWindowTicks;
            reportWindow = policy.CasualtyReportWindowTicks;
            deployDelay = policy.DeploymentDelayTicks;
            minimumConfidence = policy.MinimumEvidenceConfidence;
            sightingTypes = CopyTypeIds(policy.SearchSightingTypeIds);
            casualtyTypes = CopyTypeIds(policy.CasualtyEvidenceTypeIds);

            foreach (var node in commandNodes)
            {
                if (!InformationReadings.HasId(node.NodeId) || !InformationReadings.HasId(node.SiteId) ||
                    !node.Receiver.IsValid ||
                    !nodes.TryAdd(node.NodeId, new CommandNode(node.NodeId, node.Receiver, node.SiteId,
                        Array.AsReadOnly(new List<string>(CopyTypeIds(node.UnitIds)).ToArray()))))
                    throw new ArgumentException("Invalid or duplicate command node.", nameof(commandNodes));
            }
        }

        public bool RecordCasualty(in CasualtyFact casualty)
        {
            if (!InformationReadings.HasId(casualty.DeathId) || !casualty.Deceased.IsValid ||
                !InformationReadings.HasId(casualty.UnitId) || !InformationReadings.HasId(casualty.EncounterAreaId) ||
                !InformationReadings.HasPoint(casualty.Location) || casualty.DeathTick < 0 ||
                casualty.DeathTick < steppedThrough || deaths.ContainsKey(casualty.DeathId) ||
                (!string.IsNullOrEmpty(casualty.BodyId) && !InformationReadings.HasId(casualty.BodyId)) ||
                (InformationReadings.HasId(casualty.BodyId) && casualtyBodies.Contains(casualty.BodyId)))
                return false;

            var key = (casualty.UnitId, casualty.EncounterAreaId, casualty.Location.RegionId);
            if (!incidents.TryGetValue(key, out var history))
            {
                history = new List<CasualtyIncident>();
                incidents.Add(key, history);
            }

            var incident = history.Count == 0 ? null : history[history.Count - 1];
            if (incident != null && casualty.DeathTick < incident.LastDeathTick)
                return false;
            if (incident == null || casualty.DeathTick - incident.FirstDeath.DeathTick >= incidentWindow)
            {
                incident = new CasualtyIncident(casualty);
                history.Add(incident);
            }

            incident.RecordDeath(casualty.DeathTick, massCount);
            deaths.Add(casualty.DeathId, casualty);
            incidentByDeath.Add(casualty.DeathId, incident);
            if (InformationReadings.HasId(casualty.BodyId))
                casualtyBodies.Add(casualty.BodyId);
            return true;
        }

        /// <summary>The host supplies an authenticated firsthand casualty reading or discovery.</summary>
        public bool RecordCasualtyObservation(in CasualtyObservation observation)
        {
            var evidence = observation.Evidence;
            if (observation.DeathId == null || !deaths.TryGetValue(observation.DeathId, out var death) ||
                !InformationReadings.IsObservation(evidence) || evidence.Kind == AgentEvidenceKind.ConfirmedSighting ||
                !casualtyTypes.Contains(evidence.EvidenceTypeId) || evidence.Confidence01 < minimumConfidence ||
                evidence.ObservedTick < death.DeathTick || evidence.Observer.Equals(death.Deceased))
                return false;

            return casualtyProof.TryAdd((evidence.Observer, evidence.ObservationId), observation);
        }

        /// <summary>Only the host's qualifying direct perception path registers a firsthand sighting.</summary>
        public bool RecordFirsthandSighting(in AgentEvidence evidence)
        {
            if (!ValidSighting(evidence) || !isEligibleWitness(evidence.Observer, evidence.ObservedTick))
                return false;

            return sightings.TryAdd((evidence.Observer, evidence.ObservationId), evidence);
        }

        public bool RecordSecureEscape(in SecureEscapeFact escape)
        {
            if (!ValidEscape(escape) || !verifySecureRelay(escape))
                return false;

            RememberEscape(escape);
            if (nodes.ContainsKey(escape.SecuredAtNodeId))
                RequestSightingSearch(escape.SecuredAtNodeId, escape.Sighting, escape.EscapeId, escape.EscapeTick);
            return true;
        }

        /// <summary>The host forwards committed receipts from the delivery service.</summary>
        public bool AcceptReceipt(string commandNodeId, in ReportReceipt receipt)
        {
            var delivery = receipt.Delivery;
            var report = delivery.Report;
            if (!TryRememberReceipt(commandNodeId, receipt, out var node))
                return false;

            if (report.Evidence is not AgentEvidence evidence || !evidence.Observer.Equals(report.OriginalObserver) ||
                evidence.ObservedTick > report.CreatedTick)
                return true;

            if (IsRecordedSighting(evidence))
            {
                RequestSightingSearch(node.NodeId, evidence, delivery.DeliveryId, receipt.ReceivedTick);
                return true;
            }

            if (casualtyProof.TryGetValue((evidence.Observer, evidence.ObservationId), out var proof) &&
                InformationReadings.SameObservation(proof.Evidence, evidence))
                ConsiderCasualtyReceipt(node, proof, receipt);
            return true;
        }

        private bool TryRememberReceipt(string commandNodeId, in ReportReceipt receipt, out CommandNode node)
        {
            node = default;
            var delivery = receipt.Delivery;
            var report = delivery.Report;
            if (commandNodeId == null || !nodes.TryGetValue(commandNodeId, out node) ||
                !delivery.Recipient.Equals(node.Receiver) || !InformationReadings.HasId(delivery.DeliveryId) ||
                !InformationReadings.HasId(delivery.ChannelId) || !delivery.Sender.IsValid ||
                delivery.Sender.Equals(delivery.Recipient) || !AgentReportDelivery.ValidReport(report) ||
                delivery.QueuedTick < report.CreatedTick || receipt.ReceivedTick < delivery.QueuedTick ||
                receipt.ReceivedTick < steppedThrough || receipt.ReceivedTick >= report.ExpiresTick ||
                receipts.ContainsKey(delivery.DeliveryId))
                return false;

            receipts.Add(delivery.DeliveryId, (commandNodeId, AgentReportDelivery.CopyReceipt(receipt)));
            return true;
        }

        public bool RecordMissedCheckIn(in RoutineCheckIn checkIn)
        {
            if (!TryGetCheckInNode(checkIn, out var node) || missed.ContainsKey(checkIn.CheckInId))
                return false;

            var areaId = resolveEncounterArea(checkIn);
            missed.Add(checkIn.CheckInId, checkIn);
            if (!InformationReadings.HasId(areaId) ||
                !incidents.TryGetValue((checkIn.UnitId, areaId, checkIn.AssignedArea.RegionId), out var history))
                return true;

            for (var i = history.Count - 1; i >= 0; i--)
            {
                var incident = history[i];
                var orderId = CasualtyOrderId(incident);
                if (incident.FirstDeath.DeathTick > checkIn.DueTick ||
                    incident.ThresholdTick is not long threshold || threshold > checkIn.MissedTick ||
                    orders.ContainsKey(orderId))
                    continue;

                RequestSearch(orderId, incident.FirstDeath.DeathId, node.NodeId,
                    checkIn.UnitId, checkIn.CheckInId, checkIn.AssignedArea, 0, threshold, checkIn.MissedTick);
                break;
            }
            return true;
        }

        public bool TryGetCasualty(string deathId, out CasualtyFact death)
        {
            death = default;
            return deathId != null && deaths.TryGetValue(deathId, out death);
        }

        public bool TryGetMassThreshold(string deathId, out long tick)
        {
            tick = default;
            if (deathId == null || !incidentByDeath.TryGetValue(deathId, out var incident) ||
                incident.ThresholdTick is not long threshold)
                return false;

            tick = threshold;
            return true;
        }

        public bool TryGetMissedCheckIn(string id, out RoutineCheckIn checkIn)
        {
            checkIn = default;
            return id != null && missed.TryGetValue(id, out checkIn);
        }

        public bool TryGetSecureEscape(string id, out SecureEscapeFact escape)
        {
            escape = default;
            return id != null && escapes.TryGetValue(id, out escape);
        }

        public bool TryGetReceipt(string deliveryId, out ReportReceipt receipt)
        {
            receipt = default;
            if (deliveryId == null || !receipts.TryGetValue(deliveryId, out var accepted))
                return false;

            receipt = accepted.Receipt;
            return true;
        }

        public AgentCommandSnapshot CaptureSnapshot()
        {
            if (stepping)
                throw new InvalidOperationException("Capture command state between simulation steps.");
            return new AgentCommandSnapshot
            {
                SteppedThrough = steppedThrough,
                Deaths = InformationReadings.SortedCopy(deaths.Values, CompareDeaths),
                CasualtyProof = InformationReadings.SortedCopy(casualtyProof.Values,
                    (a, b) => CompareObservations(a.Evidence, b.Evidence)),
                FirsthandSightings = InformationReadings.SortedCopy(sightings.Values, CompareObservations),
                Receipts = InformationReadings.SortedCopy(receipts.Values,
                    (a, b) => StringComparer.Ordinal.Compare(a.Receipt.Delivery.DeliveryId, b.Receipt.Delivery.DeliveryId)),
                MissedCheckIns = InformationReadings.SortedCopy(missed.Values,
                    (a, b) => StringComparer.Ordinal.Compare(a.CheckInId, b.CheckInId)),
                SecureEscapes = InformationReadings.SortedCopy(escapes.Values,
                    (a, b) => StringComparer.Ordinal.Compare(a.EscapeId, b.EscapeId)),
                Orders = InformationReadings.SortedCopy(orders.Values,
                    (a, b) => StringComparer.Ordinal.Compare(a.OrderId, b.OrderId)),
                PendingEvents = InformationReadings.SortedCopy(scheduled, CompareEvents)
            };
        }

        public static AgentCommand Restore(AgentCommandSnapshot snapshot, SearchPolicy policy,
            IEnumerable<CommandNode> commandNodes, Func<AgentId, long, bool> isEligibleWitness,
            Func<SecureEscapeFact, bool> verifySecureRelay, Func<RoutineCheckIn, string> resolveEncounterArea)
        {
            if (snapshot == null || snapshot.Version != AgentCommandSnapshot.CurrentVersion ||
                snapshot.SteppedThrough < -1 || snapshot.Deaths == null || snapshot.CasualtyProof == null ||
                snapshot.FirsthandSightings == null || snapshot.Receipts == null || snapshot.MissedCheckIns == null ||
                snapshot.SecureEscapes == null || snapshot.Orders == null || snapshot.PendingEvents == null)
                throw new ArgumentException("Invalid command snapshot.", nameof(snapshot));

            var service = new AgentCommand(policy, commandNodes, isEligibleWitness, verifySecureRelay,
                resolveEncounterArea);
            foreach (var death in snapshot.Deaths)
            {
                if (!service.RecordCasualty(death))
                    throw new ArgumentException("Invalid death in command snapshot.", nameof(snapshot));
            }
            foreach (var proof in snapshot.CasualtyProof)
            {
                if (!service.RecordCasualtyObservation(proof))
                    throw new ArgumentException("Invalid casualty observation in command snapshot.", nameof(snapshot));
            }
            foreach (var sighting in snapshot.FirsthandSightings)
            {
                if (!service.ValidSighting(sighting) ||
                    !service.sightings.TryAdd((sighting.Observer, sighting.ObservationId), sighting))
                    throw new ArgumentException("Invalid sighting in command snapshot.", nameof(snapshot));
            }
            foreach (var record in snapshot.Receipts)
            {
                if (!service.TryRememberReceipt(record.NodeId, record.Receipt, out _))
                    throw new ArgumentException("Invalid receipt in command snapshot.", nameof(snapshot));
            }
            foreach (var checkIn in snapshot.MissedCheckIns)
            {
                if (!service.TryGetCheckInNode(checkIn, out _) || !service.missed.TryAdd(checkIn.CheckInId, checkIn))
                    throw new ArgumentException("Invalid missed check-in in command snapshot.", nameof(snapshot));
            }
            foreach (var escape in snapshot.SecureEscapes)
            {
                if (!service.ValidEscape(escape))
                    throw new ArgumentException("Invalid escape in command snapshot.", nameof(snapshot));
                service.RememberEscape(escape);
            }

            service.RestoreOrders(snapshot);
            service.steppedThrough = snapshot.SteppedThrough;
            return service;
        }

        private void RestoreOrders(AgentCommandSnapshot snapshot)
        {
            foreach (var order in snapshot.Orders)
            {
                if (!InformationReadings.HasId(order.OrderId) || !InformationReadings.HasId(order.IncidentId) ||
                    !InformationReadings.HasId(order.TriggerId) || !InformationReadings.HasId(order.CommandNodeId) ||
                    !nodes.ContainsKey(order.CommandNodeId) || !InformationReadings.HasPoint(order.BelievedArea) ||
                    !InformationReadings.NonNegative(order.UncertaintyMeters) || order.TriggerTick < 0 ||
                    order.DecisionTick < order.TriggerTick || order.DeployTick < order.DecisionTick ||
                    !orders.TryAdd(order.OrderId, order))
                    throw new ArgumentException("Invalid search order in snapshot.", nameof(snapshot));
            }

            foreach (var pending in snapshot.PendingEvents)
            {
                if (pending.Id == null || !orders.TryGetValue(pending.Id, out var order) ||
                    pending.Tick != (pending.Deploy ? order.DeployTick : order.DecisionTick) ||
                    pending.Tick < snapshot.SteppedThrough || !scheduled.Add(pending))
                    throw new ArgumentException("Invalid search event in snapshot.", nameof(snapshot));
            }
            foreach (var order in orders.Values)
            {
                if ((order.DecisionTick > snapshot.SteppedThrough &&
                     !scheduled.Contains((order.DecisionTick, order.OrderId, false))) ||
                    (order.DeployTick > snapshot.SteppedThrough &&
                     !scheduled.Contains((order.DeployTick, order.OrderId, true))) ||
                    (scheduled.Contains((order.DecisionTick, order.OrderId, false)) &&
                     !scheduled.Contains((order.DeployTick, order.OrderId, true))))
                    throw new ArgumentException("Missing search event in snapshot.", nameof(snapshot));
            }
        }

        public void Step(long tick)
        {
            if (tick < 0 || tick < steppedThrough || stepping)
                return;

            stepping = true;
            try
            {
                while (scheduled.Count > 0)
                {
                    var next = scheduled.Min;
                    if (next.Tick > tick)
                        break;

                    scheduled.Remove(next);
                    steppedThrough = next.Tick;
                    var order = orders[next.Id];
                    if (next.Deploy)
                        SearchDeployed?.Invoke(order);
                    else
                        SearchDecided?.Invoke(order);
                }
            }
            finally
            {
                steppedThrough = tick;
                stepping = false;
            }
        }

        private void ConsiderCasualtyReceipt(in CommandNode node, in CasualtyObservation proof,
            in ReportReceipt receipt)
        {
            var death = deaths[proof.DeathId];
            if (!CommandsUnit(node, death.UnitId))
                return;

            var incident = incidentByDeath[proof.DeathId];
            var reachedMass = incident.ThresholdTick is long threshold && threshold <= receipt.ReceivedTick;
            if (!reachedMass && receipt.ReceivedTick - death.DeathTick > reportWindow)
                return;

            var trigger = reachedMass ? incident.ThresholdTick.Value : proof.Evidence.ObservedTick;
            RequestSearch(CasualtyOrderId(incident), incident.FirstDeath.DeathId, node.NodeId, death.UnitId,
                receipt.Delivery.DeliveryId, proof.Evidence.Location, proof.Evidence.UncertaintyMeters, trigger,
                receipt.ReceivedTick);
        }

        private bool IsRecordedSighting(in AgentEvidence evidence) =>
            sightings.TryGetValue((evidence.Observer, evidence.ObservationId), out var first) &&
            InformationReadings.SameObservation(first, evidence);

        private bool ValidSighting(in AgentEvidence evidence) =>
            InformationReadings.IsObservation(evidence) && evidence.Kind == AgentEvidenceKind.ConfirmedSighting &&
            sightingTypes.Contains(evidence.EvidenceTypeId) && evidence.Confidence01 >= minimumConfidence &&
            !evidence.Observer.Equals(evidence.RecognizedSubject);

        private bool ValidEscape(in SecureEscapeFact escape) =>
            InformationReadings.HasId(escape.EscapeId) && InformationReadings.HasId(escape.SecuredAtNodeId) &&
            escape.EscapeTick >= escape.Sighting.ObservedTick && escape.EscapeTick >= steppedThrough &&
            IsRecordedSighting(escape.Sighting) && !escapes.ContainsKey(escape.EscapeId) &&
            !escapedSightings.Contains((escape.Sighting.Observer, escape.Sighting.ObservationId));

        private void RememberEscape(in SecureEscapeFact escape)
        {
            escapes.Add(escape.EscapeId, escape);
            escapedSightings.Add((escape.Sighting.Observer, escape.Sighting.ObservationId));
        }

        private bool TryGetCheckInNode(in RoutineCheckIn checkIn, out CommandNode node)
        {
            node = default;
            return InformationReadings.HasId(checkIn.CheckInId) && checkIn.Actor.IsValid &&
                InformationReadings.HasId(checkIn.UnitId) && InformationReadings.HasPoint(checkIn.AssignedArea) &&
                checkIn.DueTick >= 0 && checkIn.MissedTick > checkIn.DueTick && checkIn.MissedTick >= steppedThrough &&
                checkIn.NodeId != null && nodes.TryGetValue(checkIn.NodeId, out node) && CommandsUnit(node, checkIn.UnitId);
        }

        private void RequestSightingSearch(string nodeId, in AgentEvidence evidence, string triggerId, long decisionTick)
        {
            var id = FormattableString.Invariant(
                $"sighting:{evidence.Observer.Value.Length}:{evidence.Observer.Value}:{evidence.ObservationId}");
            RequestSearch(id, id, nodeId, null, triggerId, evidence.Location, evidence.UncertaintyMeters,
                evidence.ObservedTick, decisionTick);
        }

        private void RequestSearch(string id, string incidentId, string nodeId, string unitId, string triggerId,
            in AgentWorldPoint area, float uncertainty, long triggerTick, long decisionTick)
        {
            var deployTick = InformationReadings.AddTicks(decisionTick, deployDelay);
            var order = new SearchOrder(id, incidentId, nodeId, unitId, triggerId, area, uncertainty,
                triggerTick, decisionTick, deployTick);
            if (!orders.TryAdd(id, order))
                return;

            scheduled.Add((decisionTick, id, false));
            scheduled.Add((deployTick, id, true));
        }

        private static string CasualtyOrderId(CasualtyIncident incident) => "casualty:" + incident.FirstDeath.DeathId;

        private static bool CommandsUnit(in CommandNode node, string unitId)
        {
            foreach (var id in node.UnitIds)
            {
                if (id == unitId)
                    return true;
            }
            return false;
        }

        private static HashSet<string> CopyTypeIds(IReadOnlyList<string> ids)
        {
            var copy = new HashSet<string>(StringComparer.Ordinal);
            if (ids == null)
                return copy;
            foreach (var id in ids)
            {
                if (!InformationReadings.HasId(id) || !copy.Add(id))
                    throw new ArgumentException("Invalid or duplicate content ID.", nameof(ids));
            }
            return copy;
        }

        private static int CompareEvents((long Tick, string Id, bool Deploy) first,
            (long Tick, string Id, bool Deploy) second)
        {
            var time = first.Tick.CompareTo(second.Tick);
            if (time != 0)
                return time;
            var id = StringComparer.Ordinal.Compare(first.Id, second.Id);
            return id != 0 ? id : first.Deploy.CompareTo(second.Deploy);
        }

        private int CompareDeaths(CasualtyFact first, CasualtyFact second)
        {
            var tick = first.DeathTick.CompareTo(second.DeathTick);
            if (tick != 0)
                return tick;

            var firstIsAnchor = incidentByDeath[first.DeathId].FirstDeath.DeathId == first.DeathId;
            var secondIsAnchor = incidentByDeath[second.DeathId].FirstDeath.DeathId == second.DeathId;
            var anchor = secondIsAnchor.CompareTo(firstIsAnchor);
            return anchor != 0 ? anchor : StringComparer.Ordinal.Compare(first.DeathId, second.DeathId);
        }

        private static int CompareObservations(AgentEvidence first, AgentEvidence second)
        {
            var observer = StringComparer.Ordinal.Compare(first.Observer.Value, second.Observer.Value);
            return observer != 0 ? observer : StringComparer.Ordinal.Compare(first.ObservationId, second.ObservationId);
        }
    }
}
