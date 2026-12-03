using System;
using MochiGrove.Gameplay.Runtime.Tutorial;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.Gameplay.Tests.EditMode.Tutorial
{
    public sealed class TutorialBeatTests
    {
        [Test]
        public void StartConditionGatesCaptureAndCaptureHappensBeforeSlowTime()
        {
            using var fixture = new TutorialFixture { Ready = false };
            var beat = fixture.Beat(new[] { "grab" }, condition: "fixture.ready");
            Assert.That(fixture.Beats.TryStart(beat), Is.False);
            Assert.That(fixture.Captures, Is.Zero);

            fixture.Ready = true;
            Assert.That(fixture.Beats.TryStart(beat), Is.True);
            Assert.That(fixture.ScaleAtCapture, Is.EqualTo(0.8f));
            Assert.That(fixture.Time.EffectiveScale, Is.EqualTo(0.4f));
            Assert.That(fixture.Beats.TryStart(beat), Is.False);
        }

        [Test]
        public void WrongInputDoesNotSkipAimAndSuccessWaitsForTheCastOutcome()
        {
            using var fixture = new TutorialFixture();
            var beats = fixture.Beats;
            beats.TryStart(fixture.Beat(new[] { "aim", "draw" }, success: "hit"));
            long attempt = beats.AttemptToken;

            Assert.That(beats.Press(attempt, "draw"), Is.False);
            Assert.That(beats.Prompt.ActionId, Is.EqualTo("aim"));
            Assert.That(beats.Press(attempt, "aim"), Is.True);
            Assert.That(beats.ReportOutcome(attempt, "hit"), Is.False);
            Assert.That(beats.Press(attempt, "draw"), Is.True);
            Assert.That(beats.ReportOutcome(attempt, "other-target"), Is.False);
            Assert.That(beats.ReportOutcome(attempt, "hit"), Is.True);
            Assert.That(beats.Status, Is.EqualTo(TutorialStatus.Completed));
            Assert.That(fixture.Snapshot.Restores, Is.Zero);
            Assert.That(fixture.Snapshot.Disposed, Is.True);
        }

        [Test]
        public void MissRestoresTheSameBeatAndLateOldHitCannotCompleteTheRetry()
        {
            using var fixture = new TutorialFixture { WorldValue = 12 };
            var beats = fixture.Beats;
            beats.TryStart(fixture.Beat(new[] { "aim", "draw" }, success: "hit", failure: "miss"));
            long first = beats.AttemptToken;
            beats.Press(first, "aim");
            beats.Press(first, "draw");
            fixture.WorldValue = 3;
            Assert.That(beats.ReportOutcome(first, "miss"), Is.True);

            long retry = beats.AttemptToken;
            Assert.That(retry, Is.GreaterThan(first));
            Assert.That(fixture.WorldValue, Is.EqualTo(12));
            Assert.That(fixture.Captures, Is.EqualTo(1));
            Assert.That(fixture.Snapshot.Restores, Is.EqualTo(1));
            Assert.That(fixture.Time.EffectiveScale, Is.EqualTo(0.4f));
            Assert.That(beats.Prompt.ActionId, Is.EqualTo("aim"));
            Assert.That(beats.Press(first, "aim"), Is.False);
            beats.Press(retry, "aim");
            beats.Press(retry, "draw");
            Assert.That(beats.ReportOutcome(first, "hit"), Is.False);
            Assert.That(beats.ReportOutcome(first, "miss"), Is.False);
            Assert.That(beats.ReportOutcome(retry, "hit"), Is.True);
        }

        [Test]
        public void TraceChecksOrderedWaypointsEvenWhenSeveralFallOnOneSampleSegment()
        {
            using var fixture = new TutorialFixture();
            var first = new Vector2(0.5f, 0.5f);
            var bend = new Vector2(0.7f, 0.5f);
            var end = new Vector2(0.7f, 0.8f);
            var beat = fixture.Beat(new[] { "draw" },
                path: new[] { first, new Vector2(0.6f, 0.5f), bend, end }, success: "hit");
            var beats = fixture.Beats;
            beats.TryStart(beat);
            long attempt = beats.AttemptToken;

            Assert.That(beats.TraceGuide, Is.Null);
            Assert.That(beats.SubmitTrace(attempt, new[] { first, bend, end }, 2), Is.False);
            beats.Press(attempt, "draw");
            Assert.That(beats.TraceGuide, Is.SameAs(beat.TraceGuide));
            Assert.That(beats.ReportOutcome(attempt, "hit"), Is.False);
            Assert.That(beats.SubmitTrace(attempt, new[] { first, end }, 2), Is.False);
            Assert.That(fixture.Snapshot.Restores, Is.EqualTo(1));

            long retry = beats.AttemptToken;
            Assert.That(beats.SubmitTrace(attempt, new[] { first, bend, end }, 2), Is.False);
            beats.Press(retry, "draw");
            Assert.That(beats.SubmitTrace(retry, new[] { first, bend, end }, 2), Is.True);
            Assert.That(beats.TraceGuide, Is.Null);
            Assert.That(beats.Status, Is.EqualTo(TutorialStatus.Running));
            Assert.That(beats.ReportOutcome(retry, "hit"), Is.True);
        }

        [Test]
        public void ReversedStrokeRestartsEvenWithBothEndsOnTheGuide()
        {
            using var fixture = new TutorialFixture();
            var first = new Vector2(0.5f, 0.5f);
            var left = new Vector2(0.2f, 0.5f);
            var top = new Vector2(0.5f, 0.8f);
            var beats = fixture.Beats;
            beats.TryStart(fixture.Beat(new[] { "draw" }, path: new[] { first, left, top, first }));
            long attempt = beats.AttemptToken;
            beats.Press(attempt, "draw");
            Assert.That(beats.SubmitTrace(attempt, new[] { first, top, left, first }, 1), Is.False);
            Assert.That(beats.AttemptToken, Is.GreaterThan(attempt));
        }

        [Test]
        public void TimeoutCountsUnscaledTimeAndResetsTheWholeInputSequence()
        {
            using var fixture = new TutorialFixture();
            var beats = fixture.Beats;
            beats.TryStart(fixture.Beat(new[] { "aim", "draw" }, timeout: 1));
            long first = beats.AttemptToken;
            beats.Press(first, "aim");
            beats.Advance(0.75);
            Assert.That(beats.AttemptToken, Is.EqualTo(first));
            beats.Advance(0.25);

            long retry = beats.AttemptToken;
            Assert.That(retry, Is.GreaterThan(first));
            Assert.That(beats.Prompt.ActionId, Is.EqualTo("aim"));
            beats.Advance(0.75);
            Assert.That(beats.AttemptToken, Is.EqualTo(retry));
        }

        [Test]
        public void CancellingRestoresSnapshotWithoutReleasingDrawOrPauseSlowTime()
        {
            using var fixture = new TutorialFixture { WorldValue = 7 };
            using var draw = fixture.Time.Acquire(0.25f);
            using var pause = fixture.Time.Acquire(0);
            fixture.Beats.TryStart(fixture.Beat(new[] { "grab" }));
            fixture.WorldValue = 8;

            fixture.Beats.Cancel();
            Assert.That(fixture.WorldValue, Is.EqualTo(7));
            Assert.That(fixture.Beats.Status, Is.EqualTo(TutorialStatus.Cancelled));
            Assert.That(fixture.Time.EffectiveScale, Is.Zero);
            Assert.That(fixture.Time.ActiveLeaseCount, Is.EqualTo(2));
            pause.Dispose();
            Assert.That(fixture.Time.EffectiveScale, Is.EqualTo(0.2f));
        }

        [Test]
        public void RestoreFailureStopsTheBeatAndClearsItsLeaseAndPrompt()
        {
            using var fixture = new TutorialFixture { CanRestore = false };
            var beats = fixture.Beats;
            beats.TryStart(fixture.Beat(new[] { "draw" }, failure: "miss"));
            beats.ReportOutcome(beats.AttemptToken, "miss");

            Assert.That(beats.Status, Is.EqualTo(TutorialStatus.Failed));
            Assert.That(beats.AttemptToken, Is.Zero);
            Assert.That(beats.Prompt.ActionId, Is.Null);
            Assert.That(fixture.Time.ActiveLeaseCount, Is.Zero);
            Assert.That(fixture.Snapshot.Disposed, Is.True);
        }

        [Test]
        public void InvalidSnapshotSetupAndInvalidDefinitionsCannotStartSlowTime()
        {
            using var fixture = new TutorialFixture();
            var invalid = fixture.Beat(new[] { "draw" }, success: "same", failure: "same");
            Assert.Throws<ArgumentException>(() => fixture.Beats.TryStart(invalid));
            Assert.That(fixture.Captures, Is.Zero);

            var valid = fixture.Beat(new[] { "grab" });
            var noSnapshot = new TutorialBeatRunner(fixture.Time, _ => true, _ => null);
            Assert.Throws<InvalidOperationException>(() => noSnapshot.TryStart(valid));
            Assert.That(noSnapshot.Status, Is.EqualTo(TutorialStatus.Failed));
            Assert.That(fixture.Time.ActiveLeaseCount, Is.Zero);
        }
    }
}
