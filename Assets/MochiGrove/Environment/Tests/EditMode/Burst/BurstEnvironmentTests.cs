using System;
using System.Collections.Generic;
using System.Linq;
using MochiGrove.Environment.Integration;
using MochiGrove.Environment.Integration.Burst;
using MochiGrove.Environment.Runtime;
using MochiGrove.Environment.Runtime.Burst;
using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.Gameplay.Runtime.WorldObjects.Burst;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MochiGrove.Environment.Tests.EditMode.Burst
{
    public sealed class BurstEnvironmentTests
    {
        [Test]
        public void WaterConservesVolumeAndRedistributesWhereAReceiverFills()
        {
            var samples = new[]
            {
                Water("near-target", 0.7, 1, 0, 0.1),
                Water("port", 1.5, 0.5, 0, 1),
                Water("starboard", 1.5, 0.5, 0, 1),
                Water("pool", 1, 0.8, 1, 1)
            };
            var result = BurstWaterTransfer.Plan(samples, 0.9);
            var reversed = BurstWaterTransfer.Plan(samples.Reverse().ToArray(), 0.9);
            Assert.That(result.SourceId, Is.EqualTo("pool"));
            Assert.That(result.CubicMetres, Is.EqualTo(0.9).Within(1e-12));
            Assert.That(result.Credits.Select(credit => credit.CubicMetres),
                Is.EqualTo(new[] { 0.1, 0.4, 0.4 }).Within(1e-12));
            Assert.That(result.Credits, Is.EqualTo(reversed.Credits));
        }

        [Test]
        public void WaterMovesOnlyExposedVolumeAndDryOrFullAreasProduceNoCue()
        {
            var donor = Water("pool", 1, 0.75, 0.5, 0.5);
            var receiver = Water("basin", 2, 0.5, 0, 0.2);
            Assert.That(BurstWaterTransfer.Plan(new[] { donor, receiver }, 1).CubicMetres, Is.EqualTo(0.2));
            Assert.That(BurstWaterTransfer.Plan(new[] { donor }, 1).CubicMetres, Is.Zero);
            Assert.That(BurstWaterTransfer.Plan(new[] { receiver }, 1).CubicMetres, Is.Zero);
        }

        [Test]
        public void WaterReservationsProtectCapacityAndPublishActualTransferOnce()
        {
            var cells = new List<GameObject>();
            var material = ScriptableObject.CreateInstance<EnvironmentalMaterialDefinition>();
            try
            {
                var pool = CreateVolume("pool", 0.75f, material, cells);
                var basin = CreateVolume("basin", 0.25f, material, cells);
                var hits = new[]
                {
                    new BurstHit("pool", 1, 0.75f, Vector3.right, Vector3.right),
                    new BurstHit("basin", 2, 0.5f, Vector3.left * 2, Vector3.left)
                };
                var preparer = new BurstWaterPreparation();
                MatterVolume Resolve(string id) => id == "pool" ? pool : basin;
                Assert.That(preparer.TryPrepare(hits, material, 0.5, Resolve, out var cancelled),
                    Is.EqualTo(AbilityFailure.None));
                Assert.That(preparer.TryPrepare(hits, material, 0.5, Resolve, out _),
                    Is.EqualTo(AbilityFailure.Busy));
                cancelled.Dispose();
                Assert.That(pool.Amount, Is.EqualTo(0.75f));
                Assert.That(preparer.TryPrepare(hits, material, 0.5, Resolve, out var ready),
                    Is.EqualTo(AbilityFailure.None));
                using (ready)
                {
                    var execution = new ActionExecutionId(new SubjectRef(SubjectKind.Agent, "caster", 1), 1);
                    var committed = ready.Commit(execution);
                    Assert.That(committed.Execution, Is.EqualTo(execution));
                    Assert.That(committed.Credits.Single().CubicMetres, Is.EqualTo(0.5));
                    Assert.That(basin.Amount, Is.EqualTo(0.75f));
                    Assert.That(pool.Amount + basin.Amount, Is.EqualTo(1f));
                    Assert.Throws<InvalidOperationException>(() => ready.Commit(execution));
                }
            }
            finally
            {
                foreach (var cell in cells) Object.DestroyImmediate(cell);
                Object.DestroyImmediate(material);
            }
        }

        [Test]
        public void ThermalKernelClipsTheSphereAndHalfCoverAndExcludesDirectCasterMatter()
        {
            var centre = ThermalVolume.Box(Vector3.zero, Vector3.one * 0.5f, Quaternion.identity);
            var outside = ThermalVolume.Sphere(Vector3.right * 4, 0.5f);
            var key = EnvironmentKey.Surface(0, 0);
            var profile = new ThermalSourceSnapshot(-1000, 3, 1, 0.1);
            var geometry = new BurstExposureFixture();
            double open = BurstThermalExposure.Joules(centre, key, false, Vector3.zero, profile, 0.1, 2, geometry);
            geometry.HalfCovered = true;
            Assert.That(open, Is.LessThan(0));
            Assert.That(BurstThermalExposure.Joules(centre, key, false, Vector3.zero, profile, 0.1, 2, geometry),
                Is.EqualTo(open * 0.5).Within(0.5));
            Assert.That(BurstThermalExposure.Joules(centre, key, true, Vector3.zero, profile, 0.1, 2, geometry), Is.Zero);
            Assert.That(BurstThermalExposure.Joules(outside, key, false, Vector3.zero, profile, 0.1, 2, geometry), Is.Zero);
        }

        [Test]
        public void ColdDoseFreezesShallowWaterAndThermalCursorPreventsReplayingExposure()
        {
            using var world = new ThermalWorld(new ThermalSimulationSettings(4, 32, 32));
            var region = new EnvironmentRegion(0, 0);
            world.AttachRegion(region);
            var shallowKey = EnvironmentKey.Surface(0, 0);
            var deepKey = EnvironmentKey.Surface(1, 0);
            var phase = new ThermalMixture(new ThermalMaterial("fixture-water", 1, 1000, 1, true, 0, 1000, 1000));
            world.Register(shallowKey, region, phase, 1, 0.02);
            world.Register(deepKey, region, phase, 2, 0.02);
            var volume = ThermalVolume.Box(Vector3.zero, Vector3.one * 0.5f, Quaternion.identity);
            var targets = new[] { new BurstThermalTarget(shallowKey, volume, false), new BurstThermalTarget(deepKey, volume, false) };
            var profile = new ThermalSourceSnapshot(-16500, 3, 1, 0.1);
            var source = new SourceIdentity(new Guid("8bb570a3-eed7-41bb-862b-85bac8c289d0"), 1);
            var state = new BurstThermalState(source, "bank", Vector3.zero, profile, 0, 0, 6, 0);
            Assert.That(BurstThermalPulse.TryReserve(world, state, out var pulse), Is.EqualTo(ThermalFailure.None));
            var exposure = new BurstExposureFixture();
            pulse.Activate();
            pulse.Advance(3, targets, exposure, 2);
            Assert.That(pulse.TryCapture(out var snapshot), Is.True);
            pulse.Dispose();
            world.Flush();
            Assert.That(BurstThermalPulse.TryReserve(world, snapshot, out var restored), Is.EqualTo(ThermalFailure.None));
            restored.Activate();
            restored.Advance(3, targets, exposure, 2);
            restored.Advance(6, targets, exposure, 2);
            world.Flush();
            world.TryRead(shallowKey, out var shallow);
            world.TryRead(deepKey, out var deep);
            double dose = BurstThermalExposure.Joules(volume, shallowKey, false, Vector3.zero, profile, 0.1, 2, exposure);
            Assert.That(shallow.EnergyJoules, Is.EqualTo(1020 + dose).Within(0.001));
            Assert.That(shallow.Phase, Is.EqualTo(ThermalPhase.Solid));
            Assert.That(deep.Phase, Is.EqualTo(ThermalPhase.Mixed));
        }

        [Test]
        public void RingIsClosedAndSupportsDurableTombstonesAcrossRestore()
        {
            var ring = Ring();
            Assert.That(BurstRingGeometry.TryBuild(ring, 0.5f, 32, Flat, _ => true, out var arcs), Is.True);
            Assert.That(arcs.Length, Is.EqualTo(13));
            Assert.That(arcs[0].Start, Is.EqualTo(arcs[^1].End));
            Assert.That(BurstRingGeometry.Volume(ring), Is.EqualTo(2 * Math.PI * 3 * 0.4 * 1.6).Within(1e-5));
            var store = new BurstRingStore(arcs.Length);
            Assert.That(store.TryReserve(ring, arcs, out var lease), Is.True);
            Assert.That(store.Capture().Records.Count, Is.Zero);
            using (lease) lease.Activate();
            Assert.That(store.TryRemoveArc(ring.Id, 2), Is.True);
            var snapshot = store.Capture();
            var loaded = new BurstRingStore(arcs.Length);
            Assert.That(loaded.TryRestore(new BurstRingSnapshot(snapshot.Revision, snapshot.Records.ToArray(), 2),
                (_, _) => true), Is.False);
            Assert.That(loaded.TryRestore(snapshot, (_, _) => false), Is.False);
            Assert.That(loaded.TryRestore(snapshot, (_, _) => true), Is.True);
            Assert.That(loaded.Revision, Is.EqualTo(2));
            Assert.That(loaded.Capture().Records[2].Removed, Is.True);
            Assert.That(loaded.TryReserve(ring, arcs, out _), Is.False);
        }

        [Test]
        public void OneUnreadyOrOccupiedSectorRejectsTheWholeRing()
        {
            var ring = Ring();
            Assert.That(BurstRingGeometry.TryBuild(ring, 0.5f, 32, Flat, arc => arc.Index != 4, out var blocked), Is.False);
            Assert.That(blocked, Is.Null);
            Assert.That(BurstRingGeometry.TryBuild(ring, 0.5f, 32,
                point => (point.x < 2, point, Vector3.up), _ => true, out _), Is.False);
            Assert.That(BurstRingGeometry.TryBuild(ring, 0.5f, 32,
                point => (true, point, Vector3.right), _ => true, out _), Is.False);
            Assert.That(BurstRingGeometry.TryBuild(ring, 2.9f, 32, Flat, _ => true, out _), Is.False);
            Assert.That(BurstRingGeometry.TryBuild(ring, 0.5f, 1, Flat, _ => true, out _), Is.False);
            Assert.That(BurstRingGeometry.TryBuild(ring, 0.5f, 32, Flat, _ => true, out var arcs), Is.True);
            Assert.That(new BurstRingStore(12).TryReserve(ring, arcs, out _), Is.False);
        }

        private static BurstWaterSample Water(string id, double distance, double weight, double amount, double capacity) =>
            new(id, distance, weight, amount, capacity);
        private static BurstRingSpec Ring() =>
            new("execution:ring", "test-matter", "bank", Vector3.zero, Vector3.up, 3, 0.4f, 1.6f, 1.5f, 30);
        private static (bool, Vector3, Vector3) Flat(Vector3 point) => (true, point, Vector3.up);

        private static MatterVolume CreateVolume(string name, float amount, EnvironmentalMaterialDefinition material,
            List<GameObject> cells)
        {
            var owner = new GameObject(name);
            cells.Add(owner);
            var view = new GameObject("surface");
            view.transform.SetParent(owner.transform);
            var volume = owner.AddComponent<MatterVolume>();
            volume.ConfigureRuntime(material, view.transform, false, null, 1, amount);
            return volume;
        }
    }
}
