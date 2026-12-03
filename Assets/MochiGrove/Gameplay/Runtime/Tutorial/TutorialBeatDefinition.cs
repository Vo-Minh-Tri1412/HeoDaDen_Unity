using System;
using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Tutorial
{
    // TODO(author): supply action bindings, string keys, timing and trace points in the beat assets.
    [CreateAssetMenu(menuName = "MochiGrove/Tutorial/Guided Beat")]
    public sealed class TutorialBeatDefinition : ScriptableObject
    {
        [SerializeField] private string id;
        [SerializeField] private string startConditionId;
        [SerializeField, Range(0, 1)] private float slowFactor = 1;
        [SerializeField, Min(0)] private float timeoutSeconds;
        [SerializeField] private TutorialPrompt[] prompts = Array.Empty<TutorialPrompt>();
        [SerializeField] private bool useTraceGuide;
        [SerializeField] private TutorialTraceGuide traceGuide = new TutorialTraceGuide();
        [SerializeField] private string successOutcomeId;
        [SerializeField] private string failureOutcomeId;

        public string Id => id;
        public string StartConditionId => startConditionId;
        public float SlowFactor => slowFactor;
        public float TimeoutSeconds => timeoutSeconds;
        public IReadOnlyList<TutorialPrompt> Prompts => prompts;
        public TutorialTraceGuide TraceGuide => useTraceGuide ? traceGuide : null;
        public string SuccessOutcomeId => successOutcomeId;
        public string FailureOutcomeId => failureOutcomeId;

        internal void Validate()
        {
            if (string.IsNullOrWhiteSpace(id) || !float.IsFinite(slowFactor) || slowFactor <= 0 || slowFactor > 1 ||
                !float.IsFinite(timeoutSeconds) || timeoutSeconds < 0 || prompts == null ||
                (prompts.Length == 0 && string.IsNullOrWhiteSpace(successOutcomeId)) ||
                (useTraceGuide && (prompts.Length == 0 || traceGuide == null || !traceGuide.IsValid())) ||
                (!string.IsNullOrWhiteSpace(successOutcomeId) && successOutcomeId == failureOutcomeId))
                throw new ArgumentException($"Invalid tutorial beat '{id}'.");

            foreach (var prompt in prompts)
                if (string.IsNullOrWhiteSpace(prompt.ActionId))
                    throw new ArgumentException($"Missing action ID in tutorial beat '{id}'.");
        }
    }
}
