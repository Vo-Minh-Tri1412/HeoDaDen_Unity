#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using MochiGrove.Environment.Runtime;
using MochiGrove.Environment.Integration;
using MochiGrove.Gameplay.Runtime.Timing;
using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.Gameplay.Runtime.Actions;
using MochiGrove.Gameplay.Runtime.Trajectory;
using MochiGrove.World.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MochiGrove.Environment.Tests.PlayMode
{
    public sealed class EnvironmentWorldPlayTests
    {
        private WorldBootstrap bootstrap;
        private EnvironmentWorldHost host;
        private SimulationClock clock;
        private GameObject fixture;
        private EnvironmentalMaterialDefinition material;
        private EnvironmentalSimulationProfile profile;
        private TerrainMaterialBinding mapping;
        private ThermalSourceProfile cold;
        private readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            const string path = "Assets/MochiGrove/World/Generated/v004/WorldIsland.unity";
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Single));
            foreach (var root in SceneManager.GetSceneByPath(path).GetRootGameObjects()) if (root.TryGetComponent<WorldBootstrap>(out var b)) bootstrap = b;
            yield return Wait(() => bootstrap.Ready && bootstrap.Streamer.IsSettled);
            bootstrap.Explorer.ControlsEnabled = false;
            material = Make<EnvironmentalMaterialDefinition>(); profile = Make<EnvironmentalSimulationProfile>(); mapping = Make<TerrainMaterialBinding>();
            var m = new SerializedObject(material); m.FindProperty("materialId").stringValue = "fixture-ground"; m.FindProperty("volumetricHeatCapacity").doubleValue = 1000; m.ApplyModifiedPropertiesWithoutUndo();
            var ids = new SortedSet<string>(StringComparer.Ordinal); var cells = new List<WorldCellNotification>(); bootstrap.Streamer.CopyReadyCells(cells);
            foreach (var cell in cells) foreach (string id in cell.Cell.SurfaceIds) ids.Add(id);
            var map = new SerializedObject(mapping); map.FindProperty("air").objectReferenceValue = material;
            var entries = map.FindProperty("surfaces"); entries.arraySize = ids.Count; int i = 0;
            foreach (string id in ids) { var e = entries.GetArrayElementAtIndex(i++); e.FindPropertyRelative("surfaceId").stringValue = id; e.FindPropertyRelative("material").objectReferenceValue = material; }
            map.ApplyModifiedPropertiesWithoutUndo();
            cold = Make<ThermalSourceProfile>();
            fixture = new GameObject("EnvironmentIntegrationFixture"); host = fixture.AddComponent<EnvironmentWorldHost>(); Configure(host); clock = new SimulationClock();
            host.Initialize(bootstrap.Streamer, clock, false); Assert.That(host.Ready, Is.True, host.LastError);
        }
        private T Make<T>() where T : ScriptableObject { var value = ScriptableObject.CreateInstance<T>(); owned.Add(value); return value; }
        private void Configure(EnvironmentWorldHost target)
        {
            var s = new SerializedObject(target); s.FindProperty("simulationProfile").objectReferenceValue = profile; s.FindProperty("terrainMapping").objectReferenceValue = mapping;
            var entries = s.FindProperty("projectileInfluences"); entries.arraySize = 1;
            entries.GetArrayElementAtIndex(0).FindPropertyRelative("abilityId").stringValue = "fixture-projectile";
            entries.GetArrayElementAtIndex(0).FindPropertyRelative("source").objectReferenceValue = cold; s.ApplyModifiedPropertiesWithoutUndo();
        }
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (host != null) host.Dispose(); if (fixture != null) UnityEngine.Object.Destroy(fixture);
            if (bootstrap != null)
            {
                var streamer = bootstrap.Streamer; streamer.enabled = false;
                yield return Wait(() => streamer.OutstandingOperations == 0);
                Assert.That(streamer.LoadsStarted, Is.EqualTo(streamer.LoadsReleased));
                var scene = bootstrap.gameObject.scene; var empty = SceneManager.CreateScene("EnvironmentFixtureCleanup"); SceneManager.SetActiveScene(empty);
                yield return SceneManager.UnloadSceneAsync(scene);
            }
            foreach (var value in owned) if (value != null) UnityEngine.Object.Destroy(value); owned.Clear();
            yield return null;
        }
        [UnityTest]
        public IEnumerator PrewarmingTheFuturePathDoesNotCoolItBeforeTheSourceArrives()
        {
            bootstrap.Streamer.TryGetGround(bootstrap.Explorer.transform.position, out var ground);
            Vector3 start = ground.point + Vector3.up * 5, end = start + Vector3.right * 10;
            var bounds = new Bounds((start + end) * 0.5f, new Vector3(13, 3, 3));
            Assert.That(host.Influences.TryOpen(new SourceIdentity(new Guid("33333333-4444-5555-6666-777777777777"), 1), new ThermalSourceSnapshot(-1000, 1, 0), bounds, out var source), Is.EqualTo(ThermalFailure.None));
            Assert.That(host.TryReadAir(start, out var initial), Is.True); Assert.That(initial.TemperatureCelsius, Is.EqualTo(20));
            Assert.That(host.TryReadAir(end, out var future), Is.True); Assert.That(future.TemperatureCelsius, Is.EqualTo(20));
            Assert.That(source.Apply(new SweptInfluenceInterval(start, start + Vector3.right * 0.4f, 0.1)), Is.EqualTo(ThermalFailure.None));
            host.Simulation.Flush(); host.TryReadAir(end, out future); host.TryReadAir(start, out var arrived);
            Assert.That(future.TemperatureCelsius, Is.EqualTo(20)); Assert.That(arrived.TemperatureCelsius, Is.LessThan(20));
            source.Dispose(); host.Simulation.Flush(); Assert.That(host.Simulation.ActiveSourceCount, Is.Zero);
            yield return null;
        }
        [UnityTest]
        public IEnumerator EquivalentColdInputsFromDifferentSourcesHaveTheSameMaterialOutcome()
        {
            bootstrap.Streamer.TryGetGround(bootstrap.Explorer.transform.position, out var ground); Vector3 point = ground.point + Vector3.up * 5;
            var definition = new ThermalSourceSnapshot(-1000, 1, 0); var bounds = new Bounds(point, Vector3.one * 3);
            host.Influences.TryOpen(new SourceIdentity(new Guid("44444444-5555-6666-7777-888888888888"), 1), definition, bounds, out var magic);
            magic.Apply(new SweptInfluenceInterval(point, point, 0.1)); magic.Dispose(); host.Simulation.Flush(); host.TryReadAir(point, out var first);
            host.Simulation.ResetWorld();
            host.Influences.TryOpen(new SourceIdentity(new Guid("55555555-6666-7777-8888-999999999999"), 1), definition, bounds, out var device);
            device.Apply(new SweptInfluenceInterval(point, point, 0.1)); device.Dispose(); host.Simulation.Flush(); host.TryReadAir(point, out var second);
            Assert.That(second.EnergyJoules, Is.EqualTo(first.EnergyJoules)); Assert.That(second.Phase, Is.EqualTo(first.Phase));
            yield return null;
        }
        [UnityTest]
        public IEnumerator OptimizedExposureAndUniformProofsMatchGlobalPhysicsForGroundWallsAndMovement()
        {
            bootstrap.Streamer.TryGetGround(bootstrap.Explorer.transform.position, out var ground);
            Vector3 origin = ground.point + Vector3.up * 2;
            var wall = CubeBody(origin + Vector3.right, new Vector3(0.12f, 4, 4), "18181818-3838-5858-7878-989898989898");
            var target = CubeBody(origin + Vector3.right * 2, Vector3.one * 0.6f, "19191919-3939-5959-7979-999999999999");
            for (int i = 0; i < 70; ++i)
            {
                var part = new GameObject("CompoundOracleCollider"); part.transform.SetParent(wall.transform, false);
                part.transform.localPosition = new Vector3(0, (i % 10 - 4.5f) * 0.05f, (i / 10 - 3) * 0.05f);
                part.AddComponent<BoxCollider>().size = new Vector3(0.6f, 0.02f, 0.02f);
            }
            host.BindHierarchy(fixture.transform, new Guid("20202020-4040-6060-8080-A0A0A0A0A0A0"));
            host.PrepareArea(new Bounds(origin, Vector3.one * 10)); UnityEngine.Physics.SyncTransforms();
            var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var optimized = (IUniformEnvironmentExposure)host.Influences.GetType().GetField("geometry", flags).GetValue(host.Influences);
            var begin = (Action<Vector3, float>)optimized.GetType().GetMethod("BeginSample", flags).CreateDelegate(typeof(Action<Vector3, float>), optimized);
            var end = (Action)optimized.GetType().GetMethod("EndInterval", flags).CreateDelegate(typeof(Action), optimized);
            var reference = new NativeExposureReference(host, fixture.transform); var random = new System.Random(18381);
            for (int movement = 0; movement < 2; ++movement)
            {
                if (movement > 0) { wall.transform.position += Vector3.forward * 3; UnityEngine.Physics.SyncTransforms(); host.Step(host.Simulation.Tick + 1); }
                foreach (var source in new[] { origin, origin - Vector3.up * 1.98f, wall.transform.position, origin + Vector3.forward * 1.4f })
                {
                    begin(source, 3);
                    try
                    {
                        for (int i = 0; i < 300; ++i)
                        {
                            var offset = new Vector3((float)random.NextDouble() * 2 - 1, (float)random.NextDouble() * 2 - 1, (float)random.NextDouble() * 2 - 1) * 1.6f;
                            var point = source + offset;
                            var key = EnvironmentKey.Air(host.Grid.X(point.x), host.Grid.Y(point.y), host.Grid.Z(point.z));
                            Assert.That(optimized.Exposed(source, point, key), Is.EqualTo(reference.Exposed(source, point, key)), "Air LOS at " + point);
                            AssertUniformProof(optimized, reference, source, point, key);
                            key = EnvironmentKey.Surface(key.X, key.Z);
                            Assert.That(optimized.Exposed(source, point, key), Is.EqualTo(reference.Exposed(source, point, key)), "Surface LOS at " + point);
                            AssertUniformProof(optimized, reference, source, point, key);
                        }
                        host.TryReadBody(target, out var receiver);
                        if (Vector3.Distance(source, target.transform.position) <= 3)
                            Assert.That(optimized.Exposed(source, target.transform.position, receiver.Key), Is.EqualTo(reference.Exposed(source, target.transform.position, receiver.Key)));
                    }
                    finally { end(); }
                }
            }
            yield return null;
        }
        private static void AssertUniformProof(IUniformEnvironmentExposure optimized, IEnvironmentExposure reference, Vector3 source, Vector3 point, EnvironmentKey key)
        {
            if (!optimized.TryUniformExposure(source, new Bounds(point, Vector3.one * 0.04f), key, out bool proof)) return;
            for (int corner = 0; corner < 8; ++corner)
            {
                var p = point + new Vector3((corner & 1) == 0 ? -0.02f : 0.02f, (corner & 2) == 0 ? -0.02f : 0.02f, (corner & 4) == 0 ? -0.02f : 0.02f);
                Assert.That(proof, Is.EqualTo(reference.Exposed(source, p, key)), "Uniform proof at " + p);
            }
        }
        [UnityTest]
        public IEnumerator AWallReceivesColdButBlocksDirectCoolingOfMatterBehindIt()
        {
            bootstrap.Streamer.TryGetGround(bootstrap.Explorer.transform.position, out var ground); Vector3 origin = ground.point + Vector3.up * 4;
            var wall = CubeBody(origin + Vector3.right, new Vector3(0.1f, 4, 4), "66666666-7777-8888-9999-AAAAAAAAAAAA");
            var target = CubeBody(origin + Vector3.right * 2, Vector3.one * 0.5f, "77777777-8888-9999-AAAA-BBBBBBBBBBBB");
            host.BindHierarchy(fixture.transform, new Guid("88888888-9999-AAAA-BBBB-CCCCCCCCCCCC")); UnityEngine.Physics.SyncTransforms();
            var sourceProfile = new ThermalSourceSnapshot(-1000, 3, 0);
            Assert.That(host.Influences.TryOpen(new SourceIdentity(new Guid("99999999-AAAA-BBBB-CCCC-DDDDDDDDDDDD"), 1), sourceProfile, new Bounds(origin, Vector3.one * 7), out var source), Is.EqualTo(ThermalFailure.None));
            source.Apply(new SweptInfluenceInterval(origin, origin, 0.1)); host.Simulation.Flush();
            host.TryReadBody(target, out var behind); host.TryReadBody(wall, out var front);
            Assert.That(behind.TemperatureCelsius, Is.EqualTo(20)); Assert.That(front.TemperatureCelsius, Is.LessThan(20));
            UnityEngine.Object.Destroy(wall.gameObject); yield return null; UnityEngine.Physics.SyncTransforms();
            source.Apply(new SweptInfluenceInterval(origin, origin, 0.1)); source.Dispose(); host.Simulation.Flush(); host.TryReadBody(target, out var exposed);
            Assert.That(exposed.TemperatureCelsius, Is.LessThan(20));
        }
        private EnvironmentBody CubeBody(Vector3 position, Vector3 scale, string id)
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube); cube.transform.SetParent(fixture.transform); cube.transform.position = position; cube.transform.localScale = scale;
            var body = cube.AddComponent<EnvironmentBody>(); var serialized = new SerializedObject(body);
            serialized.FindProperty("localBodyGuid").stringValue = id; serialized.FindProperty("material").objectReferenceValue = material;
            serialized.FindProperty("geometry").objectReferenceValue = cube.GetComponent<Collider>(); serialized.ApplyModifiedPropertiesWithoutUndo(); return body;
        }

        [UnityTest]
        public IEnumerator IgnitedFuelWarmsANeighbourAfterTheIgnitingSourceCloses()
        {
            bootstrap.Streamer.TryGetGround(bootstrap.Explorer.transform.position, out var ground);
            Vector3 point = ground.point + Vector3.up * 2;
            var wood = CubeBody(point, Vector3.one * .4f, "72f33da9-183a-4e42-9077-04fe39036931");
            var neighbour = CubeBody(point + Vector3.right * .85f, Vector3.one * .25f, "56715e24-ec22-4efc-9412-2c8c426764e0");
            var spare = CubeBody(point + Vector3.right * 4, Vector3.one * .25f, "c04c8805-a083-43df-9773-b4647e77abfa");
            var source = Make<ThermalSourceProfile>();
            var authoredSource = new SerializedObject(source);
            authoredSource.FindProperty("wattsPerCubicMetre").doubleValue = 60000;
            authoredSource.FindProperty("influenceRadius").floatValue = 1.7f;
            authoredSource.ApplyModifiedPropertiesWithoutUndo();
            var material = Make<CombustibleMaterial>();
            var authoredMaterial = new SerializedObject(material);
            authoredMaterial.FindProperty("ignitionCelsius").doubleValue = 42;
            authoredMaterial.FindProperty("burnSeconds").floatValue = 1;
            authoredMaterial.FindProperty("consumed").boolValue = false;
            authoredMaterial.FindProperty("heatWhileBurning").objectReferenceValue = source;
            authoredMaterial.ApplyModifiedPropertiesWithoutUndo();
            var flame = new GameObject("Flame visual");
            flame.transform.SetParent(fixture.transform, false);
            var fuel = wood.gameObject.AddComponent<CombustibleBody>();
            var authoredFuel = new SerializedObject(fuel);
            authoredFuel.FindProperty("material").objectReferenceValue = material;
            authoredFuel.FindProperty("firePrefab").objectReferenceValue = flame;
            authoredFuel.FindProperty("fireAnchor").objectReferenceValue = wood.transform;
            authoredFuel.FindProperty("visualRoot").objectReferenceValue = wood.transform;
            authoredFuel.ApplyModifiedPropertiesWithoutUndo();
            host.BindHierarchy(fixture.transform, Guid.NewGuid());
            UnityEngine.Physics.SyncTransforms();
            Assert.That(host.TryReadBody(wood, out var initially), Is.True);
            Assert.That(host.Simulation.TryOpenSource(new SourceIdentity(Guid.NewGuid(), 1), out var ignition),
                Is.EqualTo(ThermalFailure.None));
            Assert.That(host.Simulation.Deposit(ignition, initially.Key, 3000, 1), Is.EqualTo(ThermalFailure.None));
            ignition.Dispose();
            host.Step(6);
            Assert.That(fuel.IsBurning, Is.True);
            Assert.That(host.Simulation.ActiveSourceCount, Is.Zero, "The igniting source is already gone.");
            host.Step(36);
            host.Simulation.Flush();
            Assert.That(host.TryReadBody(neighbour, out var warmed) && warmed.TemperatureCelsius > 23, Is.True);
            Assert.That(host.TryReadBody(spare, out var untouched) && untouched.TemperatureCelsius < 21, Is.True);
            host.Step(90);
            Assert.That(fuel.IsSpent, Is.True);
            Assert.That(host.Simulation.ActiveSourceCount, Is.Zero);
            yield return null;
        }
        [UnityTest]
        public IEnumerator TwoHundredMillisecondCatchupMatchesTwelveSingleTicksWithoutDroppingInfluence()
        {
            bootstrap.Streamer.TryGetGround(bootstrap.Explorer.transform.position, out var ground);
            Vector3 point = ground.point + Vector3.up * 8; host.PrepareArea(new Bounds(point, Vector3.one * 3));
            Assert.That(host.TryReadAir(point, out var baseline), Is.True);
            host.Simulation.TryOpenSource(new SourceIdentity(new Guid("14243444-5464-7484-9414-243444546474"), 1), out var source);
            long command = 0; int inputs = 0;
            Action<long> feed = tick => { Assert.That(host.Simulation.Deposit(source, baseline.Key, -10, ++command), Is.EqualTo(ThermalFailure.None)); ++inputs; };
            host.BeforeThermalStep += feed;
            try
            {
                long start = host.Simulation.Tick; host.Step(start + 12);
                Assert.That(inputs, Is.EqualTo(12)); Assert.That(host.Simulation.AcceptedExternalJoules, Is.EqualTo(-120));
                host.Simulation.TryRead(baseline.Key, out var batched); source.Dispose(); host.Simulation.Flush();
                host.Simulation.ResetWorld(); command = 0; inputs = 0;
                host.Simulation.TryOpenSource(new SourceIdentity(new Guid("14243444-5464-7484-9414-243444546474"), 2), out source);
                start = host.Simulation.Tick; for (int i = 1; i <= 12; ++i) host.Step(start + i);
                host.Simulation.TryRead(baseline.Key, out var singles);
                Assert.That(inputs, Is.EqualTo(12)); Assert.That(host.Simulation.AcceptedExternalJoules, Is.EqualTo(-120));
                Assert.That(singles.EnergyJoules, Is.EqualTo(batched.EnergyJoules).Within(1e-8)); Assert.That(host.LastError, Is.Null);
            }
            finally { host.BeforeThermalStep -= feed; source.Dispose(); host.Simulation.Flush(); }
            yield return null;
        }
        [UnityTest]
        public IEnumerator RuntimeTerrainChangesStopSimulationAndPreserveAcceptedHeat()
        {
            bootstrap.Streamer.TryGetGround(bootstrap.Explorer.transform.position, out var ground);
            host.PrepareArea(new Bounds(ground.point + Vector3.up, Vector3.one * 3));
            host.TryReadSurface(ground.point, out var before);
            var cells = new List<WorldCellNotification>(); bootstrap.Streamer.CopyReadyCells(cells);
            var cell = cells.Find(item => item.Coordinate.x == before.Region.X && item.Coordinate.y == before.Region.Z).Cell;
            var original = cell.Terrain.terrainData; var clone = UnityEngine.Object.Instantiate(original);
            try
            {
                LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("\\[Environment\\] Bound terrain .* changed"));
                cell.Terrain.terrainData = clone; cell.Collider.terrainData = clone;
                clone.SetHeights(0, 0, new[,] { { clone.GetHeight(0, 0) / clone.size.y } });
                Assert.That(host.Ready, Is.False); Assert.That(host.LastError, Does.Contain("cached thermal state retained"));
                host.Step(600); host.Simulation.TryRead(before.Key, out var retained);
                Assert.That(retained.EnergyJoules, Is.EqualTo(before.EnergyJoules));
            }
            finally { cell.Terrain.terrainData = original; cell.Collider.terrainData = original; UnityEngine.Object.Destroy(clone); }
            yield return null;
        }
        [UnityTest]
        public IEnumerator FailedWorldPreparationIsNotReportedAsThePlayerCancellingInput()
        {
            bootstrap.Streamer.TryGetGround(bootstrap.Explorer.transform.position, out var ground);
            var body = CubeBody(ground.point + Vector3.up * 5, Vector3.one, "15151515-3535-5555-7575-959595959595");
            host.BindHierarchy(fixture.transform, new Guid("16161616-3636-5656-7676-969696969696"));
            var observers = host.ProjectileObservers;
            body.transform.localScale *= 1.1f;
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("\\[Environment\\] Reshaping bound matter"));
            host.Step(1); Assert.That(host.Ready, Is.False);
            Assert.That(observers.TryPrepare(default, out var observer), Is.EqualTo(AbilityFailure.InvalidRequest));
            Assert.That(observer, Is.Null); Assert.That(host.LastPreparationError, Is.EqualTo(host.LastError));
            Assert.That(host.Simulation.ActiveSourceCount, Is.Zero);
            yield return null;
        }
        [UnityTest]
        public IEnumerator MovingAndDisablingMatterInvalidateCachedConductiveContacts()
        {
            bootstrap.Streamer.TryGetGround(bootstrap.Explorer.transform.position, out var ground);
            Vector3 origin = ground.point + Vector3.up * 8;
            var hot = CubeBody(origin, Vector3.one * 0.5f, "10203040-5060-7080-9010-203040506070");
            var coldBody = CubeBody(origin + Vector3.right * 0.5f, Vector3.one * 0.5f, "10203040-5060-7080-9010-203040506071");
            var authored = new SerializedObject(hot); authored.FindProperty("initialCelsius").doubleValue = 100; authored.ApplyModifiedPropertiesWithoutUndo();
            host.BindHierarchy(fixture.transform, new Guid("10203040-5060-7080-9010-203040506072"));
            host.Step(12); host.TryReadBody(coldBody, out var touching); Assert.That(touching.TemperatureCelsius, Is.GreaterThan(20));
            coldBody.transform.position += Vector3.right * 10; UnityEngine.Physics.SyncTransforms();
            host.Step(24); host.TryReadBody(coldBody, out var apart);
            Assert.That(apart.TemperatureCelsius, Is.LessThanOrEqualTo(touching.TemperatureCelsius));
            coldBody.enabled = false; host.Step(36); host.TryReadBody(coldBody, out var disabled);
            Assert.That(disabled.EnergyJoules, Is.EqualTo(apart.EnergyJoules));
            coldBody.transform.position = origin + Vector3.right * 0.5f; coldBody.enabled = true;
            host.Step(48); host.TryReadBody(coldBody, out var restored);
            Assert.That(restored.TemperatureCelsius, Is.GreaterThan(apart.TemperatureCelsius)); Assert.That(host.LastError, Is.Null);
            yield return null;
        }
        [UnityTest]
        public IEnumerator EnvironmentalReservationFailureCannotSpendManaOrStartAbilityCooldown()
        {
            bootstrap.Streamer.TryGetGround(bootstrap.Explorer.transform.position, out var ground); Vector3 start = ground.point + Vector3.up * 5;
            var roots = new GameObject("ProjectileReservationFixture"); roots.transform.SetParent(fixture.transform);
            var owner = new GameObject("Owner"); owner.transform.SetParent(roots.transform);
            var staging = new GameObject("Staging"); staging.transform.SetParent(roots.transform); staging.SetActive(false);
            var visual = new GameObject("Visual"); visual.transform.SetParent(staging.transform); visual.SetActive(false);
            var pathBuilder = new TrajectoryProcessor();
            Assert.That(pathBuilder.Build(new[] { new Vector2(0.4f, 0.5f), new Vector2(0.6f, 0.5f) },
                new CameraSnapshot(start - Vector3.forward * 3, Quaternion.identity, 60, 1), start, start + Vector3.forward * 5,
                new TrajectorySettings(25, 40, 0.2f, 0.75f, 256, 256, 4, 24, 8)), Is.EqualTo(TrajectoryError.None));
            var settings = new ProjectileSettings("fixture-projectile", 25, 20, 45, 21, 300, 18, 0.12f, 0.02f, visual);
            var held = new List<ThermalSourceLease>();
            for (int i = 0; i < 8; ++i)
            { Assert.That(host.Simulation.TryOpenSource(new SourceIdentity(new Guid(i + 1, 0, 0, new byte[8]), 1), out var lease), Is.EqualTo(ThermalFailure.None)); held.Add(lease); }
            var budget = new AbilityBudget(100, 0, 0);
            using (var time = new TimeOverrideService(new UnityTimeBackend()))
            using (var launcher = new ProjectileLauncher(owner.transform, roots.transform, staging.transform, 1, ~0, host.ProjectileObservers))
            using (var execution = new AbilityExecutor(123, new ActionCoordinator(), budget, clock, time, launcher))
            {
                execution.TryBegin(new AbilityRequest(settings, 1), out var failed);
                Assert.That(execution.Commit(failed, pathBuilder.Freeze()), Is.EqualTo(AbilityFailure.CapacityReached));
                Assert.That(budget.Mana, Is.EqualTo(100)); Assert.That(budget.Check(settings.Id, 20, clock.Tick), Is.EqualTo(AbilityFailure.None));
                execution.Cancel(failed); foreach (var lease in held) lease.Dispose();
                execution.TryBegin(new AbilityRequest(settings, 1), out var accepted);
                Assert.That(execution.Commit(accepted, pathBuilder.Freeze()), Is.EqualTo(AbilityFailure.None));
                Assert.That(budget.Mana, Is.EqualTo(80)); launcher.CancelAll(); host.Simulation.Flush();
                Assert.That(host.Simulation.ActiveSourceCount, Is.Zero);
            }
            yield return null;
        }
        [UnityTest]
        public IEnumerator ObservationDoesNotAllocateMatterOrChangeSimulation()
        {
            int count = host.Simulation.NodeCount;
            Assert.That(host.TryReadSurface(bootstrap.Explorer.transform.position, out _), Is.False);
            Assert.That(host.TryReadAir(bootstrap.Explorer.transform.position + Vector3.up * 10, out _), Is.False);
            Assert.That(host.Simulation.NodeCount, Is.EqualTo(count));
            Assert.Throws<InvalidOperationException>(host.ResetOwnedWorld);
            yield return null;
        }

        [UnityTest]
        public IEnumerator OneFlightCanApplyWindAndThermalEffectsThroughTheSameObserver()
        {
            Assert.That(bootstrap.Streamer.TryGetGround(bootstrap.Explorer.transform.position, out var ground), Is.True);
            Vector3 start = ground.point + Vector3.up * 5;
            var owner = new GameObject("CombinedInfluenceOwner");
            owner.transform.SetParent(fixture.transform);
            var staging = new GameObject("Staging");
            staging.transform.SetParent(fixture.transform);
            staging.SetActive(false);
            var wind = Make<MochiGrove.Gameplay.Runtime.WorldObjects.WindImpulseProfile>();
            var body = MakeWindTarget(start + Vector3.forward * 2 + Vector3.right * .6f, 10);
            var builder = new TrajectoryProcessor();
            Assert.That(builder.Build(new[] { new Vector2(.4f, .5f), new Vector2(.6f, .5f) },
                new CameraSnapshot(start - Vector3.forward * 3, Quaternion.identity, 60, 1), start, start + Vector3.forward * 5,
                new TrajectorySettings(25, 40, .2f, .75f, 256, 256, 4, 24, 8)), Is.EqualTo(TrajectoryError.None));
            var settings = new ProjectileSettings("fixture-projectile", 0, 9, 45, 21, 300, 18, .1f, .02f, staging,
                influences: new MochiGrove.Gameplay.Runtime.WorldObjects.WorldInfluenceProfile[] { wind });
            UnityEngine.Physics.SyncTransforms();
            int obstacles = ~(1 << body.gameObject.layer);
            using var launcher = new ProjectileLauncher(owner.transform, fixture.transform, staging.transform, 1, obstacles,
                host.ProjectileObservers);
            Assert.That(launcher.TryPrepare(new ProjectileRequest(123, 1, settings, builder.Freeze()), out var reserved),
                Is.EqualTo(AbilityFailure.None));
            using (reserved)
            {
                Assert.That(reserved.Activate(), Is.True);
                for (int i = 0; i < 60 && launcher.ActiveCount != 0; i++) launcher.Step();
                host.Simulation.Flush();
                Assert.That(host.Simulation.AcceptedExternalJoules, Is.LessThan(0));
                Assert.That(host.Simulation.ActiveSourceCount, Is.Zero);
                Assert.That(launcher.ActiveCount + launcher.ReservedCount, Is.Zero);
            }
            yield return new WaitForFixedUpdate();
            Assert.That(body.linearVelocity.magnitude, Is.InRange(3f, 6.5f), "a source applies one shove, even across many adjacent segments");
        }

        [UnityTest]
        public IEnumerator WindDoesNotPushThroughACoverWall()
        {
            Vector3 start = new Vector3(30000, 3000, 30000);
            var wind = Make<MochiGrove.Gameplay.Runtime.WorldObjects.WindImpulseProfile>();
            var body = MakeWindTarget(start + Vector3.right * .8f, 10);
            var wall = new GameObject("Wind cover");
            wall.transform.SetParent(fixture.transform);
            wall.transform.position = start + Vector3.right * .42f;
            wall.AddComponent<BoxCollider>().size = new Vector3(.1f, 2, 3);
            UnityEngine.Physics.SyncTransforms();
            var context = new MochiGrove.Gameplay.Runtime.WorldObjects.WorldInfluenceContext(null, 1, default, 1, 1, 1, 1);
            using var source = wind.Open(context);
            Assert.That(source.Apply(start - Vector3.forward * .4f, start + Vector3.forward * .4f, .08), Is.True);
            yield return new WaitForFixedUpdate();
            Assert.That(body.linearVelocity.sqrMagnitude, Is.LessThan(.0001f));
            wall.SetActive(false);
            UnityEngine.Physics.SyncTransforms();
            Assert.That(source.Apply(start - Vector3.forward * .4f, start + Vector3.forward * .4f, .08), Is.True);
            yield return new WaitForFixedUpdate();
            Assert.That(body.linearVelocity.z, Is.EqualTo(5.4f).Within(.1f));
        }

        private Rigidbody MakeWindTarget(Vector3 position, float mass)
        {
            var target = new GameObject("Wind target");
            target.transform.SetParent(fixture.transform);
            target.SetActive(false);
            target.layer = 2;
            target.transform.position = position;
            var body = target.AddComponent<Rigidbody>();
            body.mass = mass;
            body.useGravity = false;
            var hull = target.AddComponent<BoxCollider>();
            hull.size = Vector3.one * .35f;
            var movable = target.AddComponent<MochiGrove.Gameplay.Runtime.WorldObjects.MovableWorldObject>();
            var authoring = new SerializedObject(movable);
            authoring.FindProperty("displayName").stringValue = "Wind target";
            authoring.FindProperty("hull").objectReferenceValue = hull;
            authoring.ApplyModifiedPropertiesWithoutUndo();
            target.SetActive(true);
            return body;
        }
        [UnityTest]
        public IEnumerator PreparedTerrainAndAirRetainChangedStateThroughUnloadReloadWithoutCatchup()
        {
            Vector3 origin = bootstrap.Explorer.transform.position;
            Assert.That(bootstrap.Streamer.TryGetGround(origin, out var ground), Is.True);
            Vector3 airPoint = ground.point + Vector3.up * 4;
            host.PrepareArea(new Bounds(ground.point + Vector3.up * 3, new Vector3(4, 8, 4)));
            Assert.That(host.TryReadSurface(origin, out var soil), Is.True);
            Assert.That(host.TryReadAir(airPoint, out var air), Is.True);
            host.Simulation.TryOpenSource(new SourceIdentity(new Guid("11111111-2222-3333-4444-555555555555"), 1), out var source);
            Assert.That(host.Simulation.Deposit(source, soil.Key, -1000, 1), Is.EqualTo(ThermalFailure.None));
            Assert.That(host.Simulation.Deposit(source, air.Key, -1000, 2), Is.EqualTo(ThermalFailure.None));
            source.Dispose(); host.Step(1); host.Simulation.TryRead(soil.Key, out soil); host.Simulation.TryRead(air.Key, out air);
            double soilEnergy = soil.EnergyJoules, airEnergy = air.EnergyJoules;
            bool arrived = false; yield return bootstrap.Streamer.Teleport(bootstrap.Explorer.transform, new Vector3(-5000, 0, 1000), ok => arrived = ok);
            yield return Wait(() => bootstrap.Streamer.IsSettled); Assert.That(arrived, Is.True);
            host.Simulation.TryRead(soil.Key, out var suspended); Assert.That(suspended.Active, Is.False);
            host.Step(6000);
            yield return bootstrap.Streamer.Teleport(bootstrap.Explorer.transform, origin, ok => arrived = ok);
            yield return Wait(() => bootstrap.Streamer.IsSettled); Assert.That(arrived, Is.True);
            host.Simulation.TryRead(soil.Key, out var restoredSoil); host.Simulation.TryRead(air.Key, out var restoredAir);
            Assert.That(restoredSoil.Active, Is.True); Assert.That(restoredSoil.EnergyJoules, Is.EqualTo(soilEnergy));
            Assert.That(restoredAir.EnergyJoules, Is.EqualTo(airEnergy));
            Assert.That(host.LastError, Is.Null);
        }
        [UnityTest]
        public IEnumerator DisableAndTransientDestructionReleaseBindingsWithoutPersistentStateGrowth()
        {
            Assert.That(bootstrap.Streamer.TryGetGround(bootstrap.Explorer.transform.position, out var ground), Is.True);
            int baseline = host.Simulation.NodeCount;
            for (int i = 0; i < 20; ++i)
            {
                var cube = GameObject.CreatePrimitive(PrimitiveType.Cube); cube.transform.SetParent(fixture.transform); cube.transform.position = ground.point + Vector3.up * 3;
                var body = cube.AddComponent<EnvironmentBody>(); var s = new SerializedObject(body);
                s.FindProperty("localBodyGuid").stringValue = "22222222-3333-4444-5555-666666666666"; s.FindProperty("material").objectReferenceValue = material;
                s.FindProperty("geometry").objectReferenceValue = cube.GetComponent<Collider>(); s.ApplyModifiedPropertiesWithoutUndo();
                host.BindHierarchy(cube.transform, new Guid(i + 1, 0, 0, new byte[8])); Assert.That(host.TryReadBody(body, out var state), Is.True);
                body.enabled = false; host.Simulation.TryRead(state.Key, out var disabled); Assert.That(disabled.Active, Is.False);
                body.enabled = true; host.Simulation.TryRead(state.Key, out var active); Assert.That(active.Active, Is.True);
                UnityEngine.Object.Destroy(cube); yield return null;
                Assert.That(host.BodyCount, Is.Zero); Assert.That(host.Simulation.NodeCount, Is.EqualTo(baseline));
            }
        }
        [UnityTest]
        public IEnumerator ASecondHostCannotCreateParallelStateForTheSameStreamedWorld()
        {
            var second = fixture.AddComponent<EnvironmentWorldHost>(); Configure(second);
            Assert.Throws<InvalidOperationException>(() => second.Initialize(bootstrap.Streamer, clock, false));
            Assert.That(bootstrap.Streamer.enabled, Is.True); Assert.That(host.Ready, Is.True);
            UnityEngine.Object.Destroy(second); yield return null;
        }
        private IEnumerator Wait(Func<bool> condition)
        {
            double deadline = Time.realtimeSinceStartupAsDouble + 120;
            while (!condition()) { Assert.That(Time.realtimeSinceStartupAsDouble, Is.LessThan(deadline)); Assert.That(bootstrap.Streamer.LastError, Is.Null); yield return null; }
        }
    }
}
#endif
