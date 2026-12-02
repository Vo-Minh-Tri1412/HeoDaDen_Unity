using System;
using MochiGrove.Agents.Runtime;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    [Serializable]
    internal sealed class RoutineCheckInSave
    {
        public string id, actor, unit, node, routine, block, region, receiver, delivery;
        public Vector3 point;
        public long due, missed, day, opened, received;

        internal RoutineCheckInSave(in RoutineCheckInRecord value)
        {
            var checkIn = value.CheckIn;
            id = checkIn.CheckInId;
            actor = checkIn.Actor.Value;
            unit = checkIn.UnitId;
            node = checkIn.NodeId;
            routine = checkIn.RoutineId;
            block = checkIn.BlockId;
            region = checkIn.AssignedArea.RegionId;
            point = checkIn.AssignedArea.Position;
            due = checkIn.DueTick;
            missed = checkIn.MissedTick;
            receiver = value.Receiver.Value;
            day = value.StartsOnWorldDay;
            opened = value.OpenedTick;
            delivery = value.DeliveryId;
            received = value.ReceivedTick ?? -1;
        }

        internal RoutineCheckInRecord ToRecord() => new(
            new RoutineCheckIn(id, new AgentId(actor), unit, node, routine, block, new AgentWorldPoint(region, point), due, missed),
            new AgentId(receiver), day, opened, string.IsNullOrEmpty(delivery) ? null : delivery, received < 0 ? null : received);
    }
}
