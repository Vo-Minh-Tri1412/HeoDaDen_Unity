using System;
using System.Collections;
using MochiGrove.Gameplay.Runtime.Actor;
using MochiGrove.Gameplay.Runtime.Actions;
using MochiGrove.Gameplay.Runtime.Input;
using MochiGrove.Gameplay.Runtime.Presentation;
using MochiGrove.Gameplay.Runtime.Timing;
using MochiGrove.Training.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace MochiGrove.Training.Tests.PlayMode
{
    public sealed class TrainingSceneTests
    {
        private const string ScenePath = "Assets/MochiGrove/Training/Scenes/MeadowTraining.unity";
        private TrainingEntry entry;
        private Keyboard keyboard;
        private Mouse mouse;
        private InputSettings originalInputSettings;
        private InputSettings.BackgroundBehavior priorBackground;
#if UNITY_EDITOR
        private InputSettings.EditorInputBehaviorInPlayMode priorEditorInput;
#endif

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            originalInputSettings = InputSystem.settings;
            priorBackground = originalInputSettings.backgroundBehavior;
            originalInputSettings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            priorEditorInput = originalInputSettings.editorInputBehaviorInPlayMode;
            originalInputSettings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            keyboard = InputSystem.AddDevice<Keyboard>(); mouse = InputSystem.AddDevice<Mouse>();
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
            yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
#endif
            var scene = SceneManager.GetSceneByPath(ScenePath);
            foreach (var root in scene.GetRootGameObjects())
                if (root.TryGetComponent<TrainingEntry>(out var host)) entry = host;
            Assert.That(entry, Is.Not.Null);
            yield return Wait(() => entry.Session?.Phase == TrainingPhase.Active && !entry.OperationActive, 120);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (entry != null)
            {
                var world = entry.World; var scene = entry.gameObject.scene;
                entry.enabled = false;
                double deadline = Time.realtimeSinceStartupAsDouble + 60;
                while (world.OutstandingOperations > 0)
                { Assert.That(Time.realtimeSinceStartupAsDouble, Is.LessThan(deadline)); yield return null; }
                Assert.That(world.LoadsStarted, Is.EqualTo(world.LoadsReleased));
                var empty = SceneManager.CreateScene("TrainingTestCleanup"); SceneManager.SetActiveScene(empty);
                yield return SceneManager.UnloadSceneAsync(scene);
            }
            if (keyboard != null) InputSystem.RemoveDevice(keyboard);
            if (mouse != null) InputSystem.RemoveDevice(mouse);
            if (originalInputSettings != null)
            {
                originalInputSettings.backgroundBehavior = priorBackground;
#if UNITY_EDITOR
                originalInputSettings.editorInputBehaviorInPlayMode = priorEditorInput;
#endif
            }
            entry = null;
        }

        [UnityTest]
        public IEnumerator BootUsesMeadowTerrainHouseFloorAndARealModelGraph()
        {
            var actor = entry.Session.Actor;
            yield return Wait(() => actor.Motor.Grounded, 3);
            Assert.That(actor, Is.Not.Null);
            Assert.That(entry.World.IsReadyAt(actor.transform.position), Is.True);
            Assert.That(entry.World.TryGetGround(actor.transform.position, out var terrain), Is.True);
            Assert.That(actor.transform.position.y, Is.InRange(terrain.point.y + 0.2f, terrain.point.y + 0.7f));
            Assert.That(actor.Motor.Grounded, Is.True);
            Assert.That(entry.InputModes.Mode, Is.EqualTo(InputMode.Camera));
            var target = new RenderTexture(320, 180, 24);
            try
            {
                target.Create(); var request = new RenderPipeline.StandardRequest { destination = target };
                Assert.That(RenderPipeline.SupportsRenderRequest(entry.View.Camera, request), Is.True);
                RenderPipeline.SubmitRenderRequest(entry.View.Camera, request);
            }
            finally { target.Release(); UnityEngine.Object.Destroy(target); }
            yield return null;
        }

        [UnityTest]
        public IEnumerator GroundDodgeAndBufferedMeleeUseTheSharedActorInMeadow()
        {
            var actor = entry.Session.Actor;
            entry.Controls.Actions.devices = new InputDevice[] { keyboard, mouse };
            yield return Wait(() => actor.Motor.Grounded, 4);
            Vector3 origin = actor.transform.position;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D, Key.LeftAlt));
            yield return Wait(() => actor.CurrentAction == ActionKind.Dodge && actor.EvadesHits, 3);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return Wait(() => actor.CurrentActionPhase == ActionPhase.Recovery, 3);
            long recoveryTick = entry.Clock.Tick;
            yield return Wait(() => entry.Clock.Tick - recoveryTick >= 8, 3);
            Assert.That(actor.CurrentAction, Is.EqualTo(ActionKind.Dodge));
            Assert.That(actor.EvadesHits, Is.False);
            InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState());
            yield return Wait(() => actor.CurrentAction == ActionKind.Melee, 3);
            Vector3 displacement = actor.transform.position - origin;
            displacement.y = 0;
            Assert.That(displacement.magnitude, Is.InRange(.8f, 2.7f));
            yield return Wait(() => actor.CurrentAction == ActionKind.None, 3);
#if UNITY_EDITOR
            var alternate = UnityEditor.AssetDatabase.LoadAssetAtPath<TrainingDefinition>(
                "Assets/MochiGrove/Training/Authoring/MeadowTrainingAlternate.asset");
            Assert.That(alternate, Is.Not.Null);
            entry.RequestExit();
            yield return Wait(() => !entry.OperationActive && entry.Session.Phase == TrainingPhase.Stopped, 10);
            var configuration = new UnityEditor.SerializedObject(entry);
            configuration.FindProperty("definition").objectReferenceValue = alternate;
            configuration.ApplyModifiedPropertiesWithoutUndo();
            entry.RequestStart();
            yield return Wait(() => !entry.OperationActive && entry.Session.Phase == TrainingPhase.Active && entry.Session.Actor.Motor.Grounded, 30);

            var otherActor = entry.Session.Actor;
            Vector3 alternateOrigin = otherActor.transform.position;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D, Key.LeftAlt));
            yield return Wait(() => otherActor.CurrentAction == ActionKind.Dodge && otherActor.EvadesHits, 3);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return Wait(() => otherActor.CurrentAction == ActionKind.None, 3);
            Vector3 shortDisplacement = otherActor.transform.position - alternateOrigin;
            shortDisplacement.y = 0;
            Assert.That(shortDisplacement.magnitude, Is.EqualTo(1.65f).Within(.22f));
            Assert.That(displacement.magnitude, Is.GreaterThan(shortDisplacement.magnitude + .45f),
                "Changing the actor's profile changes the evasion distance through the same input and execution.");
#endif
        }

        [UnityTest]
        public IEnumerator RealActionsDrawAndFireThenMeleeWhileTheSpellIsCoolingDown()
        {
            var actor = entry.Session.Actor; var dummy = entry.Session.Dummy;
            Place(actor, dummy.transform.position + new Vector3(-1, 0, -8));
            InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Right));
            yield return new WaitForSeconds(0.2f);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Q));
            yield return Wait(() => actor.Interaction.IsCapturing, 3);
            Vector3 position = entry.View.Camera.transform.position;
            Quaternion rotation = entry.View.Camera.transform.rotation;
            Vector3 target = entry.View.Camera.WorldToViewportPoint(dummy.transform.position + Vector3.up * 1.1f);
            Vector2 delta = new Vector2((target.x - 0.5f) * 1080 * entry.View.Camera.aspect, (target.y - 0.5f) * 1080);
            Assert.That(delta.magnitude, Is.GreaterThan(24), "Fixture must draw a meaningful stroke.");
            InputSystem.QueueStateEvent(mouse, new MouseState { delta = delta }.WithButton(MouseButton.Right));
            yield return null;
            Assert.That(Vector3.Distance(position, entry.View.Camera.transform.position), Is.LessThan(0.0001f));
            Assert.That(Quaternion.Angle(rotation, entry.View.Camera.transform.rotation), Is.LessThan(0.001f));
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return Wait(() => entry.Session.SpellHits >= 1, 5);
            Assert.That(actor.Mana, Is.LessThan(100));
            Assert.That(entry.TimeService.ActiveLeaseCount, Is.Zero);
            Place(actor, dummy.transform.position - Vector3.forward * 1.2f);
            InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Right).WithButton(MouseButton.Left));
            yield return Wait(() => entry.Session.MeleeHits >= 1, 3);
        }

        [UnityTest]
        public IEnumerator ResetDuringDrawingRestoresScopesAndHeldQCannotRestartTheGesture()
        {
            InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Right));
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Q));
            yield return Wait(() => entry.Session.Actor.Interaction.IsCapturing, 3);
            entry.RequestReset();
            yield return Wait(() => !entry.OperationActive && entry.Session.Phase == TrainingPhase.Active, 10);
            yield return null; yield return null;
            Assert.That(entry.Session.Actor.Interaction.IsCapturing, Is.False);
            Assert.That(entry.InputModes.Mode, Is.EqualTo(InputMode.Camera));
            Assert.That(entry.TimeService.ActiveLeaseCount, Is.Zero);
            Assert.That(entry.Session.Actor.ActiveProjectiles, Is.Zero);
        }

#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator HostCleanupStillReleasesResourcesWhenAnAuthoredMenuBindingIsMissing()
        {
            var hud = (TrainingHUD)new UnityEditor.SerializedObject(entry).FindProperty("hud").objectReferenceValue;
            var serialized = new UnityEditor.SerializedObject(hud);
            serialized.FindProperty("menu").objectReferenceValue = null;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            entry.enabled = false;
            yield return null;
            Assert.That(entry.TimeService.ActiveLeaseCount, Is.Zero);
            Assert.That(entry.InputModes.ActiveLeaseCount, Is.Zero);
            Assert.That(entry.View.IsFrozen, Is.False);
            Assert.That(entry.World.enabled, Is.False);
        }

        [UnityTest]
        public IEnumerator DifferentLengthSourceClipAndGameplayStayTogetherThroughPauseAndSlowMotion()
        {
            var actor = entry.Session.Actor;
            var presentation = actor.GetComponentInChildren<CharacterPresentation>();
            var skin = actor.GetComponentInChildren<SkinnedMeshRenderer>();
            var clips = UnityEditor.AssetDatabase.LoadAssetAtPath<CharacterClipSet>("Assets/MochiGrove/Training/Authoring/CharacterClips.asset");
            var melee = UnityEditor.AssetDatabase.LoadAssetAtPath<MeleeDefinition>("Assets/MochiGrove/Training/Authoring/Melee.asset").Snapshot();
            Assert.That(presentation.GraphReady, Is.True);
            Assert.That(Mathf.Abs(clips.Melee.length - melee.MotionTicks * (float)SimulationClock.StepSeconds), Is.GreaterThan(0.01f));
            InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
            yield return Wait(() => actor.CurrentAction == ActionKind.Melee, 3);
            long began = entry.Clock.Tick;
            InputSystem.QueueStateEvent(mouse, new MouseState());
            using (entry.TimeService.Acquire(0))
            {
                yield return null; // Allow presentation to sample the paused simulation tick.
                long paused = entry.Clock.Tick;
                var pose = new Quaternion[skin.bones.Length];
                for (int i = 0; i < pose.Length; ++i) pose[i] = skin.bones[i].localRotation;
                yield return new WaitForSecondsRealtime(0.1f);
                Assert.That(entry.Clock.Tick, Is.EqualTo(paused));
                Assert.That(actor.CurrentAction, Is.EqualTo(ActionKind.Melee));
                for (int i = 0; i < pose.Length; ++i)
                    Assert.That(Quaternion.Angle(pose[i], skin.bones[i].localRotation), Is.LessThan(0.01f));
            }
            using (entry.TimeService.Acquire(0.25f))
            {
                yield return new WaitForSecondsRealtime(0.1f);
                Assert.That(actor.CurrentAction, Is.EqualTo(ActionKind.Melee));
            }
            yield return Wait(() => actor.CurrentAction == ActionKind.None, 3);
            Assert.That(entry.Clock.Tick - began, Is.InRange(melee.TotalTicks - 4, melee.TotalTicks + 4));
            yield return null;
            Assert.That(presentation.ActionWeight, Is.Zero);
            Assert.That(entry.TimeService.ActiveLeaseCount, Is.Zero);
        }
#endif

        [UnityTest]
        public IEnumerator TwentyEnterResetExitCyclesPreserveWorldHandlesAndHostOnlyMenuLeases()
        {
            for (int round = 0; round < 20; ++round)
            {
                if (entry.Session.Phase == TrainingPhase.Stopped)
                { entry.RequestStart(); yield return Wait(() => !entry.OperationActive && entry.Session.Phase == TrainingPhase.Active, 30); }
                entry.RequestReset(); yield return Wait(() => !entry.OperationActive && entry.Session.Phase == TrainingPhase.Active, 10);
                entry.RequestExit(); yield return Wait(() => !entry.OperationActive && entry.Session.Phase == TrainingPhase.Stopped, 10);
                Assert.That(entry.World.enabled, Is.True);
                Assert.That(entry.World.LoadsStarted - entry.World.LoadsReleased, Is.EqualTo(entry.World.ActiveCellCount));
                Assert.That(entry.TimeService.ActiveLeaseCount, Is.EqualTo(1), "Only host lobby pause may remain.");
                Assert.That(entry.InputModes.ActiveLeaseCount, Is.EqualTo(1), "Only host lobby UI may remain.");
                Assert.That(entry.View.IsFrozen, Is.False);
                Assert.That(UnityEngine.Object.FindObjectsByType<GameplayActor>(FindObjectsInactive.Include, FindObjectsSortMode.None), Is.Empty);
            }
        }

        private void Place(GameplayActor actor, Vector3 location)
        {
            actor.ResetState(); actor.Motor.Controller.enabled = false;
            actor.transform.SetPositionAndRotation(location + Vector3.up * 0.03f, Quaternion.identity);
            actor.Motor.ResetVelocity(); actor.Motor.Controller.enabled = true;
            UnityEngine.Physics.SyncTransforms(); entry.View.BindTarget(actor.CameraAnchor, true);
        }

        [UnityTest]
        public IEnumerator BorrowedWorldAndTwoContentVariantsReturnFocusWithoutDisablingTheHost()
        {
            entry.RequestExit();
            yield return Wait(() => !entry.OperationActive && entry.Session.Phase == TrainingPhase.Stopped, 10);
            var previousFocus = entry.World.Focus; var previousView = entry.View.Target;
            int timeLeases = entry.TimeService.ActiveLeaseCount, inputLeases = entry.InputModes.ActiveLeaseCount;
            var content = new GameObject("BorrowedTrainingFixture"); content.transform.SetParent(entry.transform, false);
            TrainingSession borrowed = null;
            try
            {
                var definitions = new[] { entry.Definition, entry.Definition };
#if UNITY_EDITOR
                definitions[1] = UnityEditor.AssetDatabase.LoadAssetAtPath<TrainingDefinition>("Assets/MochiGrove/Training/Authoring/MeadowTrainingAlternate.asset");
#endif
                Assert.That(definitions[1], Is.Not.Null);
                for (int variant = 0; variant < definitions.Length; ++variant)
                {
                    borrowed = new TrainingSession(); int ended = 0;
                    borrowed.Ended += result => ++ended;
                    yield return borrowed.Begin(new TrainingContext(definitions[variant], entry.World, entry.Clock,
                        entry.TimeService, entry.InputModes, entry.View, content.transform, 1000 + variant));
                    Assert.That(borrowed.Phase, Is.EqualTo(TrainingPhase.Active), borrowed.Error);
                    Assert.That(entry.World.Focus, Is.SameAs(borrowed.Actor.transform));
                    yield return borrowed.Stop(TrainingEndReason.UserExit);
                    yield return borrowed.Stop(TrainingEndReason.UserExit);
                    Assert.That(ended, Is.EqualTo(1));
                    Assert.That(entry.World.enabled, Is.True);
                    Assert.That(entry.World.Focus, Is.SameAs(previousFocus));
                    Assert.That(entry.View.Target, Is.SameAs(previousView));
                    Assert.That(entry.TimeService.ActiveLeaseCount, Is.EqualTo(timeLeases));
                    Assert.That(entry.InputModes.ActiveLeaseCount, Is.EqualTo(inputLeases));
                    borrowed = null;
                }
            }
            finally { borrowed?.Abort(); UnityEngine.Object.Destroy(content); }
        }

        [UnityTest]
        public IEnumerator CancellingBeginBeforeGroundReadinessCannotSpawnAnActorLater()
        {
            entry.RequestExit();
            yield return Wait(() => !entry.OperationActive && entry.Session.Phase == TrainingPhase.Stopped, 10);
            var definition = UnityEngine.Object.Instantiate(entry.Definition);
#if UNITY_EDITOR
            var authored = new UnityEditor.SerializedObject(definition);
            authored.FindProperty("siteXZ").vector2Value = new Vector2(4500, 4500);
            authored.ApplyModifiedPropertiesWithoutUndo();
#endif
            var content = new GameObject("CancelledBeginFixture"); content.transform.SetParent(entry.transform, false);
            var borrowed = new TrainingSession(); var previous = entry.World.Focus; int ended = 0;
            borrowed.Ended += result => ++ended;
            try
            {
                entry.StartCoroutine(borrowed.Begin(new TrainingContext(definition, entry.World, entry.Clock,
                    entry.TimeService, entry.InputModes, entry.View, content.transform, 2000)));
                Assert.That(borrowed.Phase, Is.EqualTo(TrainingPhase.Loading));
                yield return borrowed.Stop(TrainingEndReason.Cancelled);
                for (int frame = 0; frame < 5; ++frame) yield return null;
                Assert.That(borrowed.Phase, Is.EqualTo(TrainingPhase.Stopped));
                Assert.That(borrowed.Actor, Is.Null);
                Assert.That(content.transform.childCount, Is.Zero);
                Assert.That(entry.World.Focus, Is.SameAs(previous));
                Assert.That(entry.World.enabled, Is.True);
                Assert.That(ended, Is.EqualTo(1));
            }
            finally { borrowed.Abort(); UnityEngine.Object.Destroy(content); UnityEngine.Object.Destroy(definition); }
        }
        private IEnumerator Wait(Func<bool> predicate, float seconds)
        {
            double deadline = Time.realtimeSinceStartupAsDouble + seconds;
            while (!predicate())
            {
                if (entry?.Session?.Error != null) Assert.Fail(entry.Session.Error);
                string diagnostic = entry == null ? "no host" : $"phase={entry.Session?.Phase}, mode={entry.InputModes?.Mode}, Q={keyboard?.qKey.isPressed}, RMB={mouse?.rightButton.isPressed}, action={entry.Session?.Actor?.CurrentAction}, error={entry.Session?.Actor?.Interaction.LastFailure}";
                Assert.That(Time.realtimeSinceStartupAsDouble, Is.LessThan(deadline), "Timed out: " + diagnostic);
                yield return null;
            }
        }
    }
}
