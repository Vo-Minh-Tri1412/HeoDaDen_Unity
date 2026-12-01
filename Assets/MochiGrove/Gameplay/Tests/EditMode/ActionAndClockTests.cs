using System;
using MochiGrove.Gameplay.Runtime.Actions;
using MochiGrove.Gameplay.Runtime.Timing;
using NUnit.Framework;

namespace MochiGrove.Gameplay.Tests.EditMode
{
    public sealed class ActionAndClockTests
    {
        [Test]
        public void TokenFromAnotherActorCannotReleaseAnAction()
        {
            var first = new ActionCoordinator();
            var second = new ActionCoordinator();
            first.TryAcquire(ActionKind.Melee, out var foreign);
            second.TryAcquire(ActionKind.Melee, out var own);
            Assert.That(second.Release(foreign), Is.False);
            Assert.That(second.Owns(own), Is.True);
        }

        [Test]
        public void CancelledExecutionCannotReleaseTheNextActionsSlot()
        {
            var actions = new ActionCoordinator();
            Assert.That(actions.TryAcquire(ActionKind.Ability, out var old), Is.True);
            Assert.That(actions.TryAcquire(ActionKind.Melee, out _), Is.False);
            actions.CancelAll();
            Assert.That(actions.TryAcquire(ActionKind.Melee, out var next), Is.True);
            Assert.That(actions.Release(old), Is.False);
            Assert.That(actions.Owns(next), Is.True);
            Assert.That(actions.Release(next), Is.True);
            Assert.That(actions.IsBusy, Is.False);
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(144)]
        public void FramePartitionDoesNotChangeTheNumberOfSimulationTicks(int frames)
        {
            var clock = new SimulationClock();
            for (int i = 0; i < frames; ++i)
            {
                clock.Accumulate(1.0 / frames);
                while (clock.TryStep()) { }
            }
            Assert.That(clock.Tick, Is.EqualTo(60));
            Assert.That(clock.Seconds, Is.EqualTo(1).Within(1e-9));
        }

        [Test]
        public void ALongRenderFrameRetainsEverySimulationStep()
        {
            var clock = new SimulationClock();
            clock.Accumulate(0.9);
            int count = 0;
            while (clock.TryStep()) ++count;
            Assert.That(count, Is.EqualTo(54));
            Assert.That(clock.TryStep(), Is.False);
            Assert.Throws<ArgumentOutOfRangeException>(() => clock.Accumulate(double.NaN));
        }

        [Test]
        public void TwoTimedActionsUseTheSameSlotAndExposeTheirOwnWindows()
        {
            var owner = new ActionCoordinator();
            var strike = new TimedAction(owner, ActionKind.Melee);
            var dodge = new TimedAction(owner, ActionKind.Dodge);
            var strikeTiming = new ActionTiming(3, 4, 6, 2);
            var dodgeTiming = new ActionTiming(1, 4, 5, 2);
            Assert.That(strike.TryBegin(strikeTiming), Is.True);
            Assert.That(strike.Phase, Is.EqualTo(ActionPhase.Windup));
            Assert.That(dodge.TryBegin(dodgeTiming), Is.False);
            for (int i = 0; i < 3; ++i) strike.Step();
            Assert.That(strike.Phase, Is.EqualTo(ActionPhase.Active));
            strike.Step();
            Assert.That(strike.Phase, Is.EqualTo(ActionPhase.Recovery));
            long oldId = strike.ExecutionId;
            strike.Cancel();
            Assert.That(dodge.TryBegin(dodgeTiming), Is.True);
            strike.Cancel();
            Assert.That(dodge.ExecutionId, Is.GreaterThan(oldId));
            dodge.Step();
            Assert.That(dodge.Phase, Is.EqualTo(ActionPhase.Active));
            for (int i = 0; i < 3; ++i) dodge.Step();
            Assert.That(dodge.Phase, Is.EqualTo(ActionPhase.Recovery));
            for (int i = 0; i < 3; ++i) dodge.Step();
            Assert.That(owner.IsBusy, Is.False);
        }
    }
}
