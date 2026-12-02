using System;
using System.Collections.Generic;
using System.Reflection;
using MochiGrove.Agents.Runtime;
using UnityEngine;

namespace MochiGrove.Agents.Tests.EditMode
{
    internal sealed class AppraisalTestAssets : IDisposable
    {
        private readonly List<ScriptableObject> assets = new();

        internal AgentSignalDefinition Signal(string id, StimulusChannel channels) =>
            Create<AgentSignalDefinition>(("id", id), ("channels", channels));

        internal AppraisalProfile Profile(string id, AppraisalRule[] rules = null,
            AppraisalResponse[] responses = null, string[] capabilities = null, float margin = 0)
        {
            var archetype = Create<AgentArchetype>(("contentId", id),
                ("capabilities", capabilities ?? Array.Empty<string>()));
            return Create<AppraisalProfile>(("archetype", archetype),
                ("rules", rules ?? Array.Empty<AppraisalRule>()),
                ("responses", responses ?? Array.Empty<AppraisalResponse>()), ("switchMargin", margin));
        }

        internal static AppraisalRule Rule(int steps, AgentSignalDefinition signal = null,
            StimulusChannel channels = StimulusChannel.None, float strength = 0, string[] qualifiers = null,
            int priority = 0, string relation = null, string temperament = null, string[] memories = null,
            string[] places = null, float startHour = 0, float endHour = 0, bool restrictHours = false) =>
            Set(default(AppraisalRule), ("attitudeSteps", steps), ("signal", signal), ("channels", channels),
                ("minimumStrength", strength), ("qualifierIds", qualifiers), ("priority", priority),
                ("relationId", relation), ("temperamentId", temperament), ("requiredMemoryTags", memories),
                ("requiredPlaceTags", places), ("startHour", startHour), ("endHour", endHour),
                ("restrictHours", restrictHours));

        internal static AppraisalResponse Response(string id, float utility, string capability = null,
            AgentAttitude minimum = AgentAttitude.Normal, AgentAttitude maximum = AgentAttitude.Hostile,
            string dialogue = null) =>
            Set(default(AppraisalResponse), ("intentId", id), ("requiredCapabilityId", capability),
                ("minimumAttitude", minimum), ("maximumAttitude", maximum), ("dialogueHookId", dialogue),
                ("utilityByDetection", AnimationCurve.Constant(0, 1, utility)));

        private T Create<T>(params (string Name, object Value)[] fields) where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            assets.Add(asset);
            return Set(asset, fields);
        }

        private static T Set<T>(T value, params (string Name, object Value)[] fields)
        {
            object boxed = value;
            foreach (var (name, fieldValue) in fields)
                typeof(T).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(boxed, fieldValue);
            return (T)boxed;
        }

        public void Dispose()
        {
            for (int i = assets.Count - 1; i >= 0; i--) UnityEngine.Object.DestroyImmediate(assets[i]);
        }
    }
}
