using MochiGrove.Gameplay.Runtime.Damage;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.Gameplay.Tests.EditMode
{
    public sealed class HitResolverTests
    {
        [Test]
        public void MultipleColliderContactsOnlyDamageOneReceiverOncePerExecution()
        {
            var receiver = new CountingDamageReceiver();
            var resolver = new HitResolver();
            resolver.Begin(1, 1);
            var request = new HitRequest(1, 1, "melee", 10, Vector3.zero, Vector3.forward);
            for (int i = 0; i < 12; ++i) resolver.TryApply(receiver, request);
            Assert.That(receiver.Hits, Is.EqualTo(1));
            Assert.That(receiver.Health, Is.EqualTo(90));
            resolver.Begin(1, 2);
            Assert.That(resolver.TryApply(receiver, request), Is.False);
            Assert.That(resolver.TryApply(receiver, new HitRequest(1, 2, "melee", 10, Vector3.zero, Vector3.forward)), Is.True);
            resolver.Cancel();
            Assert.That(resolver.TryApply(receiver, request), Is.False);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ReceiverCallbackCannotPublishAnOldHitAfterCancellationOrReplacement(bool replace)
        {
            var target = new GameObject("ReentrantDamageFixture");
            try
            {
                var receiver = target.AddComponent<HealthReceiver>();
                receiver.ResetToFull();
                var resolver = new HitResolver();
                int notifications = 0, damageCallbacks = 0;
                resolver.Accepted += (request, result) => ++notifications;
                receiver.Damaged += (request, result) =>
                {
                    if (++damageCallbacks != 1) return;
                    resolver.Cancel();
                    if (replace) resolver.Begin(1, 2);
                };
                resolver.Begin(1, 1);
                Assert.That(resolver.TryApply(receiver, new HitRequest(1, 1, "melee", 10, Vector3.zero, Vector3.forward)), Is.False);
                Assert.That(receiver.CurrentHealth, Is.EqualTo(90), "Cancellation does not undo accepted health changes.");
                Assert.That(notifications, Is.Zero, "The ended execution cannot notify a later scope.");
                if (!replace) resolver.Begin(1, 2);
                Assert.That(resolver.TryApply(receiver, new HitRequest(1, 2, "melee", 10, Vector3.zero, Vector3.forward)), Is.True);
                Assert.That(notifications, Is.EqualTo(1));
            }
            finally { Object.DestroyImmediate(target); }
        }

        [Test]
        public void AnEvadedContactDoesNotHitTheSameReceiverLaterInTheSameAttack()
        {
            var receiver = new CountingDamageReceiver { Evading = true };
            var resolver = new HitResolver();
            resolver.Begin(3, 1);
            var contact = new HitRequest(3, 1, "swing", 10, Vector3.zero, Vector3.forward);
            Assert.That(resolver.TryApply(receiver, contact), Is.False);
            receiver.Evading = false;
            Assert.That(resolver.TryApply(receiver, contact), Is.False);
            Assert.That(receiver.Health, Is.EqualTo(100));
            resolver.Begin(3, 2);
            Assert.That(resolver.TryApply(receiver, new HitRequest(3, 2, "swing", 10, Vector3.zero, Vector3.forward)), Is.True);
            Assert.That(receiver.Health, Is.EqualTo(90));
        }
    }
}
