using System.Linq;
using MochiGrove.Agents.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.Agents.Tests.EditMode.Schedule
{
    public sealed class AgentRoutineTraversalTests
    {
        [Test]
        public void SwitchesShiftsAtTheExactBoundaryAndClearsTheGap()
        {
            using var fixture = new RoutineFixture();
            fixture.Bind(fixture.Define(("early", 6, 12, "first", null, null, 0),
                ("late", 12, 18, "second", null, null, 0)));

            fixture.Step(0, 5.99f);
            Assert.That(fixture.Routine.TryGetActivity(RoutineFixture.Actor, out _), Is.False);
            fixture.Step(1, 6);
            Assert.That(fixture.Activity().ActivityId, Is.EqualTo("activity.early"));
            fixture.Step(2, 11.99f);
            Assert.That(fixture.Activity().StartedTick, Is.EqualTo(1));
            fixture.Step(3, 12);
            Assert.That(fixture.Activity().ActivityId, Is.EqualTo("activity.late"));
            Assert.That(fixture.Activity().StartedTick, Is.EqualTo(3));
            fixture.Step(4, 18);
            Assert.That(fixture.Routine.TryGetActivity(RoutineFixture.Actor, out _), Is.False);
            Assert.That(fixture.World.Destinations, Is.EqualTo(new[]
            {
                (RoutineTestWorld.First, 1L), (RoutineTestWorld.Second, 3L)
            }));
        }

        [Test]
        public void HoldsAndFacesAtTheWaypointThenFinishesInOrder()
        {
            using var fixture = new RoutineFixture();
            var route = fixture.Route(false, ("first", 3, Vector3.forward), ("second", 0, Vector3.back));
            fixture.Bind(fixture.Define(("patrol", 0, 24, null, route, null, 0)));

            fixture.Step(4);
            fixture.Step(6);
            Assert.That(fixture.World.Destinations.Count, Is.EqualTo(1));
            Assert.That(fixture.World.Facings, Is.EqualTo(new[] { Vector3.forward }));
            fixture.Step(7);
            fixture.Step(11);
            Assert.That(fixture.World.Destinations, Is.EqualTo(new[]
            {
                (RoutineTestWorld.First, 4L), (RoutineTestWorld.Second, 7L)
            }));
            Assert.That(fixture.World.Facings, Is.EqualTo(new[] { Vector3.forward, Vector3.back }));
            Assert.That(fixture.Activity().ActivityId, Is.EqualTo("activity.patrol"));
        }

        [Test]
        public void LoopsInOrderAndUsesOneArrivalReadingPerTick()
        {
            using var fixture = new RoutineFixture();
            var route = fixture.Route(true, ("first", 0, Vector3.zero), ("second", 0, Vector3.zero));
            fixture.Bind(fixture.Define(("patrol", 0, 24, null, route, null, 0)));

            fixture.Step(1);
            fixture.Step(1);
            fixture.Step(2);
            fixture.Step(3);
            Assert.That(fixture.World.Destinations, Is.EqualTo(new[]
            {
                (RoutineTestWorld.First, 1L), (RoutineTestWorld.Second, 2L), (RoutineTestWorld.First, 3L)
            }));
        }

        [Test]
        public void ResumesAStoppedDwellInTheSameShiftAfterReachingTheWaypointAgain()
        {
            using var fixture = new RoutineFixture();
            var route = fixture.Route(false, ("first", 5, Vector3.forward), ("second", 0, Vector3.zero));
            fixture.Bind(fixture.Define(("patrol", 0, 24, null, route, null, 0)));
            fixture.World.Reading = (_, tick) => tick == 9 ? RoutineTravelStatus.Moving : RoutineTravelStatus.Arrived;

            fixture.Step(1);
            fixture.Step(3);
            Assert.That(fixture.Routine.TryInterrupt(RoutineFixture.Actor, "reaction"), Is.True);
            Assert.That(fixture.Routine.TryResume(RoutineFixture.Actor, "other"), Is.False);
            fixture.Step(8);
            Assert.That(fixture.Activity().IsInterrupted, Is.True);
            Assert.That(fixture.World.Destinations.Count, Is.EqualTo(1));
            Assert.That(fixture.Routine.TryResume(RoutineFixture.Actor, "reaction"), Is.True);
            Assert.That(fixture.Activity().IsInterrupted, Is.True);

            fixture.Step(9);
            Assert.That(fixture.Activity().IsInterrupted, Is.False);
            fixture.Step(10);
            fixture.Step(12);
            fixture.Step(13);
            Assert.That(fixture.World.Destinations, Is.EqualTo(new[]
            {
                (RoutineTestWorld.First, 1L), (RoutineTestWorld.First, 9L), (RoutineTestWorld.First, 10L),
                (RoutineTestWorld.Second, 13L)
            }));
            Assert.That(fixture.World.Facings, Is.EqualTo(new[] { Vector3.forward, Vector3.forward }));
        }

        [Test]
        public void ResumingAfterTheShiftBoundaryStartsTheNewBlocksRoute()
        {
            using var fixture = new RoutineFixture();
            var route = fixture.Route(false, ("first", 0, Vector3.zero), ("second", 0, Vector3.zero));
            fixture.Bind(fixture.Define(("early", 0, 12, null, route, null, 0),
                ("late", 12, 24, null, route, null, 0)));

            fixture.Step(1, 11);
            Assert.That(fixture.Routine.TryInterrupt(RoutineFixture.Actor, "reaction"), Is.True);
            Assert.That(fixture.Routine.TryResume(RoutineFixture.Actor, "reaction"), Is.True);
            fixture.Step(2, 12);

            Assert.That(fixture.Activity().BlockId, Is.EqualTo("late"));
            Assert.That(fixture.Activity().IsInterrupted, Is.False);
            Assert.That(fixture.World.Destinations[1], Is.EqualTo((RoutineTestWorld.First, 2L)));
        }

        [Test]
        public void MissingSiteAndUnknownOrBlockedNavigationHoldTheSameWaypoint()
        {
            using var fixture = new RoutineFixture();
            var route = fixture.Route(false, ("first", 0, Vector3.forward), ("second", 0, Vector3.zero));
            fixture.Bind(fixture.Define(("patrol", 0, 24, null, route, null, 0)));
            fixture.World.SitesReady = false;
            fixture.World.Reading = (_, tick) => tick switch
            {
                2 => RoutineTravelStatus.Unknown,
                3 => RoutineTravelStatus.Blocked,
                _ => RoutineTravelStatus.Arrived
            };

            fixture.Step(1);
            Assert.That(fixture.World.Destinations, Is.Empty);
            fixture.World.SitesReady = true;
            fixture.Step(2);
            fixture.Step(3);
            Assert.That(fixture.World.Stops, Is.EqualTo(3));
            Assert.That(fixture.World.Facings, Is.Empty);
            fixture.Step(4);
            fixture.Step(5);

            Assert.That(fixture.World.Destinations, Is.EqualTo(new[]
            {
                (RoutineTestWorld.First, 2L), (RoutineTestWorld.First, 3L), (RoutineTestWorld.First, 4L),
                (RoutineTestWorld.Second, 5L)
            }));
        }

        [Test]
        public void JumpMatchesOrdinaryStepsWhenTheWorldSuppliesTheSameArrivals()
        {
            using var stepped = new RoutineFixture();
            using var jumped = new RoutineFixture();
            var route = stepped.Route(false, ("first", 4, Vector3.forward), ("second", 0, Vector3.back));
            var definition = stepped.Define(("patrol", 0, 24, null, route, null, 0));
            stepped.Bind(definition);
            jumped.Bind(definition);
            jumped.World.Reading = stepped.World.Reading = (destination, tick) =>
                destination.Position == RoutineTestWorld.First.Position
                    ? tick >= 10 ? RoutineTravelStatus.Arrived : RoutineTravelStatus.Unknown
                    : tick >= 20 ? RoutineTravelStatus.Arrived : RoutineTravelStatus.Moving;

            for (long tick = 1; tick <= 21; tick++) stepped.Step(tick);
            foreach (long tick in new long[] { 1, 9, 10, 16, 20, 21 }) jumped.Step(tick);

            Assert.That(jumped.World.Destinations.Where(reading => reading.Point.Position == Vector3.right)
                .Select(reading => reading.Tick), Is.EqualTo(new long[] { 16, 20 }));
            Assert.That(jumped.World.Facings, Is.EqualTo(stepped.World.Facings));
            Assert.That(jumped.Activity(), Is.EqualTo(stepped.Activity()));
            Assert.That(jumped.World.Destinations.Last(), Is.EqualTo(stepped.World.Destinations.Last()));
        }
    }
}
