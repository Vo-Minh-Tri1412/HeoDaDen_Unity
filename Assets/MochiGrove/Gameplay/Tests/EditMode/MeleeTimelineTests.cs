using MochiGrove.Gameplay.Runtime.Actions;
using NUnit.Framework;

namespace MochiGrove.Gameplay.Tests.EditMode
{
    public sealed class MeleeTimelineTests
    {
        [Test]
        public void ActionStaysLockedThroughTheFullExitBlend()
        {
            var actions = new ActionCoordinator();
            var melee = new MeleeExecution(actions);
            Assert.That(melee.TryBegin(new MeleeSettings(12, 24, 48, 6, 10, 1.7f, 0.45f)), Is.True);
            int activeTicks = 0;
            for (int i = 1; i <= 54; ++i)
            {
                melee.Step();
                if (melee.HitWindowOpen) ++activeTicks;
                Assert.That(actions.IsBusy, Is.EqualTo(i < 54), "tick " + i);
            }
            Assert.That(activeTicks, Is.EqualTo(12));
            Assert.That(melee.IsRunning, Is.False);
        }

        [Test]
        public void RejectedSecondStartDoesNotLoseTheCurrentActionToken()
        {
            var actions = new ActionCoordinator();
            var melee = new MeleeExecution(actions);
            var settings = new MeleeSettings(12, 24, 48, 6, 10, 1.7f, 0.45f);
            melee.TryBegin(settings);
            Assert.That(melee.TryBegin(settings), Is.False);
            Assert.That(melee.IsRunning, Is.True);
            melee.Cancel();
            Assert.That(actions.IsBusy, Is.False);
            Assert.That(melee.HitWindowOpen, Is.False);
        }

        [Test]
        public void CancelDuringActiveWindowImmediatelyClosesDamage()
        {
            var actions = new ActionCoordinator();
            var melee = new MeleeExecution(actions);
            melee.TryBegin(new MeleeSettings(12, 24, 48, 6, 10, 1.7f, 0.45f));
            for (int i = 0; i < 12; ++i) melee.Step();
            Assert.That(melee.HitWindowOpen, Is.True);
            melee.Cancel();
            for (int i = 0; i < 60; ++i) melee.Step();
            Assert.That(melee.HitWindowOpen, Is.False);
            Assert.That(actions.IsBusy, Is.False);
        }
    }
}
