using System;
using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MochiGrove.Agents.Tests.EditMode.Schedule
{
    internal sealed class RoutineFixture : IDisposable
    {
        internal static readonly AgentId Actor = new("actor");
        internal static readonly AgentId Receiver = new("receiver");
        internal static readonly AgentWorldPoint AssignedArea = new("region", Vector3.up);

        private readonly List<Object> assets = new();

        internal readonly RoutineTestWorld World = new();
        internal readonly AgentRoutine Service;
        internal IAgentRoutine Routine => Service;

        internal RoutineFixture() => Service = new AgentRoutine(World);

        internal AgentRoutineDefinition Define(params (string Id, float Start, float End, string Site,
            RoutineRoute Route, string Node, int Deadline)[] blocks)
        {
            var definition = ScriptableObject.CreateInstance<AgentRoutineDefinition>();
            assets.Add(definition);
            using var serialized = new SerializedObject(definition);
            serialized.FindProperty("id").stringValue = "routine";
            var entries = serialized.FindProperty("blocks");
            entries.arraySize = blocks.Length;
            for (int index = 0; index < blocks.Length; index++)
            {
                var block = blocks[index];
                var entry = entries.GetArrayElementAtIndex(index);
                entry.FindPropertyRelative("id").stringValue = block.Id;
                entry.FindPropertyRelative("activityId").stringValue = "activity." + block.Id;
                entry.FindPropertyRelative("startHour").floatValue = block.Start;
                entry.FindPropertyRelative("endHour").floatValue = block.End;
                entry.FindPropertyRelative("siteId").stringValue = block.Site ?? string.Empty;
                entry.FindPropertyRelative("route").objectReferenceValue = block.Route;
                entry.FindPropertyRelative("checkInNodeId").stringValue = block.Node ?? string.Empty;
                entry.FindPropertyRelative("checkInDeadlineOffsetTicks").intValue = block.Deadline;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return definition;
        }

        internal RoutineRoute Route(bool loop, params (string Site, int Dwell, Vector3 Facing)[] points)
        {
            var route = ScriptableObject.CreateInstance<RoutineRoute>();
            assets.Add(route);
            using var serialized = new SerializedObject(route);
            serialized.FindProperty("id").stringValue = "route";
            serialized.FindProperty("loop").boolValue = loop;
            var entries = serialized.FindProperty("waypoints");
            entries.arraySize = points.Length;
            for (int index = 0; index < points.Length; index++)
            {
                var point = points[index];
                var entry = entries.GetArrayElementAtIndex(index);
                entry.FindPropertyRelative("siteId").stringValue = point.Site;
                entry.FindPropertyRelative("dwellTicks").intValue = point.Dwell;
                entry.FindPropertyRelative("overrideLook").boolValue = point.Facing != Vector3.zero;
                entry.FindPropertyRelative("lookDirection").vector3Value = point.Facing;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return route;
        }

        internal void Bind(AgentRoutineDefinition definition, string checkInBlock = null, AgentId? actor = null)
        {
            IReadOnlyDictionary<string, RoutineCheckInAssignment> assignments = null;
            if (checkInBlock != null)
                assignments = new Dictionary<string, RoutineCheckInAssignment>
                {
                    [checkInBlock] = new("unit", "node", Receiver, AssignedArea)
                };
            Assert.That(Service.TryBind(actor ?? Actor, definition, out string error, assignments), Is.True, error);
        }

        internal void Step(long tick, float hour = 12, long day = 1) => Routine.Step(Actor, new RoutineTime(tick, day, hour));

        internal RoutineActivity Activity()
        {
            Assert.That(Routine.TryGetActivity(Actor, out var activity), Is.True);
            return activity;
        }

        public void Dispose()
        {
            for (int index = assets.Count - 1; index >= 0; index--)
                Object.DestroyImmediate(assets[index]);
        }
    }
}
