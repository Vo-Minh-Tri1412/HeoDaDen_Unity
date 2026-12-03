using System;
using MochiGrove.Gameplay.Runtime.Tutorial;
using NUnit.Framework;

namespace MochiGrove.Gameplay.Tests.EditMode.Tutorial
{
    public sealed class OpeningSequenceTests
    {
        [Test]
        public void FrameRunsPulseBrightenCuesTitleAndFadeInAuthoredOrder()
        {
            using var fixture = new TutorialFixture();
            var opening = fixture.Opening;
            var sequence = fixture.Sequence(null, OpeningStepKind.BlackPulse, OpeningStepKind.Dialogue,
                OpeningStepKind.Brighten, OpeningStepKind.Camera, OpeningStepKind.Title,
                OpeningStepKind.FadeOut, OpeningStepKind.FadeIn);
            opening.Start(sequence);
            Assert.That(opening.BlackOpacity, Is.EqualTo(1));
            Assert.That(opening.GradientOpacity, Is.Zero);
            opening.Advance(0.5);
            Assert.That(opening.GradientOpacity, Is.GreaterThan(0));
            opening.Advance(1.5);

            long dialogue = opening.CueToken;
            Assert.That(opening.BlackOpacity, Is.EqualTo(1));
            Assert.That(opening.CurrentStep.DialogueHookId, Is.EqualTo("fixture.hook"));
            Assert.That(opening.CurrentStep.DialogueId, Is.EqualTo("fixture.dialogue"));
            opening.Advance(1);
            Assert.That(opening.CueToken, Is.EqualTo(dialogue));
            Assert.That(opening.ResolveCue(dialogue, completed: true), Is.True);
            opening.Advance(1);
            Assert.That(opening.BlackOpacity, Is.EqualTo(0.5f));
            opening.Advance(1);

            Assert.That(opening.BlackOpacity, Is.Zero);
            Assert.That(opening.CurrentStep.CameraId, Is.EqualTo("fixture.camera"));
            Assert.That(opening.ResolveCue(dialogue, completed: true), Is.False);
            Assert.That(opening.ResolveCue(opening.CueToken, completed: true), Is.True);
            Assert.That(opening.TitleTextKey, Is.EqualTo("fixture.title"));
            opening.Advance(0.25);
            Assert.That(opening.TitleOpacity, Is.EqualTo(0.5f));
            opening.Advance(1.75);
            Assert.That(opening.TitleTextKey, Is.Null);
            opening.Advance(1);
            Assert.That(opening.BlackOpacity, Is.EqualTo(0.5f));
            opening.Advance(1);
            Assert.That(opening.BlackOpacity, Is.EqualTo(1));
            opening.Advance(2);
            Assert.That(opening.Status, Is.EqualTo(TutorialStatus.Completed));
            Assert.That(opening.BlackOpacity, Is.Zero);
        }

        [Test]
        public void ReducedMotionUsesAnIncreasingGradientWithoutPulseTroughs()
        {
            using var fixture = new TutorialFixture();
            var opening = fixture.Opening;
            var sequence = fixture.Sequence(null, OpeningStepKind.BlackPulse, OpeningStepKind.Brighten);
            opening.Start(sequence);
            opening.Advance(0.5);
            float peak = opening.GradientOpacity;
            opening.Advance(0.5);
            Assert.That(opening.GradientOpacity, Is.EqualTo(peak));
            opening.Cancel();

            opening.Start(sequence);
            opening.Advance(0.5, reduceMotion: true);
            Assert.That(opening.GradientOpacity, Is.EqualTo(peak));
            opening.Advance(0.5, reduceMotion: true);
            Assert.That(opening.GradientOpacity, Is.GreaterThan(peak));
        }

        [Test]
        public void OpeningAwaitsTheStartConditionAndStaysOnTheGuidedStepAfterAMiss()
        {
            using var fixture = new TutorialFixture { Ready = false };
            var opening = fixture.Opening;
            var beats = fixture.Beats;
            var beat = fixture.Beat(new[] { "cast" }, condition: "fixture.ready", success: "hit", failure: "miss");
            opening.Start(fixture.Sequence(beat, OpeningStepKind.GuidedBeat, OpeningStepKind.Camera));

            opening.Advance(5);
            Assert.That(beats.AttemptToken, Is.Zero);
            Assert.That(opening.Status, Is.EqualTo(TutorialStatus.Running));
            fixture.Ready = true;
            opening.Advance(0);
            beats.Press(beats.AttemptToken, "cast");
            beats.ReportOutcome(beats.AttemptToken, "miss");
            opening.Advance(1);
            Assert.That(opening.CurrentStep.Kind, Is.EqualTo(OpeningStepKind.GuidedBeat));
            Assert.That(beats.Prompt.ActionId, Is.EqualTo("cast"));
            Assert.That(fixture.Snapshot.Restores, Is.EqualTo(1));

            beats.Press(beats.AttemptToken, "cast");
            beats.ReportOutcome(beats.AttemptToken, "hit");
            opening.Advance(0);
            Assert.That(opening.CurrentStep.Kind, Is.EqualTo(OpeningStepKind.Camera));
            Assert.That(fixture.Captures, Is.EqualTo(1));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void RejectedOrTimedOutCueClearsFrameAndInvalidatesItsToken(bool expires)
        {
            using var fixture = new TutorialFixture();
            var opening = fixture.Opening;
            var sequence = fixture.Sequence(null, OpeningStepKind.BlackPulse, OpeningStepKind.Dialogue);
            opening.Start(sequence);
            opening.Advance(2);
            long first = opening.CueToken;

            if (expires)
                opening.Advance(2);
            else
                opening.ResolveCue(first, completed: false);

            Assert.That(opening.Status, Is.EqualTo(TutorialStatus.Failed));
            Assert.That(opening.BlackOpacity, Is.Zero);
            Assert.That(opening.GradientOpacity, Is.Zero);
            Assert.That(opening.CueToken, Is.Zero);
            opening.Start(sequence);
            opening.Advance(2);
            Assert.That(opening.ResolveCue(first, completed: true), Is.False);
        }

        [Test]
        public void CancellingOpeningRestoresOnlyTheActiveBeatAndClearsScreen()
        {
            using var fixture = new TutorialFixture { WorldValue = 6 };
            var opening = fixture.Opening;
            var beat = fixture.Beat(new[] { "draw" });
            opening.Start(fixture.Sequence(beat, OpeningStepKind.BlackPulse, OpeningStepKind.GuidedBeat));
            opening.Advance(2);
            opening.Advance(0);
            fixture.WorldValue = 4;

            opening.Cancel();

            Assert.That(fixture.WorldValue, Is.EqualTo(6));
            Assert.That(opening.BlackOpacity, Is.Zero);
            Assert.That(opening.Status, Is.EqualTo(TutorialStatus.Cancelled));
            Assert.That(fixture.Beats.Status, Is.EqualTo(TutorialStatus.Cancelled));
            Assert.That(fixture.Time.ActiveLeaseCount, Is.Zero);
        }

        [Test]
        public void InvalidLaterBeatIsRejectedBeforeTheScreenTurnsBlack()
        {
            using var fixture = new TutorialFixture();
            var sequence = fixture.Sequence(null, OpeningStepKind.BlackPulse, OpeningStepKind.GuidedBeat);
            Assert.Throws<ArgumentException>(() => fixture.Opening.Start(sequence));
            Assert.That(fixture.Opening.BlackOpacity, Is.Zero);
            Assert.That(fixture.Opening.Status, Is.EqualTo(TutorialStatus.Idle));
        }
    }
}
