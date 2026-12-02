using System;
using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.Agents.Runtime
{
    internal sealed class RoutineSchedule
    {
        private readonly RoutineTimeBlock[] blocks;
        private readonly Dictionary<string, RoutineCheckInAssignment> assignments = new(StringComparer.Ordinal);

        internal string Id { get; }

        internal RoutineSchedule(AgentRoutineDefinition definition,
            IReadOnlyDictionary<string, RoutineCheckInAssignment> checkIns)
        {
            if (definition == null || !IsId(definition.Id) || definition.Blocks == null || definition.Blocks.Count == 0)
                throw new ArgumentException("A routine needs an ID and at least one block.", nameof(definition));

            Id = definition.Id;
            blocks = new RoutineTimeBlock[definition.Blocks.Count];
            for (int index = 0; index < blocks.Length; index++)
            {
                var block = definition.Blocks[index];
                if (!IsId(block.Id) || !IsId(block.ActivityId) || !IsHour(block.StartHour) ||
                    !(block.EndHour >= 0f && block.EndHour <= 24f) || block.StartHour == block.EndHour)
                    throw new ArgumentException($"Invalid block ID, activity or hours in routine '{Id}' at index {index}.");

                for (int previous = 0; previous < index; previous++)
                {
                    var other = blocks[previous];
                    if (block.Id == other.Id || Contains(block, other.StartHour) || Contains(other, block.StartHour))
                        throw new ArgumentException($"Blocks '{block.Id}' and '{other.Id}' overlap or share an ID.");
                }

                ValidateDestination(block);
                if (!string.IsNullOrEmpty(block.CheckInNodeId))
                {
                    if (!IsId(block.CheckInNodeId) || block.CheckInDeadlineOffsetTicks < 0 ||
                        checkIns == null || !checkIns.TryGetValue(block.Id, out var assignment))
                        throw new ArgumentException($"Block '{block.Id}' needs a check-in receiver and assignment for '{block.CheckInNodeId}'.");
                    if (assignment.NodeId != block.CheckInNodeId || !IsId(assignment.UnitId) ||
                        !assignment.Receiver.IsValid || !IsWorldPoint(assignment.AssignedArea))
                        throw new ArgumentException($"Block '{block.Id}' cannot use check-in node '{assignment.NodeId}', " +
                            $"unit '{assignment.UnitId}', receiver '{assignment.Receiver}' or area '{assignment.AssignedArea.RegionId}'.");
                    assignments.Add(block.Id, assignment);
                }

                blocks[index] = block;
            }
        }

        internal bool TryGetAssignment(string blockId, out RoutineCheckInAssignment assignment) =>
            assignments.TryGetValue(blockId, out assignment);

        internal RoutineTimeBlock FindBlock(string id) => Array.Find(blocks, block => block.Id == id);

        internal RoutineTimeBlock At(in RoutineTime time, out long startsOnWorldDay)
        {
            foreach (var block in blocks)
            {
                if (!Contains(block, time.WorldHour)) continue;
                startsOnWorldDay = time.WorldHour < block.StartHour ? time.WorldDay - 1 : time.WorldDay;
                return block;
            }

            startsOnWorldDay = time.WorldDay;
            return default;
        }

        internal static bool IsHour(float hour) => hour >= 0f && hour < 24f;

        internal static bool IsTime(in RoutineTime time) =>
            time.Tick >= 0 && time.WorldDay != long.MinValue && IsHour(time.WorldHour);

        internal static bool IsId(string id) => !string.IsNullOrWhiteSpace(id) && id == id.Trim();

        internal static bool IsWorldPoint(in AgentWorldPoint point) => IsId(point.RegionId) && IsFinite(point.Position);

        private static bool Contains(in RoutineTimeBlock block, float hour) => block.StartHour < block.EndHour
            ? hour >= block.StartHour && hour < block.EndHour
            : hour >= block.StartHour || hour < block.EndHour;

        private static void ValidateDestination(in RoutineTimeBlock block)
        {
            if (block.Route == null)
            {
                if (!IsId(block.SiteId)) throw new ArgumentException($"Block '{block.Id}' needs a site or a route.");
                return;
            }

            var route = block.Route;
            if (!string.IsNullOrEmpty(block.SiteId) || !IsId(route.Id) || route.Waypoints == null || route.Waypoints.Count == 0)
                throw new ArgumentException($"Block '{block.Id}' needs one unambiguous destination and a non-empty route.");

            foreach (var waypoint in route.Waypoints)
            {
                var direction = waypoint.LookDirection;
                if (!IsId(waypoint.SiteId) || waypoint.DwellTicks < 0 ||
                    (waypoint.OverrideLook && (!IsFinite(direction) || direction == Vector3.zero)))
                    throw new ArgumentException($"Route '{route.Id}' contains an invalid waypoint.");
            }
        }

        private static bool IsFinite(Vector3 value) =>
            float.IsFinite(value.x) && float.IsFinite(value.y) && float.IsFinite(value.z);
    }
}
