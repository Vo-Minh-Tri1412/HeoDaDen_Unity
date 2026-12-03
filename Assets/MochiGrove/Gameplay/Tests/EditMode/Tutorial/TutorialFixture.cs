using System;
using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Timing;
using MochiGrove.Gameplay.Runtime.Tutorial;
using UnityEditor;
using UnityEngine;

namespace MochiGrove.Gameplay.Tests.EditMode.Tutorial
{
    internal sealed class TutorialFixture : IDisposable
    {
        private readonly List<ScriptableObject> assets = new List<ScriptableObject>();
        public TimeOverrideService Time { get; } = new TimeOverrideService(new MemoryTimeBackend());
        public TutorialBeatRunner Beats { get; }
        public OpeningSequenceRunner Opening { get; }
        public TutorialTestSnapshot Snapshot { get; private set; }
        public bool Ready { get; set; } = true;
        public bool CanRestore { get; set; } = true;
        public float ScaleAtCapture { get; private set; }
        public int WorldValue { get; set; }
        public int Captures { get; private set; }

        public TutorialFixture()
        {
            Beats = new TutorialBeatRunner(Time, id => id == "fixture.ready" && Ready, Capture);
            Opening = new OpeningSequenceRunner(Beats);
        }

        private ITutorialSnapshot Capture(TutorialBeatDefinition definition)
        {
            Captures++;
            int before = WorldValue;
            ScaleAtCapture = Time.EffectiveScale;
            Snapshot = new TutorialTestSnapshot(() =>
            {
                if (!CanRestore)
                    return false;
                WorldValue = before;
                return true;
            });
            return Snapshot;
        }

        // TODO(author): fixture timings, action IDs, and path are test values only.
        public TutorialBeatDefinition Beat(string[] actions, string condition = "",
            float slow = 0.5f, float timeout = 0, Vector2[] path = null, float tolerance = 0.04f,
            string success = "", string failure = "")
        {
            var beat = ScriptableObject.CreateInstance<TutorialBeatDefinition>();
            assets.Add(beat);
            using var edit = new SerializedObject(beat);
            edit.FindProperty("id").stringValue = "fixture.beat";
            edit.FindProperty("startConditionId").stringValue = condition;
            edit.FindProperty("slowFactor").floatValue = slow;
            edit.FindProperty("timeoutSeconds").floatValue = timeout;
            edit.FindProperty("successOutcomeId").stringValue = success;
            edit.FindProperty("failureOutcomeId").stringValue = failure;
            var prompts = edit.FindProperty("prompts");
            prompts.arraySize = actions.Length;
            for (int i = 0; i < actions.Length; i++)
                prompts.GetArrayElementAtIndex(i).FindPropertyRelative("actionId").stringValue = actions[i];

            if (path != null)
            {
                edit.FindProperty("useTraceGuide").boolValue = true;
                var guide = edit.FindProperty("traceGuide");
                guide.FindPropertyRelative("tolerance").floatValue = tolerance;
                var points = guide.FindPropertyRelative("points");
                points.arraySize = path.Length;
                for (int i = 0; i < path.Length; i++)
                    points.GetArrayElementAtIndex(i).vector2Value = path[i];
            }

            edit.ApplyModifiedPropertiesWithoutUndo();
            return beat;
        }

        // TODO(author): cue identifiers and presentation values are test data.
        public OpeningSequenceDefinition Sequence(TutorialBeatDefinition beat, params OpeningStepKind[] kinds)
        {
            var sequence = ScriptableObject.CreateInstance<OpeningSequenceDefinition>();
            assets.Add(sequence);
            using var edit = new SerializedObject(sequence);
            edit.FindProperty("id").stringValue = "fixture.sequence";
            var steps = edit.FindProperty("steps");
            steps.arraySize = kinds.Length;
            for (int i = 0; i < kinds.Length; i++)
            {
                var step = steps.GetArrayElementAtIndex(i);
                step.FindPropertyRelative("kind").enumValueIndex = (int)kinds[i];
                step.FindPropertyRelative("seconds").floatValue = 2;
                step.FindPropertyRelative("pulsePeriodSeconds").floatValue = 1;
                step.FindPropertyRelative("pulseDepth").floatValue = 0.5f;
                step.FindPropertyRelative("gradientOpacity").floatValue = 0.75f;
                step.FindPropertyRelative("titleFadeSeconds").floatValue = 0.5f;
                step.FindPropertyRelative("dialogueHookId").stringValue = "fixture.hook";
                step.FindPropertyRelative("dialogueId").stringValue = "fixture.dialogue";
                step.FindPropertyRelative("cameraId").stringValue = "fixture.camera";
                step.FindPropertyRelative("titleTextKey").stringValue = "fixture.title";
                step.FindPropertyRelative("beat").objectReferenceValue = beat;
            }
            edit.ApplyModifiedPropertiesWithoutUndo();
            return sequence;
        }

        public void Dispose()
        {
            Opening.Cancel();
            Beats.Cancel();
            Time.Dispose();
            foreach (var asset in assets)
                UnityEngine.Object.DestroyImmediate(asset);
        }
    }
}
