using System;
using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Timing;
using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Tutorial
{
    /// <summary>Runs one beat on the host thread. Owners route input edges and resolved facts with the attempt token.</summary>
    public sealed class TutorialBeatRunner
    {
        private readonly TimeOverrideService time;
        private readonly Func<string, bool> conditionMet;
        private readonly Func<TutorialBeatDefinition, ITutorialSnapshot> capture;
        private TutorialBeatDefinition beat;
        private ITutorialSnapshot snapshot;
        private TimeOverrideLease slow;
        private long nextAttempt;
        private int actionIndex;
        private bool traceAccepted;
        private double elapsed;

        public TutorialStatus Status { get; private set; }
        public long AttemptToken { get; private set; }
        public bool IsSlowing => slow != null;
        public TutorialTraceGuide TraceGuide =>
            AttemptToken != 0 && actionIndex == beat.Prompts.Count && !traceAccepted ? beat.TraceGuide : null;

        public TutorialPrompt Prompt => AttemptToken == 0 ? default :
            actionIndex < beat.Prompts.Count ? beat.Prompts[actionIndex] :
            TraceGuide != null ? beat.Prompts[actionIndex - 1] : default;

        public TutorialBeatRunner(TimeOverrideService time, Func<string, bool> conditionMet,
            Func<TutorialBeatDefinition, ITutorialSnapshot> capture)
        {
            this.time = time ?? throw new ArgumentNullException(nameof(time));
            this.conditionMet = conditionMet ?? throw new ArgumentNullException(nameof(conditionMet));
            this.capture = capture ?? throw new ArgumentNullException(nameof(capture));
        }

        public bool TryStart(TutorialBeatDefinition definition)
        {
            if (Status == TutorialStatus.Running)
                return false;
            if (definition == null)
                throw new ArgumentNullException(nameof(definition));
            definition.Validate();
            if (!string.IsNullOrWhiteSpace(definition.StartConditionId) && !conditionMet(definition.StartConditionId))
                return false;

            beat = definition;
            try
            {
                snapshot = capture(definition) ?? throw new InvalidOperationException(
                    $"No snapshot captured for tutorial beat '{definition.Id}'.");
                if (definition.SlowFactor < 1)
                    slow = time.Acquire(definition.SlowFactor);
                Status = TutorialStatus.Running;
                ResetAttempt();
                return true;
            }
            catch
            {
                Finish(TutorialStatus.Failed);
                throw;
            }
        }

        public bool Press(long attempt, string actionId)
        {
            if (!IsCurrent(attempt) || actionIndex == beat.Prompts.Count ||
                actionId != beat.Prompts[actionIndex].ActionId)
                return false;

            actionIndex++;
            CompleteIfReady();
            return true;
        }

        public bool SubmitTrace(long attempt, IReadOnlyList<Vector2> stroke, float viewportAspect)
        {
            var guide = TraceGuide;
            if (!IsCurrent(attempt) || guide == null)
                return false;

            if (!guide.Matches(stroke, viewportAspect))
            {
                Restore(retry: true);
                return false;
            }

            traceAccepted = true;
            CompleteIfReady();
            return true;
        }

        public bool ReportOutcome(long attempt, string outcomeId)
        {
            if (!IsCurrent(attempt) || string.IsNullOrWhiteSpace(outcomeId))
                return false;
            if (outcomeId == beat.FailureOutcomeId)
            {
                Restore(retry: true);
                return true;
            }
            if (outcomeId != beat.SuccessOutcomeId || !InputsComplete)
                return false;

            Finish(TutorialStatus.Completed);
            return true;
        }

        public void Advance(double unscaledSeconds)
        {
            if (!double.IsFinite(unscaledSeconds) || unscaledSeconds < 0)
                throw new ArgumentOutOfRangeException(nameof(unscaledSeconds));
            if (AttemptToken == 0 || beat.TimeoutSeconds == 0)
                return;

            elapsed += unscaledSeconds;
            if (elapsed >= beat.TimeoutSeconds)
                Restore(retry: true);
        }

        public void Cancel()
        {
            if (AttemptToken != 0)
                Restore(retry: false);
        }

        private bool IsCurrent(long attempt) => attempt != 0 && attempt == AttemptToken;

        private bool InputsComplete => actionIndex == beat.Prompts.Count && (beat.TraceGuide == null || traceAccepted);

        private void CompleteIfReady()
        {
            if (InputsComplete && string.IsNullOrWhiteSpace(beat.SuccessOutcomeId))
                Finish(TutorialStatus.Completed);
        }

        private void ResetAttempt()
        {
            actionIndex = 0;
            traceAccepted = false;
            elapsed = 0;
            AttemptToken = checked(++nextAttempt);
        }

        private void Restore(bool retry)
        {
            AttemptToken = 0;
            try
            {
                if (!snapshot.TryRestore())
                    Finish(TutorialStatus.Failed);
                else if (retry)
                    ResetAttempt();
                else
                    Finish(TutorialStatus.Cancelled);
            }
            catch
            {
                Finish(TutorialStatus.Failed);
                throw;
            }
        }

        private void Finish(TutorialStatus terminal)
        {
            AttemptToken = 0;
            Status = terminal;
            beat = null;
            var previous = snapshot;
            var lease = slow;
            snapshot = null;
            slow = null;
            try
            {
                lease?.Dispose();
            }
            finally
            {
                previous?.Dispose();
            }
        }
    }
}
