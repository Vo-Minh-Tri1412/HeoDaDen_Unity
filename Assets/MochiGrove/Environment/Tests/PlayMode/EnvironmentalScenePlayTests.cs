#if UNITY_EDITOR
using System;
using System.Collections;
using MochiGrove.Environment.Integration;
using MochiGrove.Environment.Runtime;
using MochiGrove.Training.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MochiGrove.Environment.Tests.PlayMode
{
    public sealed class EnvironmentalScenePlayTests
    {
        private const string Path = "Assets/MochiGrove/Environment/Scenes/EnvironmentValidation.unity";
        private TrainingEntry entry;
        private Keyboard keyboard;
        private Mouse mouse;
        private InputSettings.BackgroundBehavior background;
        private InputSettings.EditorInputBehaviorInPlayMode editorInput;
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            background = InputSystem.settings.backgroundBehavior; editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keyboard = InputSystem.AddDevice<Keyboard>(); mouse = InputSystem.AddDevice<Mouse>();
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(Path, new LoadSceneParameters(LoadSceneMode.Single));
            foreach (var root in SceneManager.GetSceneByPath(Path).GetRootGameObjects()) if (root.TryGetComponent<TrainingEntry>(out var found)) entry = found;
            Assert.That(entry, Is.Not.Null); yield return Wait(() => !entry.OperationActive && entry.Session?.Phase == TrainingPhase.Active && entry.World.IsSettled);
            Assert.That(entry.Environment.Ready, Is.True, entry.Environment.LastError);
        }
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (entry != null)
            {
                var world = entry.World; var scene = entry.gameObject.scene; entry.enabled = false;
                double deadline = Time.realtimeSinceStartupAsDouble + 60;
                while (world.OutstandingOperations > 0) { Assert.That(Time.realtimeSinceStartupAsDouble, Is.LessThan(deadline)); yield return null; }
                Assert.That(world.LoadsStarted, Is.EqualTo(world.LoadsReleased));
                SceneManager.SetActiveScene(SceneManager.CreateScene("EnvironmentSceneCleanup")); yield return SceneManager.UnloadSceneAsync(scene);
            }
            if (keyboard != null) InputSystem.RemoveDevice(keyboard); if (mouse != null) InputSystem.RemoveDevice(mouse);
            InputSystem.settings.backgroundBehavior = background; InputSystem.settings.editorInputBehaviorInPlayMode = editorInput;
            entry = null;
        }
        [UnityTest]
        public IEnumerator MovingProjectileProfileMeasuresPreparationAndEveryFlightTick()
        {
            using (entry.TimeService.Acquire(0))
            {
                var root = new GameObject("OwnedMovingProjectileProfile"); root.transform.SetParent(entry.transform);
                var staging = new GameObject("InactiveStaging"); staging.transform.SetParent(root.transform); staging.SetActive(false);
                var definition = UnityEditor.AssetDatabase.LoadAssetAtPath<MochiGrove.Gameplay.Runtime.Abilities.ProjectileAbilityDefinition>("Assets/MochiGrove/Environment/Authoring/Readability/IceAbility.asset");
                var settings = definition.Snapshot();
                var origin = entry.Session.Dummy.transform.position + new Vector3(-1, 1.15f, -8);
                var builder = new MochiGrove.Gameplay.Runtime.Trajectory.TrajectoryProcessor();
                Assert.That(builder.Build(new[] { new Vector2(0.4f, 0.5f), new Vector2(0.6f, 0.5f) },
                    new MochiGrove.Gameplay.Runtime.Trajectory.CameraSnapshot(origin - Vector3.forward * 3, Quaternion.identity, 60, 16f / 9), origin,
                    origin + Vector3.forward * 20, new MochiGrove.Gameplay.Runtime.Trajectory.TrajectorySettings(25, 40, 0.2f, 0.75f, 256, 256, 4, 24, 8)), Is.EqualTo(MochiGrove.Gameplay.Runtime.Trajectory.TrajectoryError.None));
                var path = builder.Freeze(); var rows = new System.Text.StringBuilder("shot,frame,projectileMs,environmentMs,acceptedExternalJoules\n");
                try
                {
                    using (var launcher = new MochiGrove.Gameplay.Runtime.Abilities.ProjectileLauncher(entry.Session.Actor.transform, root.transform, staging.transform, 1, ~0, entry.Environment.ProjectileObservers))
                    {
                        for (int shot = 0; shot < 3; ++shot)
                        {
                            double energyBefore = entry.Environment.Simulation.AcceptedExternalJoules;
                            var watch = System.Diagnostics.Stopwatch.StartNew();
                            var accepted = launcher.TryPrepare(new MochiGrove.Gameplay.Runtime.Abilities.ProjectileRequest(9871, shot + 1, settings, path), out var reservation);
                            watch.Stop(); double prepareMs = watch.Elapsed.TotalMilliseconds;
                            Assert.That(accepted, Is.EqualTo(MochiGrove.Gameplay.Runtime.Abilities.AbilityFailure.None));
                            watch.Restart(); Assert.That(reservation.Activate(), Is.True); watch.Stop(); double activationMs = watch.Elapsed.TotalMilliseconds;
                            double maxFlight = 0, maxEnvironment = 0, totalFlight = 0; int frames = 0;
                            while (launcher.ActiveCount > 0 && frames < 120)
                            {
                                watch.Restart(); launcher.Step(); watch.Stop(); double flightMs = watch.Elapsed.TotalMilliseconds;
                                watch.Restart(); entry.Environment.Step(entry.Environment.Simulation.Tick + 1); watch.Stop(); double environmentMs = watch.Elapsed.TotalMilliseconds;
                                Assert.That(entry.Environment.LastError, Is.Null);
                                maxFlight = Math.Max(maxFlight, flightMs); maxEnvironment = Math.Max(maxEnvironment, environmentMs); totalFlight += flightMs;
                                rows.AppendFormat(System.Globalization.CultureInfo.InvariantCulture, "{0},{1},{2:R},{3:R},{4:R}\n", shot, frames++, flightMs, environmentMs, entry.Environment.Simulation.AcceptedExternalJoules - energyBefore);
                            }
                            Assert.That(launcher.ActiveCount, Is.Zero); reservation.Dispose(); entry.Environment.Simulation.Flush();
                            Debug.Log("[MovingCastProfile] shot=" + shot + " prepareMs=" + prepareMs + " activationMs=" + activationMs + " flightMaxMs=" + maxFlight + " flightTotalMs=" + totalFlight + " environmentMaxMs=" + maxEnvironment + " frames=" + frames + " energy=" + (entry.Environment.Simulation.AcceptedExternalJoules - energyBefore));
                        }
                    }
                    string output = System.Environment.GetEnvironmentVariable("MOCHI_CAST_PROFILE_OUTPUT");
                    if (!string.IsNullOrEmpty(output)) { Assert.That(System.IO.Path.IsPathRooted(output), Is.True); Assert.That(System.IO.File.Exists(output), Is.False); System.IO.File.WriteAllText(output, rows.ToString()); }
                }
                finally { UnityEngine.Object.Destroy(root); }
            }
            yield return null;
        }
        [UnityTest]
        public IEnumerator BoundedIntegrationProfileSeparatesStationaryInfluenceFromWorldSolve()
        {
            using (entry.TimeService.Acquire(0))
            {
                var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/MochiGrove/Environment/Prefabs/BenchmarkBody.prefab");
                var root = new GameObject("BoundedProfilingFixture"); root.transform.SetParent(entry.transform);
                Vector3 centre = SceneComponent<EnvironmentBody>(body => body.name == "WaterPhaseVolume").transform.position + Vector3.right * 12;
                int count = 512 - entry.Environment.BodyCount;
                for (int i = 0; i < count; ++i)
                {
                    var clone = UnityEngine.Object.Instantiate(prefab, centre + new Vector3((i % 22) * 0.4f, 2, (i / 22) * 0.4f), Quaternion.identity, root.transform);
                    entry.Environment.BindHierarchy(clone.transform, new Guid(i + 1, 0x0777, 0x0114, new byte[8]));
                }
                entry.Environment.PrepareArea(new Bounds(centre + new Vector3(3, 30, 3), new Vector3(44, 60, 44)));
                var sources = new IThermalInfluence[8]; var positions = new Vector3[8];
                try
                {
                    for (int i = 0; i < sources.Length; ++i)
                    {
                        positions[i] = centre + new Vector3((i % 4) * 2, 2.5f, (i / 4) * 4);
                        var result = entry.Environment.Influences.TryOpen(new SourceIdentity(new Guid(i + 1, 0x0778, 0x0114, new byte[8]), 1),
                            new ThermalSourceSnapshot(-100, 1.5f, 1, 600), new Bounds(positions[i], Vector3.one * 3), out sources[i]);
                        Assert.That(result, Is.EqualTo(ThermalFailure.None));
                    }
                    var sourceTimes = new double[120]; var solveTimes = new double[120];
                    for (int frame = 0; frame < 132; ++frame)
                    {
                        long started = System.Diagnostics.Stopwatch.GetTimestamp();
                        for (int i = 0; i < sources.Length; ++i)
                            if (sources[i].Apply(new SweptInfluenceInterval(positions[i], positions[i], 1.0 / 60)) != ThermalFailure.None) Assert.Fail("Profiling source admission/execution failed.");
                        double sourceMs = (System.Diagnostics.Stopwatch.GetTimestamp() - started) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
                        started = System.Diagnostics.Stopwatch.GetTimestamp(); entry.Environment.Step(entry.Environment.Simulation.Tick + 1);
                        double solveMs = (System.Diagnostics.Stopwatch.GetTimestamp() - started) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
                        Assert.That(entry.Environment.LastError, Is.Null);
                        if (frame >= 12) { sourceTimes[frame - 12] = sourceMs; solveTimes[frame - 12] = solveMs; }
                    }
                    Array.Sort(sourceTimes); Array.Sort(solveTimes);
                    Debug.Log("[EnvironmentIntegrationProfile] bodies=" + entry.Environment.BodyCount + " nodes=" + entry.Environment.Simulation.ActiveNodeCount + " sourceP95Ms=" + sourceTimes[114] + " solveP95Ms=" + solveTimes[114]);
                    Assert.That(entry.Environment.BodyCount, Is.EqualTo(512)); Assert.That(entry.Environment.Simulation.ActiveNodeCount, Is.GreaterThanOrEqualTo(16384));
                }
                finally { foreach (var source in sources) source?.Dispose(); entry.Environment.Simulation.Flush(); UnityEngine.Object.Destroy(root); }
            }
            yield return null;
        }
        [UnityTest]
        public IEnumerator DeviceScopedVerificationCannotBeDrivenByAnotherMouseDuringLobby()
        {
            entry.RequestExit(); yield return Wait(() => !entry.OperationActive && entry.Session.Phase == TrainingPhase.Stopped);
            var previous = entry.Controls.Actions.devices; var foreign = InputSystem.AddDevice<Mouse>();
            entry.Controls.Actions.devices = new InputDevice[] { keyboard, mouse };
            try
            {
                var hud = (TrainingHUD)new UnityEditor.SerializedObject(entry).FindProperty("hud").objectReferenceValue;
                var button = (UnityEngine.UI.Button)new UnityEditor.SerializedObject(hud).FindProperty("start").objectReferenceValue;
                Vector2 point = RectTransformUtility.WorldToScreenPoint(null, button.transform.position);
                var focus = entry.World.Focus;
                InputSystem.QueueStateEvent(foreign, new MouseState { position = point }.WithButton(MouseButton.Left)); yield return null;
                InputSystem.QueueStateEvent(foreign, new MouseState { position = point }); yield return null;
                Assert.That(entry.Session.Phase, Is.EqualTo(TrainingPhase.Stopped)); Assert.That(entry.World.Focus, Is.SameAs(focus));
                InputSystem.QueueStateEvent(mouse, new MouseState { position = point }.WithButton(MouseButton.Left)); yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState { position = point });
                yield return Wait(() => !entry.OperationActive && entry.Session.Phase == TrainingPhase.Active);
            }
            finally { entry.Controls.Actions.devices = previous; InputSystem.RemoveDevice(foreign); }
        }
        [UnityTest]
        public IEnumerator PreparationFor512BodiesAndSixteenThousandSamplesHasABoundedMeasuredCost()
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/MochiGrove/Environment/Prefabs/BenchmarkBody.prefab");
            Assert.That(prefab, Is.Not.Null);
            var root = new GameObject("PreparationBenchmarkFixture"); root.transform.SetParent(entry.transform);
            Vector3 centre = SceneComponent<EnvironmentBody>(body => body.name == "WaterPhaseVolume").transform.position + Vector3.right * 12;
            int count = 512 - entry.Environment.BodyCount;
            for (int i = 0; i < count; ++i)
            {
                var clone = UnityEngine.Object.Instantiate(prefab, centre + new Vector3((i % 22) * 0.4f, 2, (i / 22) * 0.4f), Quaternion.identity, root.transform);
                entry.Environment.BindHierarchy(clone.transform, new Guid(i + 1, 0x0777, 0x0114, new byte[8]));
            }
            var watch = System.Diagnostics.Stopwatch.StartNew();
            entry.Environment.PrepareArea(new Bounds(centre + new Vector3(3, 30, 3), new Vector3(44, 60, 44)));
            watch.Stop(); Debug.Log("[EnvironmentPreparation] bodies=" + entry.Environment.BodyCount + " nodes=" + entry.Environment.Simulation.ActiveNodeCount + " seconds=" + watch.Elapsed.TotalSeconds);
            Assert.That(entry.Environment.BodyCount, Is.EqualTo(512)); Assert.That(entry.Environment.Simulation.ActiveNodeCount, Is.GreaterThanOrEqualTo(16384));
            Assert.That(watch.Elapsed.TotalSeconds, Is.LessThan(10), "Preparation must be measured separately from steady-state frame cost.");
            UnityEngine.Object.Destroy(root); yield return null;
        }
        [UnityTest]
        public IEnumerator ThermalDamageUsesTheExistingReceiverAndHealthDoesNotControlHeatReception()
        {
            using (entry.TimeService.Acquire(0))
            {
                var water = SceneComponent<EnvironmentBody>(body => body.name == "WaterPhaseVolume");
                var policy = water.GetComponent<EnvironmentDamagePolicy>();
                var health = water.GetComponent<MochiGrove.Gameplay.Runtime.Damage.HealthReceiver>();
                var settings = new UnityEditor.SerializedObject(policy);
                settings.FindProperty("policyEnabled").boolValue = true; settings.FindProperty("belowCelsius").floatValue = 2;
                settings.ApplyModifiedPropertiesWithoutUndo();
                int hits = 0;
                health.Damaged += (request, result) => { ++hits; Assert.That(request.AbilityId, Is.EqualTo("thermal-fixture")); Assert.That(result.Applied, Is.True); };
                float beforeHealth = health.CurrentHealth; long tick = entry.Environment.Simulation.Tick;
                policy.Step(tick); policy.Step(tick);
                Assert.That(hits, Is.EqualTo(1)); Assert.That(health.CurrentHealth, Is.EqualTo(beforeHealth - 5));
                health.enabled = false; policy.Step(tick + 60); Assert.That(hits, Is.EqualTo(1));
                entry.Environment.TryReadBody(water, out var before);
                Assert.That(entry.Environment.Simulation.TryOpenSource(new SourceIdentity(new Guid("14141414-3434-5454-7474-949494949494"), 1), out var source), Is.EqualTo(ThermalFailure.None));
                Assert.That(entry.Environment.Simulation.Deposit(source, before.Key, -1000, 1), Is.EqualTo(ThermalFailure.None));
                source.Dispose(); entry.Environment.Simulation.Flush(); entry.Environment.TryReadBody(water, out var cooled);
                Assert.That(cooled.EnergyJoules, Is.LessThan(before.EnergyJoules)); Assert.That(health.CurrentHealth, Is.EqualTo(beforeHealth - 5));
            }
            yield return null;
        }
        [UnityTest]
        public IEnumerator SceneBootsWithExplicitPhysicalBodiesAndNonMagicColdChangesWaterPhase()
        {
            Assert.That(entry.Environment.BodyCount, Is.GreaterThan(10));
            var source = SceneComponent<EnvironmentThermalEmitter>(component => component.name == "NonMagicColdSource");
            var water = SceneComponent<EnvironmentBody>(component => component.name == "WaterPhaseVolume");
            Assert.That(entry.Environment.TryReadBody(water, out var before), Is.True); Assert.That(before.Phase, Is.EqualTo(ThermalPhase.Liquid));
            source.SetEmitting(true);
            yield return Wait(() => entry.Environment.TryReadBody(water, out var state) && state.Phase == ThermalPhase.Solid);
            source.SetEmitting(false); Assert.That(entry.Environment.Simulation.ActiveSourceCount, Is.Zero);
            entry.Environment.ResetOwnedWorld(); entry.Environment.TryReadBody(water, out var reset); Assert.That(reset.Phase, Is.EqualTo(ThermalPhase.Liquid));
        }
        [UnityTest]
        public IEnumerator TurningWhileAimingThenReleasingOnlyQStillCastsWithAimHeld()
        {
            var actor = entry.Session.Actor; var dummy = entry.Session.Dummy;
            var previousDevices = entry.Controls.Actions.devices;
            entry.Controls.Actions.devices = new InputDevice[] { keyboard, mouse };
            try
            {
                actor.ResetState(); actor.Motor.Controller.enabled = false;
                actor.transform.SetPositionAndRotation(dummy.transform.position + new Vector3(-1, 0.03f, -8), Quaternion.identity);
                actor.Motor.Controller.enabled = true; UnityEngine.Physics.SyncTransforms(); entry.View.BindTarget(actor.CameraAnchor, true);
                InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Right)); yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState { delta = new Vector2(-30, 0) }.WithButton(MouseButton.Right));
                yield return new WaitForSeconds(0.4f);
                Assert.That(entry.Environment.Ready, Is.True, entry.Environment.LastError);
                Assert.That(Quaternion.Angle(actor.transform.rotation, Quaternion.identity), Is.GreaterThan(0.1f));
                for (int attempt = 0; attempt < 3; ++attempt)
                {
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Q)); yield return Wait(() => actor.Interaction.IsCapturing);
                    Vector3 target = entry.View.Camera.WorldToViewportPoint(dummy.transform.position + Vector3.up * 1.1f);
                    var delta = new Vector2((target.x - 0.5f) * 1080 * entry.View.Camera.aspect, (target.y - 0.5f) * 1080);
                    InputSystem.QueueStateEvent(mouse, new MouseState { delta = delta }.WithButton(MouseButton.Right)); yield return null;
                    Assert.That(actor.Interaction.LastTrajectoryError, Is.EqualTo(MochiGrove.Gameplay.Runtime.Trajectory.TrajectoryError.None));
                    float mana = actor.Mana;
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null; yield return null;
                    Assert.That(mouse.rightButton.isPressed, Is.True); Assert.That(entry.Controls.Actions.FindAction("Gameplay/Aim").IsPressed(), Is.True);
                    Assert.That(actor.Interaction.LastFailure, Is.EqualTo(MochiGrove.Gameplay.Runtime.Abilities.AbilityFailure.None));
                    Assert.That(actor.Mana, Is.LessThan(mana)); Assert.That(entry.Environment.Ready, Is.True, entry.Environment.LastError);
                    yield return new WaitForSeconds(0.9f);
                }
            }
            finally { entry.Controls.Actions.devices = previousDevices; }
        }
        [UnityTest]
        public IEnumerator FrostFlightImpactAndWaterPhaseHaveAuthoredVisiblePresentation()
        {
            var actor = entry.Session.Actor;
            var impact = actor.GetComponent<MochiGrove.Gameplay.Runtime.Presentation.ProjectileImpactPresentation>();
            Assert.That(impact, Is.Not.Null);
            yield return DrawStraightAtDummy();
            InputSystem.QueueStateEvent(mouse, new MouseState()); InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return Wait(() => entry.Session.SpellHits > 0);
            Assert.That(impact.ActiveParticles, Is.GreaterThan(0), "A real projectile collision must produce visible frost impact particles.");
            var emitter = actor.transform.Find("FrostImpact").GetComponent<ParticleSystem>();
            var points = new ParticleSystem.Particle[384]; int count = emitter.GetParticles(points);
            for (int i = 0; i < count; ++i) Assert.That(Vector3.Distance(points[i].position, entry.Session.Dummy.transform.position), Is.LessThan(5), "Impact particles must spawn at the struck target, not at a stale emitter origin.");
            var hud = (TrainingHUD)new UnityEditor.SerializedObject(entry).FindProperty("hud").objectReferenceValue;
            var text = (UnityEngine.UI.Text)new UnityEditor.SerializedObject(hud).FindProperty("drawingFeedback").objectReferenceValue;
            Assert.That(text, Is.Not.Null); Assert.That(text.text, Does.Contain("Đã phóng"));
            yield return new WaitForSeconds(1.1f); Assert.That(impact.ActiveParticles, Is.Zero, "Presentation particles must finish without retaining stale impacts.");
            var water = SceneComponent<EnvironmentBody>(body => body.name == "WaterPhaseVolume");
            var overrides = new MaterialPropertyBlock(); water.GetComponent<Renderer>().GetPropertyBlock(overrides);
            Assert.That(overrides.isEmpty, Is.True, "A second temperature presenter must not overwrite liquid/solid material colours.");
            var source = SceneComponent<EnvironmentThermalEmitter>(value => value.name == "NonMagicColdSource");
            source.SetEmitting(true); yield return Wait(() => entry.Environment.TryReadBody(water, out var state) && state.Phase == ThermalPhase.Solid);
            yield return null; Assert.That(water.GetComponent<Renderer>().sharedMaterial.name, Is.EqualTo("FrozenWater"));
            source.SetEmitting(false); entry.Environment.ResetOwnedWorld(); yield return null;
            Assert.That(water.GetComponent<Renderer>().sharedMaterial.name, Is.EqualTo("LiquidWater"));
        }
        [UnityTest]
        public IEnumerator AnEmptyStrokeShowsAnExplicitReadableFailureWithoutSpendingMana()
        {
            float mana = entry.Session.Actor.Mana;
            InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Right)); yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Q)); yield return Wait(() => entry.Session.Actor.Interaction.IsCapturing);
            InputSystem.QueueStateEvent(mouse, new MouseState()); InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null; yield return null;
            var hud = (TrainingHUD)new UnityEditor.SerializedObject(entry).FindProperty("hud").objectReferenceValue;
            var feedback = (UnityEngine.UI.Text)new UnityEditor.SerializedObject(hud).FindProperty("drawingFeedback").objectReferenceValue;
            Assert.That(feedback.gameObject.activeInHierarchy, Is.True); Assert.That(feedback.text, Does.Contain("dài hơn"));
            Assert.That(entry.Session.Actor.Mana, Is.EqualTo(mana));
        }
        [UnityTest]
        public IEnumerator ReleasingAimAndDrawTogetherCommitsTheValidStroke()
        {
            yield return DrawStraightAtDummy();
            float mana = entry.Session.Actor.Mana;
            InputSystem.QueueStateEvent(mouse, new MouseState());
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null; yield return null;
            Assert.That(entry.Session.Actor.Mana, Is.LessThan(mana), "A valid stroke must cast when Q and RMB are released in the same input frame.");
            Assert.That(entry.Session.Actor.Interaction.LastFailure, Is.EqualTo(MochiGrove.Gameplay.Runtime.Abilities.AbilityFailure.None));
        }
        [UnityTest]
        public IEnumerator ReleasingAimWhileDrawIsStillHeldCancelsWithoutSpendingMana()
        {
            yield return DrawStraightAtDummy();
            float mana = entry.Session.Actor.Mana;
            InputSystem.QueueStateEvent(mouse, new MouseState()); yield return null; yield return null;
            Assert.That(entry.Session.Actor.Interaction.IsCapturing, Is.False);
            Assert.That(entry.Session.Actor.Mana, Is.EqualTo(mana));
            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null;
            Assert.That(entry.Session.Actor.Mana, Is.EqualTo(mana));
        }
        private IEnumerator DrawStraightAtDummy()
        {
            var actor = entry.Session.Actor; var dummy = entry.Session.Dummy;
            actor.ResetState(); actor.Motor.Controller.enabled = false;
            actor.transform.SetPositionAndRotation(dummy.transform.position + new Vector3(-1, 0.03f, -8), Quaternion.identity);
            actor.Motor.Controller.enabled = true; UnityEngine.Physics.SyncTransforms(); entry.View.BindTarget(actor.CameraAnchor, true);
            InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Right)); yield return new WaitForSeconds(0.2f);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Q)); yield return Wait(() => actor.Interaction.IsCapturing);
            Vector3 aim = entry.View.Camera.WorldToViewportPoint(dummy.transform.position + Vector3.up * 1.1f);
            Vector2 delta = new Vector2((aim.x - 0.5f) * 1080 * entry.View.Camera.aspect, (aim.y - 0.5f) * 1080);
            InputSystem.QueueStateEvent(mouse, new MouseState { delta = delta }.WithButton(MouseButton.Right)); yield return null;
            Assert.That(actor.Interaction.LastTrajectoryError, Is.EqualTo(MochiGrove.Gameplay.Runtime.Trajectory.TrajectoryError.None));
        }
        [UnityTest]
        public IEnumerator RealDrawnProjectileCoolsMatterAirAndGroundAndTrainingResetKeepsWorldHeat()
        {
            var actor = entry.Session.Actor; var dummy = entry.Session.Dummy;
            actor.ResetState(); actor.Motor.Controller.enabled = false;
            actor.transform.SetPositionAndRotation(dummy.transform.position + new Vector3(-1, 0.03f, -8), Quaternion.identity);
            actor.Motor.Controller.enabled = true; UnityEngine.Physics.SyncTransforms(); entry.View.BindTarget(actor.CameraAnchor, true);
            InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Right)); yield return new WaitForSeconds(0.2f);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Q)); yield return Wait(() => actor.Interaction.IsCapturing);
            Vector3 aim = entry.View.Camera.WorldToViewportPoint(dummy.transform.position + Vector3.up * 1.1f);
            Vector2 delta = new Vector2((aim.x - 0.5f) * 1080 * entry.View.Camera.aspect, (aim.y - 0.5f) * 1080);
            InputSystem.QueueStateEvent(mouse, new MouseState { delta = delta }.WithButton(MouseButton.Right)); yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return Wait(() => entry.Session.SpellHits > 0 && entry.Environment.Simulation.ActiveSourceCount == 0);
            Assert.That(entry.Environment.TryReadBody(dummy.GetComponent<EnvironmentBody>(), out var cooledBody), Is.True);
            Assert.That(cooledBody.TemperatureCelsius, Is.LessThan(20));
            Vector3 middle = Vector3.Lerp(actor.transform.position + Vector3.up * 1.15f, dummy.transform.position + Vector3.up * 1.1f, 0.5f);
            Assert.That(entry.Environment.TryReadAir(middle, out var air), Is.True); Assert.That(air.TemperatureCelsius, Is.LessThan(20));
            Assert.That(entry.Environment.TryReadSurface(middle, out var soil), Is.True); Assert.That(soil.TemperatureCelsius, Is.LessThan(20));
            entry.RequestReset(); yield return Wait(() => !entry.OperationActive && entry.Session.Phase == TrainingPhase.Active);
            Assert.That(entry.Environment.Simulation.TryRead(soil.Key, out var retained), Is.True); Assert.That(retained.TemperatureCelsius, Is.LessThan(20));
        }
        [UnityTest]
        public IEnumerator TwentyTrainingCyclesDoNotAccumulateBodiesSourceLeasesOrBorrowedWorldHandles()
        {
            entry.RequestExit(); yield return Wait(() => !entry.OperationActive && entry.Session.Phase == TrainingPhase.Stopped);
            int baseline = entry.Environment.BodyCount;
            for (int i = 0; i < 20; ++i)
            {
                entry.RequestStart(); yield return Wait(() => !entry.OperationActive && entry.Session.Phase == TrainingPhase.Active);
                entry.RequestReset(); yield return Wait(() => !entry.OperationActive && entry.Session.Phase == TrainingPhase.Active);
                entry.RequestExit(); yield return Wait(() => !entry.OperationActive && entry.Session.Phase == TrainingPhase.Stopped);
                Assert.That(entry.Environment.BodyCount, Is.EqualTo(baseline)); Assert.That(entry.Environment.Simulation.ActiveSourceCount, Is.Zero);
                Assert.That(entry.World.enabled, Is.True); Assert.That(entry.World.LoadsStarted - entry.World.LoadsReleased, Is.EqualTo(entry.World.ActiveCellCount));
            }
        }
        private T SceneComponent<T>(Func<T, bool> predicate) where T : Component
        {
            foreach (var root in entry.gameObject.scene.GetRootGameObjects()) foreach (var component in root.GetComponentsInChildren<T>(true)) if (predicate(component)) return component;
            throw new InvalidOperationException("Required authored validation object missing: " + typeof(T).Name);
        }
        private IEnumerator Wait(Func<bool> condition)
        {
            double deadline = Time.realtimeSinceStartupAsDouble + 30;
            while (!condition())
            {
                Assert.That(entry.Environment.LastError, Is.Null); Assert.That(entry.Session?.Error, Is.Null);
                Assert.That(Time.realtimeSinceStartupAsDouble, Is.LessThan(deadline)); yield return null;
            }
        }
    }
}
#endif
