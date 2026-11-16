using System;
using MochiGrove.Gameplay.Runtime.Timing;
using NUnit.Framework;

namespace MochiGrove.Gameplay.Tests.EditMode
{
    public sealed class TimeOverrideTests
    {
        [Test]
        public void CancellingSlowMotionCannotUnpauseTheMenu()
        {
            var engine = new MemoryTimeBackend();
            using (var time = new TimeOverrideService(engine))
            {
                var drawing = time.Acquire(0.25f);
                Assert.That(engine.Scale, Is.EqualTo(0.2f));
                var pause = time.Acquire(0);
                Assert.That(engine.FixedStep, Is.GreaterThan(0));
                drawing.Dispose();
                drawing.Dispose();
                Assert.That(engine.Scale, Is.Zero);
                Assert.That(time.ActiveLeaseCount, Is.EqualTo(1));
                pause.Dispose();
                Assert.That(engine.Scale, Is.EqualTo(0.8f));
                Assert.That(engine.FixedStep, Is.EqualTo(0.02f));
            }
        }

        [Test]
        public void ClosingMenuReturnsToTheStillOwnedDrawingLease()
        {
            var engine = new MemoryTimeBackend();
            using (var time = new TimeOverrideService(engine))
            {
                using (var drawing = time.Acquire(0.25f))
                {
                    var pause = time.Acquire(0);
                    pause.Dispose();
                    Assert.That(engine.Scale, Is.EqualTo(0.2f));
                    Assert.That(engine.FixedStep, Is.EqualTo(0.005f));
                }
                Assert.That(time.ActiveLeaseCount, Is.Zero);
            }
        }

        [Test]
        public void HostShutdownInvalidatesOutstandingTokensAndRestoresExactPriorValues()
        {
            var engine = new MemoryTimeBackend { Scale = 0.7f, FixedStep = 0.016f };
            var time = new TimeOverrideService(engine);
            var lease = time.Acquire(0.25f);
            time.Dispose(); lease.Dispose(); time.Dispose();
            Assert.That(engine.Scale, Is.EqualTo(0.7f));
            Assert.That(engine.FixedStep, Is.EqualTo(0.016f));
            Assert.That(time.ActiveLeaseCount, Is.Zero);
            Assert.Throws<ObjectDisposedException>(() => time.Acquire(0));
        }
    }
}
