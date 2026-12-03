using System.Collections.Generic;
using MochiGrove.Dialogue.Runtime;
using MochiGrove.Dialogue.Runtime.Definitions;
using MochiGrove.Dialogue.Runtime.Ports;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using NUnit.Framework;
using static MochiGrove.Dialogue.Tests.EditMode.Runtime.DialogueFixture;

namespace MochiGrove.Dialogue.Tests.EditMode.Runtime
{
    public sealed class DialoguePersistenceTests
    {
        [Test]
        public void InterruptedOnceDoesNotCompleteButAdmissionCooldownSurvives()
        {
            var world = new DialogueTestWorld();
            var catalog = Catalog(new[] { Bark(once: true, cooldown: 1) });
            var runtime = new DialogueRuntime(Attempt, catalog, world);
            Open(runtime, world);
            runtime.Interrupt(world.Guard, 1);
            var snapshot = runtime.CaptureSnapshot();

            Assert.That(snapshot.Rows, Has.Count.EqualTo(1));
            Assert.That(snapshot.Rows[0].NextEligibleTick, Is.EqualTo(60));
            Assert.That(snapshot.Rows[0].CompletedOnce, Is.False);
            Assert.That(runtime.TryRestoreSnapshot(snapshot, 1), Is.True);
            runtime.Raise(Occurrence(world, "early", raised: 59, expires: 150));
            runtime.Step(59);
            NoSession(runtime);
            runtime.Raise(Occurrence(world, "allowed", raised: 60, expires: 150));
            runtime.Step(60);
            Assert.That(View(runtime).Phase, Is.EqualTo(DialogueViewPhase.Bark));
        }

        [Test]
        public void NaturalBarkCompletesOnceAcrossIncarnationsAndResetsForNewAttempt()
        {
            var world = new DialogueTestWorld();
            var catalog = Catalog(new[] { Bark(once: true) });
            var runtime = new DialogueRuntime(Attempt, catalog, world);
            Open(runtime, world);
            runtime.Step(30);
            var snapshot = runtime.CaptureSnapshot();
            Assert.That(snapshot.Rows[0].CompletedOnce, Is.True);

            var reincarnated = new SubjectRef(SubjectKind.Agent, world.Guard.InstanceId, world.Guard.Generation + 1);
            var restored = new DialogueRuntime(Attempt, catalog, world);
            Assert.That(restored.TryRestoreSnapshot(snapshot, 30), Is.True);
            restored.Raise(Occurrence(world, "respawn", raised: 31, initiator: reincarnated));
            restored.Step(31);
            NoSession(restored);

            var newAttempt = new DialogueRuntime("retry-attempt", catalog, world);
            Assert.That(newAttempt.TryRestoreSnapshot(snapshot, 30), Is.False);
            Open(newAttempt, world);
        }

        [Test]
        public void V8RestoreLeavesViewAndPendingHooksEmptyAndRemovesCurrentAudio()
        {
            var world = new DialogueTestWorld();
            var talk = Talk(Line(), new[] { End() });
            var runtime = new DialogueRuntime(Attempt, Catalog(new[] { talk }), world);
            var starts = new List<DialogueLineStarted>();
            var stops = new List<DialogueLineStarted>();
            var ended = new List<DialogueEnded>();
            runtime.LineStarted += starts.Add;
            runtime.LineStopped += stops.Add;
            runtime.Ended += ended.Add;
            Open(runtime, world);
            runtime.Raise(Occurrence(world, "pending", raised: 2));
            Assert.That(runtime.TryRestoreSnapshot(null, 0), Is.True);
            runtime.Step(2);

            Assert.That(starts, Has.Count.EqualTo(1));
            Assert.That(stops, Has.Count.EqualTo(1));
            Assert.That(ended, Is.Empty);
            Assert.That(world.ReleaseCount, Is.EqualTo(1));
            Assert.That(runtime.CaptureSnapshot().Rows, Is.Empty);
            NoSession(runtime);
        }

        [Test]
        public void RestoreResolvesAliasesSkipsRemovedRowsAndRejectsInvalidSectionsAtomically()
        {
            var world = new DialogueTestWorld();
            var catalog = Catalog(new[] { Bark(once: true) },
                aliases: new[] { new DialogueAlias("old", "bark") });
            var runtime = new DialogueRuntime(Attempt, catalog, world);
            var missing = new List<string>();
            runtime.Diagnostic += (kind, id) =>
            {
                if (kind == DialogueDiagnosticKind.MissingDefinition)
                    missing.Add(id);
            };
            var old = new DialogueRepeatRead("old", "guard", "traveler", 40, true);
            var removed = new DialogueRepeatRead("removed", "guard", "traveler", 40, true);
            var valid = new DialogueHistorySnapshot(1, Attempt, new[] { old, removed });
            Assert.That(runtime.TryRestoreSnapshot(valid, 10), Is.True);
            Assert.That(runtime.TryRestoreSnapshot(valid, 10), Is.True);
            Assert.That(missing, Is.EqualTo(new[] { "removed" }));
            Assert.That(runtime.TryRestoreSnapshot(new DialogueHistorySnapshot(2, Attempt, valid.Rows), 10), Is.False);
            Assert.That(runtime.TryRestore(new[] { old, new DialogueRepeatRead("bark", "guard", "traveler", 0, false) },
                10), Is.False);
            Assert.That(runtime.TryRestore(new[] { new DialogueRepeatRead("bark", "guard", null, -1, true) }, 10),
                Is.False);
            var rows = runtime.CaptureSnapshot().Rows;
            Assert.That(rows, Has.Count.EqualTo(1));
            Assert.That(rows[0].DialogueId, Is.EqualTo("bark"));
            Assert.That(rows[0].CompletedOnce, Is.True);
        }

        [Test]
        public void FastForwardDropsLocalPresentationAndNeverPlaysItAfterRest()
        {
            var world = new DialogueTestWorld();
            var runtime = new DialogueRuntime(Attempt, Catalog(new[] { Bark() }), world);
            var onsets = new List<DialogueLineStarted>();
            runtime.LineStarted += onsets.Add;
            Open(runtime, world);
            runtime.Raise(Occurrence(world, "future", raised: 10));
            runtime.SetFastForward(true, 1);
            Assert.That(runtime.Raise(Occurrence(world, "catchup", raised: 2)), Is.EqualTo(DialogueSubmit.Expired));
            runtime.Step(15);
            runtime.SetFastForward(false, 16);
            runtime.Step(16);
            NoSession(runtime);
            Assert.That(onsets, Has.Count.EqualTo(1));
        }
    }
}
