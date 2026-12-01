using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.Gameplay.Runtime.Actions;
using MochiGrove.Gameplay.Runtime.Timing;
using MochiGrove.Gameplay.Runtime.Trajectory;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.Gameplay.Tests.EditMode
{
    public sealed class AbilityExecutorTests
    {
        private ActionCoordinator actions;
        private AbilityBudget budget;
        private SimulationClock clock;
        private TimeOverrideService time;
        private MemoryProjectileFactory factory;
        private AbilityExecutor executor;
        private static AbilityRequest Request() => new AbilityRequest(new ProjectileSettings("ice", 25, 20, 45, 21, 300, 18, 0.12f, 0.02f), 0.25f);

        [SetUp]
        public void SetUp()
        {
            actions = new ActionCoordinator(); budget = new AbilityBudget(100, 15, 60); clock = new SimulationClock();
            time = new TimeOverrideService(new MemoryTimeBackend()); factory = new MemoryProjectileFactory();
            executor = new AbilityExecutor(1, actions, budget, clock, time, factory);
        }

        [TearDown]
        public void TearDown() { executor?.Dispose(); time?.Dispose(); }

        [Test]
        public void CancelAndStaleHandlesNeverSpendManaOrUnlockANewerExecution()
        {
            executor.TryBegin(Request(), out var old);
            Assert.That(time.ActiveLeaseCount, Is.EqualTo(1));
            executor.Cancel(old);
            executor.TryBegin(Request(), out var next);
            Assert.That(executor.Commit(old, Path()), Is.EqualTo(AbilityFailure.StaleHandle));
            Assert.That(executor.Cancel(old), Is.EqualTo(AbilityFailure.StaleHandle));
            Assert.That(executor.IsCollectingInput, Is.True);
            Assert.That(budget.Mana, Is.EqualTo(100));
            executor.Cancel(next);
            Assert.That(time.ActiveLeaseCount, Is.Zero);
            Assert.That(actions.IsBusy, Is.False);
        }

        [Test]
        public void FailedReservationCannotConsumeResourcesOrStartCooldown()
        {
            executor.TryBegin(Request(), out var handle);
            factory.Failure = AbilityFailure.CapacityReached;
            Assert.That(executor.Commit(handle, Path()), Is.EqualTo(AbilityFailure.CapacityReached));
            Assert.That(budget.Mana, Is.EqualTo(100));
            Assert.That(budget.Check("ice", 20, 0), Is.EqualTo(AbilityFailure.None));
            executor.Cancel(handle);
            Assert.That(time.ActiveLeaseCount, Is.Zero);
        }

        [Test]
        public void SuccessfulCommitReleasesSlowMotionAndCooldownRemainsIndependentAfterRecovery()
        {
            executor.TryBegin(Request(), out var handle);
            Assert.That(executor.Commit(handle, Path()), Is.EqualTo(AbilityFailure.None));
            Assert.That(factory.LastReservation.Activated, Is.True);
            Assert.That(factory.LastReservation.Released, Is.False);
            Assert.That(budget.Mana, Is.EqualTo(80));
            Assert.That(time.ActiveLeaseCount, Is.Zero);
            clock.Accumulate(21.0 / 60);
            while (clock.TryStep()) executor.Step();
            Assert.That(actions.IsBusy, Is.False);
            Assert.That(budget.Check("ice", 20, clock.Tick), Is.EqualTo(AbilityFailure.Cooldown));
            Assert.That(actions.TryAcquire(ActionKind.Melee, out _), Is.True);
            Assert.That(executor.Commit(handle, Path()), Is.EqualTo(AbilityFailure.StaleHandle));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void UtilityReservationTransfersOnlyAfterPayment(bool cancel)
        {
            AbilityFailure Prepare(out TimeOverrideLease lease)
            {
                Assert.That(actions.IsBusy, Is.True);
                lease = time.Acquire(.5f);
                if (cancel) executor.CancelAll();
                return AbilityFailure.None;
            }
            var result = executor.TryExecuteUtility("utility", 11, 30, Prepare, out TimeOverrideLease effect);
            Assert.That(actions.IsBusy, Is.False);
            Assert.That(result, Is.EqualTo(cancel ? AbilityFailure.Cancelled : AbilityFailure.None));
            Assert.That(budget.Mana, Is.EqualTo(cancel ? 100 : 89));
            Assert.That(time.ActiveLeaseCount, Is.EqualTo(cancel ? 0 : 1));
            effect?.Dispose();
            Assert.That(time.ActiveLeaseCount, Is.Zero);
        }

        private static TrajectorySnapshot Path()
        {
            var builder = new TrajectoryProcessor();
            Assert.That(builder.Build(new[] { new Vector2(0.4f, 0.5f), new Vector2(0.6f, 0.5f) },
                new CameraSnapshot(Vector3.zero, Quaternion.identity, 60, 1), new Vector3(0, 0, 2), new Vector3(0, 0, 20),
                new TrajectorySettings(25, 40, 0.2f, 0.75f, 256, 256, 4, 24, 8)), Is.EqualTo(TrajectoryError.None));
            return builder.Freeze();
        }
    }
}
