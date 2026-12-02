using System;
using System.Collections.Generic;

namespace MochiGrove.Agents.Runtime
{
    internal sealed class RoutineCheckIns
    {
        private readonly Dictionary<string, RoutineCheckInState> history = new(StringComparer.Ordinal);
        private readonly HashSet<string> acceptedDeliveries = new(StringComparer.Ordinal);
        private readonly SortedSet<RoutineCheckInState> pending = new(Comparer<RoutineCheckInState>.Create((first, second) =>
        {
            int order = first.Fact.DueTick.CompareTo(second.Fact.DueTick);
            return order != 0 ? order : StringComparer.Ordinal.Compare(first.Fact.CheckInId, second.Fact.CheckInId);
        }));

        internal bool HasRecords => history.Count != 0;

        internal bool HasOccurrence(AgentId actor, RoutineActor state) =>
            history.TryGetValue(OccurrenceId(actor, state.Schedule.Id, state.Block.Id, state.StartsOnWorldDay), out var entry) &&
            entry.OpenedTick == state.StartedTick;

        internal IEnumerable<RoutineCheckInRecord> Capture()
        {
            foreach (var entry in history.Values)
                yield return new RoutineCheckInRecord(entry.Fact, entry.Receiver, entry.StartsOnWorldDay,
                    entry.OpenedTick, entry.DeliveryId, entry.ReceivedTick);
        }

        internal bool TryRestore(in RoutineCheckInRecord record)
        {
            var fact = record.CheckIn;
            if (history.ContainsKey(fact.CheckInId) ||
                (record.ReceivedTick.HasValue && !acceptedDeliveries.Add(record.DeliveryId)))
                return false;

            var entry = new RoutineCheckInState(fact, record.Receiver, record.StartsOnWorldDay, record.OpenedTick)
            {
                DeliveryId = record.DeliveryId,
                ReceivedTick = record.ReceivedTick
            };
            history.Add(fact.CheckInId, entry);
            if (!entry.ReceivedTick.HasValue && fact.MissedTick < 0) pending.Add(entry);
            return true;
        }

        internal bool TryOpen(AgentId actor, RoutineActor state, in RoutineCheckInAssignment assignment,
            out RoutineCheckIn checkIn)
        {
            var routineId = state.Schedule.Id;
            var blockId = state.Block.Id;
            var id = OccurrenceId(actor, routineId, blockId, state.StartsOnWorldDay);
            if (history.ContainsKey(id))
            {
                checkIn = default;
                return false;
            }

            int offset = state.Block.CheckInDeadlineOffsetTicks;
            long dueTick = DueTick(state.StartedTick, offset);
            checkIn = new RoutineCheckIn(id, actor, assignment.UnitId, assignment.NodeId, routineId, blockId,
                assignment.AssignedArea, dueTick, -1);
            var entry = new RoutineCheckInState(checkIn, assignment.Receiver, state.StartsOnWorldDay, state.StartedTick);
            history.Add(id, entry);
            pending.Add(entry);
            return true;
        }

        internal static string OccurrenceId(AgentId actor, string routineId, string blockId, long worldDay) =>
            FormattableString.Invariant($"routine:{actor.Value.Length}:{actor.Value}{routineId.Length}:{routineId}{blockId.Length}:{blockId}{worldDay}");

        internal static long DueTick(long openedTick, int offset) => Math.Min(openedTick, long.MaxValue - offset) + offset;

        internal bool Acknowledge(string checkInId, in ReportReceipt receipt)
        {
            var delivery = receipt.Delivery;
            var report = delivery.Report;
            if (string.IsNullOrEmpty(checkInId) || report.CheckInId != checkInId ||
                !history.TryGetValue(checkInId, out var entry) || entry.ReceivedTick.HasValue || entry.Fact.MissedTick >= 0 ||
                !entry.Fact.Actor.Equals(report.OriginalObserver) || !entry.Receiver.Equals(delivery.Recipient) ||
                !RoutineSchedule.IsId(delivery.DeliveryId) || report.CreatedTick < entry.OpenedTick ||
                delivery.QueuedTick < report.CreatedTick || receipt.ReceivedTick < delivery.QueuedTick ||
                receipt.ReceivedTick > entry.Fact.DueTick || receipt.ReceivedTick >= report.ExpiresTick ||
                !acceptedDeliveries.Add(delivery.DeliveryId))
                return false;

            pending.Remove(entry);
            entry.DeliveryId = delivery.DeliveryId;
            entry.ReceivedTick = receipt.ReceivedTick;
            return true;
        }

        internal bool TryMissNext(long tick, out RoutineCheckIn missed)
        {
            var entry = pending.Min;
            if (entry == null || tick <= entry.Fact.DueTick)
            {
                missed = default;
                return false;
            }

            pending.Remove(entry);
            var fact = entry.Fact;
            missed = new RoutineCheckIn(fact.CheckInId, fact.Actor, fact.UnitId, fact.NodeId, fact.RoutineId,
                fact.BlockId, fact.AssignedArea, fact.DueTick, fact.DueTick + 1);
            entry.Fact = missed;
            return true;
        }
    }
}
