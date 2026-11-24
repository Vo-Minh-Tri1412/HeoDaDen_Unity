#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using MochiGrove.NpcReaction.Demo;
using MochiGrove.NpcReaction.Runtime;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MochiGrove.NpcReaction.Tests.PlayMode
{
    public sealed class ReactionLabTests
    {
        private const string ScenePath = "Assets/MochiGrove/NpcReaction/Scenes/ReactionLab.unity";
        private ReactionLab lab;
        private readonly List<ReactionNotice> reports = new List<ReactionNotice>();

        [UnitySetUp]
        public IEnumerator OpenLab()
        {
            reports.Clear();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            foreach (var root in SceneManager.GetSceneByPath(ScenePath).GetRootGameObjects())
                if (root.TryGetComponent(out ReactionLab found)) lab = found;
            Assert.That(lab, Is.Not.Null);
            lab.enabled = false;
            lab.ResetLab();
            lab.Civilian.Notice += reports.Add;
            lab.Scout.Notice += reports.Add;
        }

        [UnityTearDown]
        public IEnumerator CloseLab()
        {
            if (lab)
            {
                lab.Civilian.Notice -= reports.Add;
                lab.Scout.Notice -= reports.Add;
                var scene = lab.gameObject.scene;
                SceneManager.CreateScene("ReactionLabTestCleanup");
                yield return SceneManager.UnloadSceneAsync(scene);
            }
            lab = null;
        }

        [Test]
        public void LowWallBlocksSmallTargetYetLetsBothRecognizeTallTargetAfterDwell()
        {
            lab.SelectScenario(2);
            Steps(.8f);
            Assert.That(lab.Civilian.Memory.Visible, Is.False);
            Assert.That(lab.Scout.Memory.Visible, Is.False);
            Assert.That(reports, Is.Empty);

            lab.ResetLab();
            lab.SelectScenario(3);
            Steps(.2f);
            Assert.That(lab.Civilian.Memory.Visible, Is.True);
            Assert.That(lab.Scout.Memory.Visible, Is.True);
            Assert.That(lab.Civilian.Memory.ConfirmedIdentity, Is.Null);
            Assert.That(reports, Is.Empty);
            Steps(.6f);
            var civilian = reports.Find(x => x.Kind == ReactionNoticeKind.PublicWarning);
            var scout = reports.Find(x => x.Kind == ReactionNoticeKind.InternalReport);
            Assert.That(civilian.Observer, Is.SameAs(lab.Civilian));
            Assert.That(scout.Observer, Is.SameAs(lab.Scout));
            Assert.That(civilian.Identity, Is.EqualTo(lab.TallTarget.Identity));
            Assert.That(scout.FirstWitnessedAt, Is.EqualTo(civilian.FirstWitnessedAt));
            Assert.That(lab.Civilian.CurrentAction, Is.EqualTo(ReactionAction.PublicWarning));
            Assert.That(lab.Scout.CurrentAction, Is.EqualTo(ReactionAction.InternalReport));
        }

        [Test]
        public void HighWallAndSightLimitsBlockConfirmation()
        {
            lab.SelectScenario(4);
            Steps(.8f);
            Assert.That(lab.Civilian.Memory.Visible, Is.False);
            Assert.That(lab.Scout.Memory.Visible, Is.False);
            Assert.That(reports, Is.Empty);

            lab.SelectScenario(1);
            var eyes = lab.Civilian.transform.Find("Eyes");
            var sensor = new ReactionSensor();
            Assert.That(sensor.Sample(eyes, lab.SmallTarget, 18, 140, 1).Visible, Is.True);
            Assert.That(sensor.Sample(eyes, lab.SmallTarget, 2, 140, 1).Visible, Is.False);
            lab.Civilian.transform.Rotate(0, 180, 0);
            Assert.That(sensor.Sample(eyes, lab.SmallTarget, 18, 140, 1).Visible, Is.False);
        }

        [Test]
        public void SameClueCausesAvoidanceAndInvestigationWithoutGrantingIdentity()
        {
            lab.MakeNoise();
            Steps(.3f);
            Assert.That(lab.Civilian.CurrentAction, Is.EqualTo(ReactionAction.Withdraw));
            Assert.That(lab.Scout.CurrentAction, Is.EqualTo(ReactionAction.Investigate));
            Assert.That(lab.Civilian.Memory.CluePosition, Is.EqualTo(lab.Scout.Memory.CluePosition));
            Assert.That(lab.Civilian.Memory.HasLastSeen, Is.False);
            Assert.That(lab.Scout.Memory.HasLastSeen, Is.False);
            Assert.That(reports, Is.Empty);
            Assert.That(lab.Scout.Memory.TryFirstWitnessedAt(lab.TallTarget.Identity, out _), Is.False);

            Steps(3.5f);
            Assert.That(lab.Civilian.Memory.HasClue, Is.False);
            Assert.That(lab.Scout.Memory.HasClue, Is.False);
            Assert.That(lab.Scout.CurrentAction, Is.EqualTo(ReactionAction.Patrol));
            Assert.That(reports, Is.Empty);
        }

        [Test]
        public void LossFreezesTheLastSeenPointAndExpiresItWithoutErasingFirstWitnessTime()
        {
            lab.SelectScenario(1);
            Steps(.8f);
            var memory = lab.Civilian.Memory;
            var firstPoint = memory.LastSeen;
            string identity = lab.SmallTarget.Identity;
            Assert.That(memory.TryFirstWitnessedAt(identity, out var first), Is.True);
            lab.Hide();
            Vector3 original = lab.SmallTarget.transform.position;
            lab.SmallTarget.transform.position = original + Vector3.right * 1.5f;
            Steps(.3f);
            Assert.That(memory.Visible, Is.False);
            Assert.That(memory.ConfirmedIdentity, Is.Null);
            Assert.That(memory.LastSeen, Is.EqualTo(firstPoint));
            Assert.That(memory.LastSeenIdentity, Is.EqualTo(identity));
            Steps(5.1f);
            Assert.That(memory.HasLastSeen, Is.False);
            Assert.That(memory.LastSeenIdentity, Is.Null);

            lab.SmallTarget.transform.position = original;
            lab.SelectScenario(1);
            Steps(.15f);
            Assert.That(memory.ConfirmedIdentity, Is.Null, "Reacquisition needs its own continuous dwell.");
            Steps(.6f);
            Assert.That(memory.ConfirmedIdentity, Is.EqualTo(identity));
            Assert.That(memory.TryFirstWitnessedAt(identity, out double firstAgain), Is.True);
            Assert.That(firstAgain, Is.EqualTo(first));
            Assert.That(reports.FindAll(x => x.Observer == lab.Civilian && x.Kind == ReactionNoticeKind.PublicWarning), Has.Count.EqualTo(1));
        }

        [Test]
        public void CopyingTheScoutConfigurationCreatesIndependentMemory()
        {
            var clone = Object.Instantiate(lab.Scout, new Vector3(4, 0, -6), Quaternion.identity);
            try
            {
                clone.Initialize();
                var clue = new ReactionClue(new Vector3(3, 0, 2), 15);
                Assert.That(clone.Hear(clue, lab.TimeSeconds), Is.True);
                clone.Tick(lab.TimeSeconds + .05, .05f);
                lab.Step(.05f);
                Assert.That(clone.CurrentAction, Is.EqualTo(ReactionAction.Investigate));
                Assert.That(lab.Scout.CurrentAction, Is.EqualTo(ReactionAction.Patrol));
                Assert.That(lab.Scout.Memory.HasClue, Is.False);
                Assert.That(clone.Memory, Is.Not.SameAs(lab.Scout.Memory));
            }
            finally { Object.DestroyImmediate(clone.gameObject); }
        }

        [Test]
        public void ReenabledObserverReportsOnTheSameClockAsTheObserverThatKeptWatching()
        {
            lab.SelectScenario(1);
            Steps(.1f);
            lab.Scout.enabled = false;
            Steps(.8f);
            Assert.That(lab.Civilian.Memory.TryFirstWitnessedAt(lab.SmallTarget.Identity, out var first), Is.True);
            Assert.That(lab.Scout.Memory.TryFirstWitnessedAt(lab.SmallTarget.Identity, out _), Is.False);
            lab.Scout.enabled = true;
            double resumed = lab.TimeSeconds;
            Steps(.15f);
            Assert.That(lab.Scout.Memory.ConfirmedIdentity, Is.Null);
            Steps(.6f);
            Assert.That(lab.Scout.Memory.TryFirstWitnessedAt(lab.SmallTarget.Identity, out var later), Is.True);
            Assert.That(later, Is.GreaterThan(first));
            Assert.That(later, Is.GreaterThanOrEqualTo(resumed + .5));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void AClueAndDirectSightCanCoexistInEitherArrivalOrder(bool clueFirst)
        {
            lab.SelectScenario(1);
            if (clueFirst) lab.MakeNoise();
            Steps(.05f);
            if (!clueFirst) lab.MakeNoise();
            Assert.That(lab.Civilian.Memory.ConfirmedIdentity, Is.Null);
            Assert.That(reports, Is.Empty);
            Steps(.8f);
            Assert.That(lab.Civilian.Memory.ConfirmedIdentity, Is.EqualTo(lab.SmallTarget.Identity));
            Assert.That(lab.Scout.Memory.ConfirmedIdentity, Is.EqualTo(lab.SmallTarget.Identity));
            Assert.That(reports.FindAll(x => x.Kind == ReactionNoticeKind.VisuallyConfirmed), Has.Count.EqualTo(2));
        }

        [Test]
        public void OnlyTheObserverWithLineOfSightReportsEvenWithASharedClue()
        {
            lab.SelectScenario(1);
            lab.Scout.transform.position += Vector3.right * 22;
            Physics.SyncTransforms();
            var shared = new ReactionClue(Vector3.forward * 2, 40);
            Assert.That(lab.Civilian.Hear(shared, lab.TimeSeconds), Is.True);
            Assert.That(lab.Scout.Hear(shared, lab.TimeSeconds), Is.True);
            Steps(.8f);
            Assert.That(lab.Civilian.Memory.ConfirmedIdentity, Is.EqualTo(lab.SmallTarget.Identity));
            Assert.That(lab.Scout.Memory.ConfirmedIdentity, Is.Null);
            Assert.That(reports.Exists(x => x.Observer == lab.Scout), Is.False);
        }

        [UnityTest]
        public IEnumerator KeyboardChangesScenarioAndRoutesTheSameNoiseToTheTwoActors()
        {
            var background = InputSystem.settings.backgroundBehavior;
            var editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            keyboard.MakeCurrent();
            lab.enabled = true;
            try
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Digit1));
                yield return null;
                yield return null;
                Assert.That(lab.SmallTarget.gameObject.activeSelf, Is.True);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Digit3));
                yield return null;
                yield return null;
                Assert.That(lab.TallTarget.gameObject.activeSelf, Is.True);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.H));
                yield return null;
                yield return null;
                Assert.That(lab.TallTarget.gameObject.activeSelf, Is.False);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.N));
                yield return null;
                yield return null;
                Assert.That(lab.Civilian.Memory.HasClue, Is.True);
                Assert.That(lab.Scout.Memory.HasClue, Is.True);
            }
            finally
            {
                lab.enabled = false;
                if (keyboard.added) InputSystem.RemoveDevice(keyboard);
                InputSystem.settings.backgroundBehavior = background;
                InputSystem.settings.editorInputBehaviorInPlayMode = editorInput;
            }
        }

        private void Steps(float elapsed)
        {
            int count = Mathf.RoundToInt(elapsed / .025f);
            for (int i = 0; i < count; ++i) lab.Step(.025f);
        }
    }
}
#endif
