using System.Collections.Generic;
using System.Linq;
using MochiGrove.Agents.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.Agents.Tests.EditMode.Schedule
{
    public sealed class AgentRoutineFactsTests
    {
        [Test]
        public void MidnightKeepsTheRouteCursorAndCheckInUntilTheNextOccurrence()
        {
            using var fixture = new RoutineFixture();
            var route = fixture.Route(false, ("first", 0, Vector3.zero), ("second", 0, Vector3.zero));
            fixture.Bind(fixture.Define(("night", 22, 6, null, route, "node", 20)), "night");
            var opened = new List<RoutineCheckIn>();
            fixture.Routine.CheckInOpened += opened.Add;

            fixture.Step(1, 22, 1);
            fixture.Step(2, 0, 2);
            Assert.That(fixture.Activity().StartsOnWorldDay, Is.EqualTo(1));
            Assert.That(fixture.Activity().StartedTick, Is.EqualTo(1));
            Assert.That(fixture.World.Destinations[1], Is.EqualTo((RoutineTestWorld.Second, 2L)));
            Assert.That(opened.Count, Is.EqualTo(1));
            fixture.Step(3, 6, 2);
            Assert.That(fixture.Routine.TryGetActivity(RoutineFixture.Actor, out _), Is.False);

            fixture.Step(4, 22, 2);
            Assert.That(fixture.Activity().StartsOnWorldDay, Is.EqualTo(2));
            Assert.That(fixture.World.Destinations[2], Is.EqualTo((RoutineTestWorld.First, 4L)));
            Assert.That(opened.Count, Is.EqualTo(2));
            Assert.That(opened[1].CheckInId, Is.Not.EqualTo(opened[0].CheckInId));
        }

        [Test]
        public void ArrivalDoesNotAcknowledgeAndOnlyAReceiptForTheRightActorAndReceiverClosesIt()
        {
            using var fixture = new RoutineFixture();
            fixture.Bind(fixture.Define(("post", 0, 24, "first", null, "node", 4)), "post");
            var opened = new List<RoutineCheckIn>();
            var missed = new List<RoutineCheckIn>();
            fixture.Routine.CheckInOpened += opened.Add;
            fixture.Routine.CheckInMissed += missed.Add;
            fixture.Step(10);

            Assert.That(fixture.World.Destinations.Count, Is.EqualTo(1));
            var checkIn = opened.Single();
            Assert.That(checkIn.DueTick, Is.EqualTo(14));
            Assert.That(checkIn.MissedTick, Is.EqualTo(-1));
            var wrongObserver = new AgentId("other-observer");
            var wrongReceiver = new AgentId("other-receiver");
            Assert.That(fixture.Routine.AcknowledgeCheckIn(checkIn.CheckInId, Receipt(checkIn, 12, origin: wrongObserver)), Is.False);
            Assert.That(fixture.Routine.AcknowledgeCheckIn(checkIn.CheckInId, Receipt(checkIn, 12, recipient: wrongReceiver)), Is.False);
            Assert.That(fixture.Routine.AcknowledgeCheckIn("other-check-in", Receipt(checkIn, 12)), Is.False);
            Assert.That(fixture.Routine.AcknowledgeCheckIn(checkIn.CheckInId, Receipt(checkIn, 12, created: 9)), Is.False);
            Assert.That(fixture.Routine.AcknowledgeCheckIn(checkIn.CheckInId, Receipt(checkIn, 15)), Is.False);
            Assert.That(fixture.Routine.AcknowledgeCheckIn(checkIn.CheckInId, Receipt(checkIn, 14, expires: 14)), Is.False);

            var timely = Receipt(checkIn, 14);
            fixture.Step(14);
            Assert.That(missed, Is.Empty);
            Assert.That(fixture.Routine.AcknowledgeCheckIn(checkIn.CheckInId, timely), Is.True);
            Assert.That(fixture.Routine.AcknowledgeCheckIn(checkIn.CheckInId, timely), Is.False);
            fixture.Step(15);
            Assert.That(missed, Is.Empty);
        }

        [Test]
        public void AnInterruptedActorCanMissOnceWithoutArrivingOrSteppingAgain()
        {
            using var fixture = new RoutineFixture();
            fixture.Bind(fixture.Define(("post", 0, 24, "first", null, "node", 4)), "post");
            var opened = new List<RoutineCheckIn>();
            var missed = new List<RoutineCheckIn>();
            fixture.Routine.CheckInOpened += opened.Add;
            fixture.Routine.CheckInMissed += missed.Add;
            fixture.World.SitesReady = false;

            Assert.That(fixture.Routine.TryInterrupt(RoutineFixture.Actor, "reaction"), Is.True);
            fixture.Step(1);
            var checkIn = opened.Single();
            Assert.That(fixture.World.Destinations, Is.Empty);
            fixture.Service.ResolveOverdueCheckIns(5);
            Assert.That(missed, Is.Empty);
            fixture.Service.ResolveOverdueCheckIns(100);
            fixture.Service.ResolveOverdueCheckIns(101);

            var fact = missed.Single();
            Assert.That(fact.CheckInId, Is.EqualTo(checkIn.CheckInId));
            Assert.That(fact.MissedTick, Is.EqualTo(6));
            Assert.That(fact.AssignedArea, Is.EqualTo(RoutineFixture.AssignedArea));
            Assert.That(fact.UnitId, Is.EqualTo("unit"));
            Assert.That(fact.NodeId, Is.EqualTo("node"));
            Assert.That(fixture.Routine.AcknowledgeCheckIn(checkIn.CheckInId, Receipt(checkIn, 5, created: 1)), Is.False);
            Assert.That(checkIn.MissedTick, Is.EqualTo(-1));
        }

        [Test]
        public void AJumpExposesMissesInDeadlineOrderWithStableIdTies()
        {
            using var fixture = new RoutineFixture();
            var definition = fixture.Define(("post", 0, 24, "first", null, "node", 4));
            var opened = new List<RoutineCheckIn>();
            var missed = new List<RoutineCheckIn>();
            fixture.Routine.CheckInOpened += opened.Add;
            fixture.Routine.CheckInMissed += missed.Add;
            foreach (var actor in new[] { "b", "a", "c" })
            {
                var id = new AgentId(actor);
                fixture.Bind(definition, "post", id);
                fixture.Routine.Step(id, new RoutineTime(actor == "c" ? 2 : 1, 1, 12));
            }

            fixture.Service.ResolveOverdueCheckIns(100);
            Assert.That(missed.Select(fact => fact.CheckInId), Is.EqualTo(new[]
            {
                opened[1].CheckInId, opened[0].CheckInId, opened[2].CheckInId
            }));
            Assert.That(missed.Select(fact => fact.MissedTick), Is.EqualTo(new long[] { 6, 6, 7 }));
        }

        [Test]
        public void LearningKeepsTheFirstSourcePerLearnerSubjectAndBlock()
        {
            using var fixture = new RoutineFixture();
            fixture.Bind(fixture.Define(("patrol", 0, 12, "first", null, null, 0),
                ("post", 12, 24, "second", null, null, 0)));
            var learned = new List<LearnedRoutine>();
            fixture.Routine.RoutineLearned += learned.Add;
            var learner = new AgentId("learner");
            var source = new AgentId("source");
            var first = new LearnedRoutine(learner, RoutineFixture.Actor, "routine", "patrol", source, 7);

            Assert.That(fixture.Routine.RecordLearning(first), Is.True);
            Assert.That(fixture.Routine.RecordLearning(first), Is.False);
            Assert.That(fixture.Routine.RecordLearning(new LearnedRoutine(learner, RoutineFixture.Actor, "routine",
                "patrol", learner, 8)), Is.False);
            Assert.That(fixture.Routine.RecordLearning(new LearnedRoutine(learner, RoutineFixture.Actor, "routine",
                "missing", source, 8)), Is.False);
            Assert.That(fixture.Routine.RecordLearning(new LearnedRoutine(learner, RoutineFixture.Actor, "routine",
                "post", default, 8)), Is.False);
            Assert.That(fixture.Routine.RecordLearning(new LearnedRoutine(learner, RoutineFixture.Actor, "routine",
                "post", source, 8)), Is.True);
            Assert.That(fixture.Routine.RecordLearning(new LearnedRoutine(new AgentId("other"), RoutineFixture.Actor,
                "routine", "patrol", source, 8)), Is.True);

            Assert.That(learned.Count, Is.EqualTo(3));
            Assert.That(learned[0].Source, Is.EqualTo(source));
            Assert.That(learned[0].LearnedTick, Is.EqualTo(7));
        }

        [Test]
        public void BindingRejectsOverlappingNightHoursAndMissingCheckInBindings()
        {
            using var fixture = new RoutineFixture();
            var overlap = fixture.Define(("night", 22, 6, "first", null, null, 0),
                ("early", 5, 8, "second", null, null, 0));
            var missing = fixture.Define(("post", 0, 24, "first", null, "node", 4));

            Assert.That(fixture.Service.TryBind(RoutineFixture.Actor, overlap, out var overlapError), Is.False);
            Assert.That(overlapError, Does.Contain("overlap"));
            Assert.That(fixture.Service.TryBind(RoutineFixture.Actor, missing, out var bindingError), Is.False);
            Assert.That(bindingError, Does.Contain("receiver"));

            fixture.Bind(missing, "post");
            fixture.Step(1);
            Assert.That(fixture.Activity().BlockId, Is.EqualTo("post"));
        }

        private static ReportReceipt Receipt(in RoutineCheckIn checkIn, long received, AgentId? origin = null,
            AgentId? recipient = null, long created = 10, long expires = 20)
        {
            var observer = origin ?? checkIn.Actor;
            var report = new AgentReport("report", observer, null, null, checkIn.CheckInId, created, expires);
            var delivery = new ReportDelivery("delivery", report, "channel", observer, recipient ?? RoutineFixture.Receiver,
                created, null);
            return new ReportReceipt(delivery, received);
        }
    }
}
