using System;

namespace MochiGrove.Gameplay.Runtime.Tutorial
{
    /// <summary>The host starts external cues once per token and resolves them after playback.</summary>
    public sealed class OpeningSequenceRunner
    {
        private readonly TutorialBeatRunner beats;
        private OpeningSequenceDefinition sequence;
        private int index;
        private long nextCue;
        private double elapsed;
        private float startBlack;
        private float startGradient;
        private bool ownsBeat;

        public TutorialStatus Status { get; private set; }
        public OpeningStepDefinition CurrentStep => sequence == null ? null : sequence.Steps[index];
        public long CueToken { get; private set; }
        public float BlackOpacity { get; private set; }
        public float GradientOpacity { get; private set; }
        public float TitleOpacity { get; private set; }
        public string TitleTextKey => CurrentStep?.Kind == OpeningStepKind.Title ? CurrentStep.TitleTextKey : null;

        public OpeningSequenceRunner(TutorialBeatRunner beats)
        {
            this.beats = beats ?? throw new ArgumentNullException(nameof(beats));
        }

        public void Start(OpeningSequenceDefinition definition)
        {
            if (Status == TutorialStatus.Running || beats.Status == TutorialStatus.Running)
                throw new InvalidOperationException("Finish the active tutorial before opening another sequence.");
            if (definition == null)
                throw new ArgumentNullException(nameof(definition));

            definition.Validate();
            sequence = definition;
            index = 0;
            Status = TutorialStatus.Running;
            EnterStep();
        }

        public void Advance(double unscaledSeconds, bool reduceMotion = false)
        {
            if (!double.IsFinite(unscaledSeconds) || unscaledSeconds < 0)
                throw new ArgumentOutOfRangeException(nameof(unscaledSeconds));
            if (Status != TutorialStatus.Running)
                return;

            var step = CurrentStep;
            if (step.Kind == OpeningStepKind.GuidedBeat)
            {
                AdvanceBeat(step.Beat, unscaledSeconds);
                return;
            }

            elapsed = Math.Min(elapsed + unscaledSeconds, step.Seconds);
            if (step.IsCue)
            {
                if (elapsed >= step.Seconds)
                    Finish(TutorialStatus.Failed);
                return;
            }

            Present(step, (float)(elapsed / step.Seconds), reduceMotion);
            if (elapsed >= step.Seconds)
                MoveNext();
        }

        public bool ResolveCue(long token, bool completed)
        {
            if (token == 0 || token != CueToken)
                return false;

            if (completed)
                MoveNext();
            else
                Finish(TutorialStatus.Failed);
            return true;
        }

        public void Cancel()
        {
            if (Status != TutorialStatus.Running)
                return;

            try
            {
                if (ownsBeat)
                    beats.Cancel();
            }
            finally
            {
                Finish(ownsBeat && beats.Status == TutorialStatus.Failed
                    ? TutorialStatus.Failed : TutorialStatus.Cancelled);
            }
        }

        private void AdvanceBeat(TutorialBeatDefinition definition, double seconds)
        {
            try
            {
                if (!ownsBeat)
                {
                    if (beats.Status == TutorialStatus.Running)
                        throw new InvalidOperationException("The opening sequence needs exclusive access to its beat runner.");
                    ownsBeat = beats.TryStart(definition);
                    return;
                }

                if (beats.Status == TutorialStatus.Running)
                    beats.Advance(seconds);
                if (beats.Status == TutorialStatus.Completed)
                    MoveNext();
                else if (beats.Status != TutorialStatus.Running)
                    Finish(TutorialStatus.Failed);
            }
            catch
            {
                Finish(TutorialStatus.Failed);
                throw;
            }
        }

        private void MoveNext()
        {
            if (++index == sequence.Steps.Count)
                Finish(TutorialStatus.Completed);
            else
                EnterStep();
        }

        private void EnterStep()
        {
            var step = CurrentStep;
            elapsed = 0;
            ownsBeat = false;
            CueToken = step.IsCue ? checked(++nextCue) : 0;
            TitleOpacity = 0;
            if (step.Kind == OpeningStepKind.BlackPulse || step.Kind == OpeningStepKind.FadeIn)
            {
                BlackOpacity = 1;
                GradientOpacity = 0;
            }
            startBlack = BlackOpacity;
            startGradient = GradientOpacity;
            Present(step, 0, false);
        }

        private void Present(OpeningStepDefinition step, float fraction, bool reduceMotion)
        {
            switch (step.Kind)
            {
                case OpeningStepKind.BlackPulse:
                    double phase = (elapsed % step.PulsePeriodSeconds) / step.PulsePeriodSeconds;
                    double pulse = reduceMotion ? 1 : 1 - step.PulseDepth * (1 + Math.Cos(2 * Math.PI * phase)) / 2;
                    GradientOpacity = step.GradientOpacity * fraction * (float)pulse;
                    break;
                case OpeningStepKind.Brighten:
                case OpeningStepKind.FadeIn:
                    BlackOpacity = startBlack * (1 - fraction);
                    GradientOpacity = startGradient * (1 - fraction);
                    break;
                case OpeningStepKind.FadeOut:
                    BlackOpacity = startBlack + (1 - startBlack) * fraction;
                    GradientOpacity = startGradient * (1 - fraction);
                    break;
                case OpeningStepKind.Title:
                    TitleOpacity = step.TitleFadeSeconds == 0 ? 1 :
                        (float)Math.Min(1, Math.Min(elapsed, step.Seconds - elapsed) / step.TitleFadeSeconds);
                    break;
            }
        }

        private void Finish(TutorialStatus terminal)
        {
            Status = terminal;
            sequence = null;
            ownsBeat = false;
            CueToken = 0;
            BlackOpacity = 0;
            GradientOpacity = 0;
            TitleOpacity = 0;
        }
    }
}
