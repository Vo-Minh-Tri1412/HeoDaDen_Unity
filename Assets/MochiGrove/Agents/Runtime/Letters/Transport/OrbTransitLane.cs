using System;
using System.Collections.Generic;
using System.Globalization;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.Gameplay.Runtime.Timing;
using UnityEngine;

namespace MochiGrove.Agents.Runtime.Letters.Transport
{
    /// <summary>Offline reference for one pair's C06 route and receipt writer. The live C06 adapter must own the lease.</summary>
    public sealed class OrbTransitLane : IOrbDelivery
    {
        private readonly string attemptId;
        private readonly SubjectRef first, second;
        private readonly IOrbRouteWorld world;
        private readonly OrbTransitProfile[] profiles;
        private readonly int capacity;
        private readonly Dictionary<string, OrbTransit> transits = new(StringComparer.Ordinal);
        private readonly List<OrbTransit> queued = new();
        private readonly Dictionary<string, OrbReceipt> receipts = new(StringComparer.Ordinal);
        private readonly Dictionary<(SubjectRef Recipient, string Observation), string> admittedEvidence = new();
        private OrbTransit flying;
        private long steppedThrough = -1;
        private long sequence;

        public event Action<OrbReceipt> Received;

        public OrbTransitLane(string attemptId, SubjectRef first, SubjectRef second, IOrbRouteWorld world,
            OrbTransitProfile tactical, OrbTransitProfile letter, OrbTransitProfile reply, int capacity = 16)
        {
            if (!InformationReadings.HasId(attemptId) || first.Equals(second) || !InformationReadings.HasId(first.InstanceId) ||
                !InformationReadings.HasId(second.InstanceId) || capacity <= 0 || tactical.SpeedMetersPerSecond <= 0 ||
                letter.SpeedMetersPerSecond <= 0 || reply.SpeedMetersPerSecond <= 0)
                throw new ArgumentException("Invalid orb pair configuration.");
            this.attemptId = attemptId;
            this.first = first;
            this.second = second;
            this.world = world ?? throw new ArgumentNullException(nameof(world));
            this.capacity = capacity;
            profiles = new[] { tactical, letter, reply };
        }

        public LetterWriteResult Queue(OrbPayload payload, long tick)
        {
            if (payload == null || !Owns(payload.Message) || tick < steppedThrough || tick < payload.CreatedTick)
                return LetterWriteResult.Rejected;

            var message = payload.Message;
            if (transits.TryGetValue(message.MessageId, out var current))
            {
                if (!ReferenceEquals(payload, current.Payload))
                    return LetterWriteResult.Rejected;
                if (current.Status != OrbTransitStatus.Lost)
                    return LetterWriteResult.AlreadyApplied;
            }

            if (InformationReadings.AddTicks(tick, profiles[(int)message.Purpose].DelayTicks) >= payload.ExpiresTick)
                return LetterWriteResult.Rejected;
            if (queued.Count + (flying == null ? 0 : 1) >= capacity)
                return LetterWriteResult.Deferred;
            foreach (var evidence in payload.TacticalEvidence)
                if (admittedEvidence.TryGetValue((message.Recipient, evidence.ObservationId), out var admitted) &&
                    admitted != message.MessageId)
                    return LetterWriteResult.Rejected;

            sequence = checked(sequence + 1);
            var transit = new OrbTransit(payload, sequence.ToString(CultureInfo.InvariantCulture), tick);
            transits[message.MessageId] = transit;
            queued.Add(transit);
            foreach (var evidence in payload.TacticalEvidence)
                admittedEvidence[(message.Recipient, evidence.ObservationId)] = message.MessageId;
            return LetterWriteResult.Accepted;
        }

        public void Step(long tick)
        {
            if (tick < 0 || tick <= steppedThrough)
                return;
            if (steppedThrough >= 0 && tick - steppedThrough != 1)
                throw new ArgumentException("Advance orb transit at each simulation tick.", nameof(tick));

            steppedThrough = tick;
            if (flying != null)
                Advance(flying, tick);
            if (queued.Count == 0)
                return;

            OrbTransit launch = null;
            OrbRouteRead launchRoute = default;
            for (int index = queued.Count - 1; index >= 0; index--)
            {
                var row = queued[index];
                if (row.QueuedTick >= tick)
                    continue;
                if (tick >= row.Payload.ExpiresTick)
                {
                    queued.RemoveAt(index);
                    Lose(row, tick, "expired");
                    continue;
                }
                if (flying != null || (launch != null && CompareLaunchOrder(row, launch) >= 0))
                    continue;
                var route = world.Read(row.Payload.Message, null, tick);
                if (route.Status == OrbRouteStatus.CarrierLost || route.Status == OrbRouteStatus.ChannelLost)
                {
                    queued.RemoveAt(index);
                    Lose(row, tick, route.Status.ToString());
                    continue;
                }
                if (Ready(route) && InformationReadings.HasPoint(route.Origin))
                    (launch, launchRoute) = (row, route);
            }
            if (launch == null)
                return;

            queued.Remove(launch);
            flying = launch;
            launch.Position = launchRoute.Origin;
            launch.SentTick = tick;
            launch.Status = OrbTransitStatus.InTransit;
            launch.StatusTick = tick;
            UpdateArrival(launch, launchRoute, tick);
        }

        public bool TryGetReceipt(in OrbMessageRef message, out OrbReceipt receipt)
        {
            if (message.MessageId != null && receipts.TryGetValue(message.MessageId, out receipt) && receipt.Message.Equals(message))
                return true;
            receipt = default;
            return false;
        }

        public bool TryRead(string messageId, in SubjectRef viewer, out OrbTransitRead result)
        {
            if (messageId == null || !transits.TryGetValue(messageId, out var row) ||
                (!viewer.Equals(first) && !viewer.Equals(second)))
            {
                result = default;
                return false;
            }
            var message = row.Payload.Message;
            AgentWorldPoint? disclosed = row.Status == OrbTransitStatus.InTransit && row.Position is AgentWorldPoint position &&
                world.CanDisclosePosition(message, viewer, position, steppedThrough) ? position : null;
            result = new OrbTransitRead(message, row.DeliveryId, row.LossReason, row.Status, row.StatusTick,
                row.SentTick, row.Eta, disclosed);
            return true;
        }

        public OrbTransitLane ForkCheckpoint(IOrbRouteWorld restoredWorld)
        {
            var copy = new OrbTransitLane(attemptId, first, second, restoredWorld, profiles[0], profiles[1], profiles[2], capacity)
            {
                steppedThrough = steppedThrough,
                sequence = sequence
            };
            foreach (var pair in transits)
            {
                var row = pair.Value.Fork();
                copy.transits.Add(pair.Key, row);
                if (pair.Value == flying)
                    copy.flying = row;
                if (row.Status == OrbTransitStatus.Queued)
                    copy.queued.Add(row);
            }
            foreach (var pair in receipts) copy.receipts.Add(pair.Key, pair.Value);
            foreach (var pair in admittedEvidence) copy.admittedEvidence.Add(pair.Key, pair.Value);
            return copy;
        }

        private bool Owns(in OrbMessageRef message) =>
            message.AttemptId == attemptId &&
            ((message.Purpose != OrbPurpose.Reply && message.Sender.Equals(first) && message.Recipient.Equals(second)) ||
             (message.Purpose == OrbPurpose.Reply && message.Sender.Equals(second) && message.Recipient.Equals(first)));

        private void Advance(OrbTransit row, long tick)
        {
            if (tick >= row.Payload.ExpiresTick)
            {
                Lose(row, tick, "expired");
                return;
            }
            var route = world.Read(row.Payload.Message, row.Position, tick);
            if (route.Status == OrbRouteStatus.ChannelLost || route.Status == OrbRouteStatus.CarrierLost)
            {
                Lose(row, tick, route.Status.ToString());
                return;
            }

            row.Eta = null;
            if (!Ready(route))
                return;

            var profile = profiles[(int)row.Payload.Message.Purpose];
            var old = row.Position.Value;
            float step = profile.SpeedMetersPerSecond / SimulationClock.TicksPerSecond;
            float distance = Vector3.Distance(old.Position, route.NextWaypoint.Position);
            if (!float.IsFinite(distance))
                return;
            if (distance <= step)
                row.Position = route.NextWaypoint;
            else
                row.Position = new AgentWorldPoint(old.RegionId, Vector3.MoveTowards(old.Position, route.NextWaypoint.Position, step));

            // Recheck receipt radius and channel against the route at the new carrier point.
            UpdateArrival(row, world.Read(row.Payload.Message, row.Position, tick), tick);
        }

        private void UpdateArrival(OrbTransit row, in OrbRouteRead route, long tick)
        {
            if (!Ready(route))
                return;
            var profile = profiles[(int)row.Payload.Message.Purpose];
            var position = row.Position.Value;
            long earliest = InformationReadings.AddTicks(row.SentTick.Value, profile.DelayTicks);
            double travel = Math.Ceiling(SimulationClock.TicksPerSecond * route.RemainingMeters / profile.SpeedMetersPerSecond);
            row.Eta = travel >= long.MaxValue - tick ? long.MaxValue : Math.Max(earliest, tick + (long)travel);
            if (!route.CanReceive || tick < earliest || !InformationReadings.HasPoint(route.Recipient) ||
                position.RegionId != route.Recipient.RegionId ||
                Vector3.Distance(position.Position, route.Recipient.Position) > profile.ReceiveRadiusMeters)
                return;

            var receipt = new OrbReceipt(row.Payload.Message, row.DeliveryId, row.SentTick.Value, tick);
            receipts.Add(row.Payload.Message.MessageId, receipt);
            row.Status = OrbTransitStatus.Delivered;
            row.StatusTick = tick;
            row.Eta = null;
            flying = null;
            Received?.Invoke(receipt);
        }

        private void Lose(OrbTransit row, long tick, string reason)
        {
            if (flying == row)
                flying = null;
            row.Status = OrbTransitStatus.Lost;
            row.StatusTick = tick;
            row.Eta = null;
            row.LossReason = reason;
        }

        private static bool Ready(in OrbRouteRead read) => read.Status == OrbRouteStatus.Ready &&
            InformationReadings.HasPoint(read.NextWaypoint) && InformationReadings.HasPoint(read.Recipient) &&
            double.IsFinite(read.RemainingMeters) && read.RemainingMeters >= 0;

        private static int CompareLaunchOrder(OrbTransit first, OrbTransit second)
        {
            int order = first.Payload.ExpiresTick.CompareTo(second.Payload.ExpiresTick);
            if (order == 0)
                order = (first.Payload.Message.Purpose != OrbPurpose.Tactical).CompareTo(second.Payload.Message.Purpose != OrbPurpose.Tactical);
            if (order == 0)
                order = first.QueuedTick.CompareTo(second.QueuedTick);
            return order != 0 ? order : StringComparer.Ordinal.Compare(first.Payload.Message.MessageId, second.Payload.Message.MessageId);
        }
    }
}
