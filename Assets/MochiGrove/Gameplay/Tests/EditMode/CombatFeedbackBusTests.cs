using System;
using MochiGrove.Gameplay.Runtime.Feedback;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace MochiGrove.Gameplay.Tests.EditMode
{
    public sealed class CombatFeedbackBusTests
    {
        [Test]
        public void Publish_DeliversCommittedPayloadOnlyToSubscribersOfThatBus()
        {
            var bus = new CombatFeedbackBus();
            var other = new CombatFeedbackBus();
            int calls = 0;
            CombatFeedbackEvent received = default;
            Action<CombatFeedbackEvent> record = feedback => { calls++; received = feedback; };
            bus.Received += record;
            other.Publish(new CombatFeedbackEvent(FeedbackKind.Use));
            Assert.That(calls, Is.Zero);

            var point = new Vector3(1, 2, 3);
            bus.Publish(new CombatFeedbackEvent(FeedbackKind.CastCommitted, point, elementId: "ice",
                delivery: FeedbackDelivery.Placed, radius: 2.5f));
            Assert.That(calls, Is.EqualTo(1));
            Assert.That(received.Kind, Is.EqualTo(FeedbackKind.CastCommitted));
            Assert.That(received.Point, Is.EqualTo(point));
            Assert.That(received.ElementId, Is.EqualTo("ice"));
            Assert.That(received.Delivery, Is.EqualTo(FeedbackDelivery.Placed));
            Assert.That(received.Radius, Is.EqualTo(2.5f));

            bus.Received -= record;
            bus.Publish(new CombatFeedbackEvent(FeedbackKind.Impact));
            Assert.That(calls, Is.EqualTo(1));
        }

        [Test]
        public void Publish_ContinuesWhenOnePresentationSubscriberFails()
        {
            var bus = new CombatFeedbackBus();
            bool reached = false;
            bus.Received += _ => throw new InvalidOperationException("test sink failed");
            bus.Received += _ => reached = true;
            LogAssert.Expect(LogType.Exception, "InvalidOperationException: test sink failed");

            bus.Publish(new CombatFeedbackEvent(FeedbackKind.DamageDealt, damage: 10));

            Assert.That(reached, Is.True);
        }
    }
}
