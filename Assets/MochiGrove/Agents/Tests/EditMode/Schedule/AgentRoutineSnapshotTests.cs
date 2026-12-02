using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.Agents.Tests.EditMode.Schedule
{
    public sealed class AgentRoutineSnapshotTests
    {
        [Test]
        public void RestoresDwellPendingCheckInAndLearningWithoutReemittingTheirEvents()
        {
            using var original = new RoutineFixture();
            using var restored = new RoutineFixture();
            var route = original.Route(false, ("first", 5, Vector3.forward), ("second", 0, Vector3.back));
            var definition = original.Define(("patrol", 0, 24, null, route, "node", 4));
            original.Bind(definition, "patrol");
            restored.Bind(definition, "patrol");
            var learner = new AgentId("learner");
            var learning = new LearnedRoutine(learner, RoutineFixture.Actor, "routine", "patrol", learner, 11);
            original.Step(10);
            Assert.That(original.Routine.RecordLearning(learning), Is.True);
            original.Step(12);
            var snapshot = original.Service.CaptureSnapshot();
            var opened = new List<RoutineCheckIn>();
            var missed = new List<RoutineCheckIn>();
            var learned = new List<LearnedRoutine>();
            restored.Routine.CheckInOpened += opened.Add;
            restored.Routine.CheckInMissed += missed.Add;
            restored.Routine.RoutineLearned += learned.Add;

            var incomplete = new RoutineSnapshot(snapshot.Version, snapshot.Progress,
                System.Array.Empty<RoutineCheckInRecord>(), snapshot.Knowledge);
            Assert.That(restored.Service.TryRestore(incomplete), Is.False);
            Assert.That(restored.Routine.TryGetActivity(RoutineFixture.Actor, out _), Is.False);
            Assert.That(restored.Service.TryRestore(snapshot), Is.True);
            Assert.That(restored.Activity(), Is.EqualTo(original.Activity()));
            Assert.That(restored.Routine.RecordLearning(learning), Is.False);
            restored.Step(14);
            Assert.That(missed, Is.Empty);
            Assert.That(restored.World.Destinations, Is.Empty);
            restored.Step(15);

            Assert.That(restored.World.Destinations, Is.EqualTo(new[] { (RoutineTestWorld.Second, 15L) }));
            Assert.That(opened, Is.Empty);
            Assert.That(learned, Is.Empty);
            Assert.That(missed.Count, Is.EqualTo(1));
            Assert.That(missed[0].CheckInId, Is.EqualTo(snapshot.CheckIns[0].CheckIn.CheckInId));
            Assert.That(missed[0].MissedTick, Is.EqualTo(15));
        }

        [Test]
        public void RestoresAcknowledgedCheckInsAndRejectsRepeatedDeliveryAcrossOccurrences()
        {
            using var original = new RoutineFixture();
            using var restored = new RoutineFixture();
            var definition = original.Define(("post", 0, 24, "first", null, "node", 3));
            original.Bind(definition, "post");
            restored.Bind(definition, "post");
            var opened = new List<RoutineCheckIn>();
            var missed = new List<RoutineCheckIn>();
            original.Routine.CheckInOpened += opened.Add;
            original.Step(1);
            var first = Receipt(opened[0], 1, "delivery.1");
            Assert.That(original.Routine.AcknowledgeCheckIn(opened[0].CheckInId, first), Is.True);

            Assert.That(restored.Service.TryRestore(original.Service.CaptureSnapshot()), Is.True);
            restored.Routine.CheckInOpened += opened.Add;
            restored.Routine.CheckInMissed += missed.Add;
            Assert.That(restored.Routine.AcknowledgeCheckIn(opened[0].CheckInId, first), Is.False);
            restored.Step(10, day: 2);
            Assert.That(opened.Count, Is.EqualTo(2));
            var next = opened[1];
            Assert.That(restored.Routine.AcknowledgeCheckIn(next.CheckInId, Receipt(next, 10, "delivery.1")), Is.False);
            Assert.That(restored.Routine.AcknowledgeCheckIn(next.CheckInId, Receipt(next, 10, "delivery.2")), Is.True);
            restored.Step(16, day: 2);

            Assert.That(missed, Is.Empty);
        }

        private static ReportReceipt Receipt(in RoutineCheckIn checkIn, long tick, string deliveryId)
        {
            var report = new AgentReport("report." + deliveryId, checkIn.Actor, null, null, checkIn.CheckInId,
                tick, checkIn.DueTick + 1);
            var delivery = new ReportDelivery(deliveryId, report, "channel", checkIn.Actor, RoutineFixture.Receiver,
                tick, null);
            return new ReportReceipt(delivery, tick);
        }
    }
}
