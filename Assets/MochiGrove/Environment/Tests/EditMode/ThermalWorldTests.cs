using System;
using MochiGrove.Environment.Runtime;
using NUnit.Framework;

namespace MochiGrove.Environment.Tests.EditMode
{
    public sealed class ThermalWorldTests
    {
        private static readonly EnvironmentRegion Region = new EnvironmentRegion(4, 3);
        private static readonly EnvironmentKey A = EnvironmentKey.Surface(0, 0), B = EnvironmentKey.Surface(1, 0);
        private static ThermalWorld World(int sources = 4, int stored = 32, int active = 32)
        { var world = new ThermalWorld(new ThermalSimulationSettings(sources, stored, active)); world.AttachRegion(Region); return world; }
        private static ThermalMixture Material(double capacity = 1000) => new ThermalMixture(new ThermalMaterial("test", 1, capacity, 1));
        private static SourceIdentity Source(int value) => new SourceIdentity(new Guid(value, 0, 0, new byte[8]), 1);
        [Test]
        public void EqualAndOppositeSimultaneousSourcesDoNotTriggerAnIntermediateReaction()
        {
            using (var world = World())
            {
                world.Register(A, Region, Material(), 1, 20); int notifications = 0; world.Changed += _ => ++notifications;
                world.TryOpenSource(Source(2), out var heat); world.TryOpenSource(Source(1), out var cold);
                Assert.That(world.Deposit(heat, A, 10000, 1), Is.EqualTo(ThermalFailure.None));
                Assert.That(world.Deposit(cold, A, -10000, 1), Is.EqualTo(ThermalFailure.None));
                heat.Dispose(); cold.Dispose(); world.Step(1);
                Assert.That(world.TryRead(A, out var state), Is.True); Assert.That(state.TemperatureCelsius, Is.EqualTo(20));
                Assert.That(notifications, Is.Zero); Assert.That(world.ActiveSourceCount, Is.Zero);
            }
        }
        [Test]
        public void ContactExchangeConservesEnergyAndMatchesIndependentSingleStepFlux()
        {
            using (var world = World())
            {
                world.Register(A, Region, Material(10000), 1, 30); world.Register(B, Region, Material(10000), 1, 10);
                world.SetContact(A, B, 100); world.Step(6);
                world.TryRead(A, out var hot); world.TryRead(B, out var cold);
                double referenceJoules = 100 * (30 - 10) * 0.1;
                Assert.That(hot.EnergyJoules, Is.EqualTo(300000 - referenceJoules).Within(1e-8));
                Assert.That(cold.EnergyJoules, Is.EqualTo(100000 + referenceJoules).Within(1e-8));
                Assert.That(hot.EnergyJoules + cold.EnergyJoules, Is.EqualTo(400000).Within(1e-8));
                world.Step(600); world.TryRead(A, out hot); world.TryRead(B, out cold);
                Assert.That(hot.TemperatureCelsius, Is.GreaterThanOrEqualTo(cold.TemperatureCelsius));
                Assert.That(hot.EnergyJoules + cold.EnergyJoules, Is.EqualTo(400000).Within(1e-7));
            }
        }
        [Test]
        public void SuspendedRegionKeepsStateWithoutElapsedTimeCatchup()
        {
            using (var world = World())
            {
                world.Register(A, Region, Material(), 1, 20); world.TryOpenSource(Source(1), out var source);
                world.Deposit(source, A, -1000, 1); world.DetachRegion(Region); world.TryRead(A, out var before);
                Assert.That(world.Deposit(source, A, -1000, 2), Is.EqualTo(ThermalFailure.Suspended));
                world.Step(6000); world.AttachRegion(Region); world.TryRead(A, out var restored);
                Assert.That(restored.EnergyJoules, Is.EqualTo(before.EnergyJoules));
                Assert.That(world.Deposit(source, A, -1000, 2), Is.EqualTo(ThermalFailure.DuplicateCommand));
            }
        }
        [Test]
        public void SourceCloseAndWorldResetInvalidateOldCommandsButPreserveAlreadyTransferredHeat()
        {
            using (var world = World())
            {
                world.Register(A, Region, Material(), 1, 20); world.TryOpenSource(Source(1), out var source);
                world.Deposit(source, A, -1000, 1); source.Dispose(); source.Dispose(); world.Flush();
                Assert.That(world.Deposit(source, A, -1000, 2), Is.EqualTo(ThermalFailure.StaleLease));
                world.TryRead(A, out var cold); Assert.That(cold.TemperatureCelsius, Is.EqualTo(19));
                world.ResetWorld(); world.TryRead(A, out var restored); Assert.That(restored.TemperatureCelsius, Is.EqualTo(20));
                Assert.That(world.ActiveSourceCount, Is.Zero);
            }
        }
        [Test]
        public void SameSourceTraceProducesIdenticalStateDespiteFramePartition()
        {
            using (var first = World()) using (var second = World())
            {
                foreach (var world in new[] { first, second })
                {
                    world.Register(A, Region, Material(), 1, 20); world.Register(B, Region, Material(), 1, 0); world.SetContact(A, B, 10);
                    world.TryOpenSource(Source(1), out var source); world.Deposit(source, A, 1000, 1);
                }
                for (int i = 1; i <= 60; ++i) first.Step(i);
                second.Step(60); first.TryRead(A, out var a); second.TryRead(A, out var b);
                Assert.That(a.EnergyJoules, Is.EqualTo(b.EnergyJoules));
            }
        }
        [Test]
        public void UnstableContactRejectsBeforeChangingPendingEnergy()
        {
            using (var world = World())
            {
                world.Register(A, Region, Material(1), 1, 30); world.Register(B, Region, Material(1), 1, 10); world.SetContact(A, B, 100000);
                world.TryOpenSource(Source(1), out var source); world.Deposit(source, A, 100, 1);
                Assert.Throws<InvalidOperationException>(() => world.Step(6));
                world.TryRead(A, out var unchanged); Assert.That(unchanged.EnergyJoules, Is.EqualTo(30));
                world.SetContact(A, B, 0); world.Flush(); world.TryRead(A, out var retained); Assert.That(retained.EnergyJoules, Is.EqualTo(130));
            }
        }
        [Test]
        public void CachedMaterialMismatchAndDuplicateIdentityCannotSilentlyRepairState()
        {
            using (var world = World())
            {
                world.Register(A, Region, Material(), 1, 20);
                Assert.Throws<InvalidOperationException>(() => world.Register(A, Region, Material(2000), 1, 20));
                world.TryOpenSource(Source(1), out _);
                Assert.That(world.TryOpenSource(Source(1), out _), Is.EqualTo(ThermalFailure.DuplicateCommand));
            }
        }
        [Test]
        public void CapacityFailureDoesNotEvictChangedMatterOrTombstones()
        {
            using (var world = World(1, 1, 1))
            {
                world.Register(A, Region, Material(), 1, 20); world.TryOpenSource(Source(1), out _);
                Assert.That(world.TryOpenSource(Source(2), out _), Is.EqualTo(ThermalFailure.Capacity));
                Assert.That(world.Register(B, Region, Material(), 1, 0), Is.EqualTo(ThermalFailure.Capacity));
                world.DestroyBody(A);
                Assert.That(world.Register(A, Region, Material(), 1, 20), Is.EqualTo(ThermalFailure.Destroyed));
            }
        }
        [Test]
        public void ResetInsideCommittedNotificationCannotPublishOldGenerationAfterward()
        {
            using (var world = World())
            {
                world.Register(A, Region, Material(), 1, 20); world.Register(B, Region, Material(), 1, 20);
                world.TryOpenSource(Source(1), out var source); world.Deposit(source, A, 100, 1); world.Deposit(source, B, 100, 2);
                int callbacks = 0; world.Changed += _ => { ++callbacks; world.ResetWorld(); };
                world.Flush(); Assert.That(callbacks, Is.EqualTo(1)); Assert.That(world.ActiveSourceCount, Is.Zero);
            }
        }
        [Test]
        public void BatchTransientRemovalKeepsUnchangedMatterAndClosesAcceptedEnergyOnce()
        {
            using (var world = World(4, 1024, 1024))
            {
                world.Register(A, Region, Material(), 1, 20);
                world.TryOpenSource(Source(1), out var source); world.Deposit(source, A, 100, 1);
                for (int i = 0; i < 512; ++i)
                { var key = EnvironmentKey.Body(new Guid(i + 1, 0, 0, new byte[8])); world.Register(key, Region, Material(), 1, 20); world.SetContact(A, key, 0.01); }
                for (int i = 0; i < 512; ++i) world.RemoveTransient(EnvironmentKey.Body(new Guid(i + 1, 0, 0, new byte[8])));
                Assert.That(world.NodeCount, Is.EqualTo(1)); world.TryRead(A, out var state);
                Assert.That(state.EnergyJoules, Is.EqualTo(20100)); Assert.That(world.AcceptedExternalJoules, Is.EqualTo(100));
            }
        }
        [Test]
        public void DisplacedAirDoesNotRemainAsHiddenThermalMassInsideASolid()
        {
            using (var world = World())
            {
                var key = EnvironmentKey.Air(0, 0, 0);
                world.Register(key, Region, Material(), 2, 20);
                world.ResizeAir(key, 1, 20); world.TryRead(key, out var half);
                Assert.That(half.Volume, Is.EqualTo(1)); Assert.That(half.EnergyJoules, Is.EqualTo(20000));
                world.ResizeAir(key, 0, 20); world.TryRead(key, out var empty);
                Assert.That(empty.Active, Is.False); Assert.That(empty.EnergyJoules, Is.Zero);
                world.ResizeAir(key, 2, 10); world.TryRead(key, out var filled);
                Assert.That(filled.Active, Is.True); Assert.That(filled.TemperatureCelsius, Is.EqualTo(10));
                Assert.That(world.AirBoundaryJoules, Is.EqualTo(-20000));
                world.ResetWorld(); world.TryRead(key, out var restored); Assert.That(restored.TemperatureCelsius, Is.EqualTo(20));
            }
        }
        [Test]
        public void AbandonedEmptyReservationsImmediatelyReturnTheirCapacity()
        {
            using (var world = World(1))
                for (int i = 1; i <= 20; ++i)
                { Assert.That(world.TryOpenSource(Source(i), out var lease), Is.EqualTo(ThermalFailure.None)); lease.Dispose(); Assert.That(world.ActiveSourceCount, Is.Zero); }
        }
    }
}
