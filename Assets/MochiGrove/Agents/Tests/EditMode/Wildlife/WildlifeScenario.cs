using System;
using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using UnityEditor;
using UnityEngine;

namespace MochiGrove.Agents.Tests.EditMode
{
    internal sealed class WildlifeScenario : IDisposable
    {
        public const string Danger = "threat.large";
        public const string Circling = "clue.circling";
        public const string Stampede = "clue.stampede";

        private readonly List<ScriptableObject> assets = new();
        public WildlifeTestTraceField Traces { get; } = new();
        public WildlifeTestWorld World { get; }
        public WildlifeProfile Profile { get; }
        public IWildlifeBehaviour Behaviour { get; }
        public AgentRecord Actor { get; }
        public PhysicalActorCondition Condition;
        public RoutineActivity? Routine;

        public WildlifeScenario(string template)
        {
            World = new WildlifeTestWorld(Traces);
            Behaviour = new WildlifeBehaviour(World, Traces, new[] { Circling });
            Actor = new AgentRecord(new AgentId(template), template)
            {
                regionId = "region",
                needs = new AgentNeeds { hunger = 1 }
            };
            var archetype = Create<AgentArchetype>();
            using (var authored = new SerializedObject(archetype))
            {
                authored.FindProperty("contentId").stringValue = template;
                SetStrings(authored.FindProperty("capabilities"), "move", "interact");
                authored.ApplyModifiedPropertiesWithoutUndo();
            }
            Profile = Create<WildlifeProfile>();
            using var profile = new SerializedObject(Profile);
            profile.FindProperty("archetype").objectReferenceValue = archetype;
            profile.FindProperty("avoidIntentId").stringValue = "avoid";
            SetStrings(profile.FindProperty("avoidThreatTags"), Danger);
            var intents = profile.FindProperty("intents");

            var stampede = template == "herd" ? Trace(Stampede, StimulusChannel.Sight | StimulusChannel.Hearing) : null;
            AddIntent(intents, "avoid", "move", Danger, stampede ? "herd.flee" : "move.flee", "fear",
                AnimationCurve.Linear(0, 0, 1, 1), stampede);
            AddIntent(intents, "travel", "move", "route", "routine.move", "fatigue", AnimationCurve.Constant(0, 1, .5f));
            // Deliberately tempting to ensure danger gates outrank territory and the switch margin.
            AddIntent(intents, "attack", "move", "intruder", "territory.attack", "confidence",
                AnimationCurve.Constant(0, 1, 10));
            switch (template)
            {
                case "forager":
                    AddIntent(intents, "roll", "interact", "egg.scent", "egg.roll", "hunger", AnimationCurve.Linear(0, 0, 1, 1));
                    break;
                case "predator":
                    AddIntent(intents, "feed", "interact", "blood.scent", "body.feed", "hunger", AnimationCurve.Linear(0, 0, 1, 1));
                    break;
                case "birds":
                    AddIntent(intents, "circle", "move", "body.visible", "body.circle", "confidence",
                        AnimationCurve.Linear(0, 0, 1, 1), Trace(Circling, StimulusChannel.Sight));
                    break;
            }
            profile.FindProperty("switchMargin").floatValue = .1f;
            profile.ApplyModifiedPropertiesWithoutUndo();
        }

        public void Step(long tick, params WildlifeOpportunity[] opportunities) =>
            Behaviour.Step(new WildlifeReadings(Actor, Condition, Routine, opportunities), Profile, tick);

        public WildlifeOpportunity Opportunity(string handle, StimulusChannel channel, params string[] tags) =>
            Opportunity(handle, channel, 30, tags);

        public WildlifeOpportunity Opportunity(string handle, StimulusChannel channel, long expiry, params string[] tags)
        {
            var reading = new AgentEvidence(handle + ".sample", AgentEvidenceKind.IndirectClue, "clue", Actor.Id,
                default, new AgentWorldPoint(Actor.regionId, Vector3.zero), 1, channel, 1, 0, expiry);
            return new WildlifeOpportunity(handle, reading, tags);
        }

        public List<AgentTrace> ReadTraces(StimulusChannel channel, long tick)
        {
            var readings = new List<AgentTrace>();
            Traces.Collect(new AgentTraceQuery(WildlifeTestWorld.CommittedLocation, 20, channel, tick, 10), readings);
            return readings;
        }

        private AgentTraceDefinition Trace(string id, StimulusChannel channels)
        {
            var definition = Create<AgentTraceDefinition>();
            using var authored = new SerializedObject(definition);
            authored.FindProperty("id").stringValue = id;
            authored.FindProperty("channels").intValue = (int)channels;
            authored.FindProperty("defaultIntensity").floatValue = 1;
            authored.FindProperty("rangeMeters").floatValue = 20;
            authored.FindProperty("lifetimeTicks").intValue = 6;
            authored.ApplyModifiedPropertiesWithoutUndo();
            return definition;
        }

        private static void AddIntent(SerializedProperty intents, string id, string capability, string tag, string effect,
            string input, AnimationCurve curve, AgentTraceDefinition trace = null)
        {
            int index = intents.arraySize;
            intents.arraySize++;
            var intent = intents.GetArrayElementAtIndex(index);
            intent.FindPropertyRelative("id").stringValue = id;
            intent.FindPropertyRelative("requiredCapabilityId").stringValue = capability;
            intent.FindPropertyRelative("worldEffectId").stringValue = effect;
            intent.FindPropertyRelative("emittedTrace").objectReferenceValue = trace;
            SetStrings(intent.FindPropertyRelative("requiredPerceivedTags"), tag);
            var utility = intent.FindPropertyRelative("utility");
            utility.arraySize = 1;
            var row = utility.GetArrayElementAtIndex(0);
            row.FindPropertyRelative("inputId").stringValue = input;
            row.FindPropertyRelative("curve").animationCurveValue = curve;
        }

        private static void SetStrings(SerializedProperty array, params string[] values)
        {
            array.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).stringValue = values[i];
        }

        private T Create<T>() where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            assets.Add(asset);
            return asset;
        }

        public void Dispose()
        {
            foreach (var asset in assets) UnityEngine.Object.DestroyImmediate(asset);
        }
    }
}
