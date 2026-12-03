using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using MochiGrove.Agents.Runtime.MountTravel;
using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.Agents.Tests.EditMode.MountTravel
{
    public sealed class MountTravelTests
    {
        private static readonly SubjectRef Horse = MountTestWorld.Agent("horse.test");
        private static readonly SubjectRef Rider = MountTestWorld.Agent("rider.test");
        private static readonly SubjectRef Other = MountTestWorld.Agent("other.test");
        private static readonly SubjectRef PackHorse = MountTestWorld.Agent("horse.pack.test");

        [Test]
        public void ApproachReservesSeatWithoutOccupancyAndTransfersRootAfterTheClimb()
        {
            var system = Create(out var world, true);
            world.LeftBlocked = true;
            var facts = new List<SeatChanged>();
            system.SeatCommitted += facts.Add;
            var mount = new ActionExecutionId(Rider, 1);
            Assert.That(system.TryOrder(mount, Horse, 1, RideOrder.Mount, null), Is.True);
            Assert.That(system.TryOrder(new ActionExecutionId(Other, 1), Horse, 1, RideOrder.Mount, null), Is.False);
            Assert.That(system.TryOrder(new ActionExecutionId(Rider, 2), PackHorse, 1, RideOrder.Mount, null), Is.False);
            Step(system, Horse, 1, 3);
            system.TryRead(Horse, out var first);
            Assert.That(first.phase, Is.EqualTo(SeatPhase.Approaching));
            Assert.That(first.rider.IsValid, Is.False);
            Assert.That(facts, Is.Empty);
            Assert.That(world.MountedOn, Is.Empty);
            Step(system, Horse, 4, 8);
            Assert.That(facts.Count, Is.EqualTo(1));
            Assert.That(facts[0].Tick, Is.EqualTo(8L));
            Assert.That(world.MountedOn[Rider], Is.EqualTo(Horse));
            Assert.That(world.LargestPairDelta, Is.LessThanOrEqualTo(.25001f));

            world.RightBlocked = true;
            Assert.That(system.TryOrder(new ActionExecutionId(Rider, 3), Horse, 9, RideOrder.Dismount, null), Is.False);
            Assert.That(world.MountedOn[Rider], Is.EqualTo(Horse));
            world.RightBlocked = false;
            Assert.That(system.TryOrder(new ActionExecutionId(Rider, 4), Horse, 9, RideOrder.Dismount, null), Is.True);
            Step(system, Horse, 9, 12);
            Assert.That(facts[1].Occupied, Is.False);
            Assert.That(facts[1].Rider.Value, Is.EqualTo(Rider.InstanceId));
            Assert.That(facts[1].Revision, Is.EqualTo(2L));
            Assert.That(world.MountedOn, Is.Empty);
        }

        [Test]
        public void InterruptBeforeCommitReleasesLeaseAndAfterCommitKeepsTheSeat()
        {
            var system = Create(out var world);
            var first = new ActionExecutionId(Rider, 1);
            system.TryOrder(first, Horse, 1, RideOrder.Mount, null);
            system.Step(Horse, 1);
            Assert.That(system.Interrupt(first), Is.True);
            Assert.That(world.Positions[Rider].Position.x, Is.EqualTo(.25f));
            Assert.That(world.MountedOn, Is.Empty);

            var second = new ActionExecutionId(Rider, 2);
            Assert.That(system.TryOrder(second, Horse, 2, RideOrder.Mount, null), Is.True);
            Step(system, Horse, 2, 8);
            Assert.That(system.Interrupt(second), Is.False);
            Assert.That(world.MountedOn[Rider], Is.EqualTo(Horse));
        }

        [Test]
        public void ManualSteerCancelsAutoAndMovesImmediatelyWhileZeroSteerKeepsAuto()
        {
            var system = Mounted(out var world);
            Assert.That(system.TryOrder(new ActionExecutionId(Rider, 2), Horse, 9, RideOrder.StartWaypoint,
                MountTestWorld.Point(10)), Is.True);
            system.Steer(Rider, Vector2.zero, null, 9);
            system.Step(Horse, 9);
            system.TryRead(Horse, out var before);
            Assert.That(before.autoTravel, Is.True);
            var from = world.Positions[Horse].Position;

            system.Steer(Rider, Vector2.up, "walk.test", 10);
            system.Step(Horse, 10);
            system.TryRead(Horse, out var after);
            Assert.That(after.autoTravel, Is.False);
            Assert.That(world.Positions[Horse].Position.x, Is.EqualTo(from.x));
            Assert.That(world.Positions[Horse].Position.z, Is.GreaterThan(from.z));
        }

        [Test]
        public void RiderManaAndCooldownRemainIndependentOfWaypointTravel()
        {
            var system = Mounted(out var world);
            var riderBudget = new AbilityBudget(20, 0, 0);
            Assert.That(system.TryOrder(new ActionExecutionId(Rider, 2), Horse, 9, RideOrder.StartWaypoint,
                MountTestWorld.Point(10)), Is.True);

            system.Step(Horse, 9);
            Assert.That(riderBudget.TryCommit("cast.fixture", 5, 20, 9), Is.EqualTo(AbilityFailure.None));
            Assert.That(riderBudget.TryCommit("cast.fixture", 5, 20, 9), Is.EqualTo(AbilityFailure.Cooldown));
            Assert.That(riderBudget.Mana, Is.EqualTo(15f));
            system.Step(Horse, 10);
            system.TryRead(Horse, out var state);
            Assert.That(state.autoTravel, Is.True);
            Assert.That(world.Positions[Horse].Position.x, Is.GreaterThan(0f));
        }

        [Test]
        public void WaypointChangesRequireAnExplicitNewOrderAndArrivalStopsTravel()
        {
            var system = Mounted(out var world);
            var at = world.Positions[Horse];
            Assert.That(system.TryOrder(new ActionExecutionId(Rider, 2), Horse, 9, RideOrder.StartWaypoint,
                MountTestWorld.Point(10)), Is.True);
            system.InvalidateWaypoint(Horse);
            system.Step(Horse, 9);
            Assert.That(world.StepCommits, Is.Zero);

            var stopped = new List<MountTravelStop>();
            system.TravelStopped += (_, reason, _) => stopped.Add(reason);
            Assert.That(system.TryOrder(new ActionExecutionId(Rider, 3), Horse, 10, RideOrder.StartWaypoint, at), Is.True);
            system.Step(Horse, 10);
            Assert.That(stopped, Is.EqualTo(new[] { MountTravelStop.Arrived }));
            Assert.That(world.StepCommits, Is.Zero);
        }

        [Test]
        public void UnknownRouteTimesOutAndCrackedGroundCancelsMovementAtTheOriginalPoint()
        {
            var system = Mounted(out var world);
            Assert.That(system.TryOrder(new ActionExecutionId(Rider, 2), Horse, 9, RideOrder.StartWaypoint,
                MountTestWorld.Point(10)), Is.True);
            world.Route = StepSupport.Unknown;
            Step(system, Horse, 9, 12);
            system.TryRead(Horse, out var stopped);
            Assert.That(stopped.autoTravel, Is.False);
            Assert.That(stopped.stamina01, Is.EqualTo(1f));
            Assert.That(world.StreamRequests, Is.GreaterThan(0));
            var before = world.Positions[Horse];

            Assert.That(system.TryOrder(new ActionExecutionId(Rider, 3), Horse, 13, RideOrder.StartWaypoint,
                MountTestWorld.Point(5)), Is.True);
            world.Route = StepSupport.Ready;
            world.RevisionChanged = true;
            system.Step(Horse, 13);
            Assert.That(world.StepCommits, Is.Zero);
            world.Standing = StepSupport.Blocked;
            system.Step(Horse, 14);
            Assert.That(world.SupportLost, Is.EqualTo(1));
            Assert.That(world.Positions[Horse].Position, Is.EqualTo(before.Position));
            system.TryRead(Horse, out var cracked);
            Assert.That(cracked.autoTravel, Is.False);
        }

        [Test]
        public void HeavyIndependentCargoAndLegInjuryLowerGaitAndDistance()
        {
            var system = Create(out var world, true);
            Assert.That(system.TryOrder(new ActionExecutionId(Rider, 1), Horse, 1, RideOrder.Mount, null), Is.True);
            Assert.That(system.TryOrder(new ActionExecutionId(Other, 1), PackHorse, 1, RideOrder.Mount, null), Is.True);
            Step(system, Horse, 1, 8);
            Step(system, PackHorse, 1, 8);
            system.Steer(Rider, Vector2.up, "trot.test", 9);
            system.Step(Horse, 9);
            float normal = world.Positions[Horse].Position.z;
            world.Cargo[PackHorse] = 50;
            world.LegMultiplier = .5f;
            system.Steer(Other, Vector2.up, "trot.test", 9);
            system.Step(PackHorse, 9);
            system.TryRead(PackHorse, out var result);
            Assert.That(result.gaitId, Is.EqualTo("walk.test"));
            Assert.That(result.rider.Value, Is.EqualTo(Other.InstanceId));
            Assert.That(world.LastLoad, Is.EqualTo(410f));
            Assert.That(world.Positions[PackHorse].Position.z, Is.LessThan(normal));
            Assert.That(result.stamina01, Is.EqualTo(1f));
        }

        [Test]
        public void AudibleAlarmStopsAutoAndTheUnriddenHorseFleesThenReturnsToRoutine()
        {
            var system = Create(out var world, true);
            Assert.That(system.TryOrder(new ActionExecutionId(Rider, 1), Horse, 1, RideOrder.Mount, null), Is.True);
            Step(system, Horse, 1, 8);
            Step(system, PackHorse, 1, 8);
            system.TryOrder(new ActionExecutionId(Rider, 2), Horse, 9, RideOrder.StartWaypoint, MountTestWorld.Point(10));
            world.RoutineAvailable = true;
            foreach (var horse in new[] { Horse, PackHorse })
            {
                var startled = new AgentEvidence("alarm", AgentEvidenceKind.IndirectClue, "large-step",
                    new AgentId(horse.InstanceId), default, MountTestWorld.Point(-10), 2, StimulusChannel.Hearing,
                    .8f, 9, 11);
                Assert.That(system.ObserveAlarm(horse, horse, startled, 9), Is.True);
            }
            system.Step(Horse, 9);
            system.TryRead(Horse, out var state);
            Assert.That(state.autoTravel, Is.False);
            system.Step(PackHorse, 9);
            Assert.That(world.Positions[PackHorse].Position.x, Is.GreaterThan(0));
            Step(system, PackHorse, 10, 12);
            Assert.That(world.Positions[PackHorse].Position.z, Is.Zero);
            system.Step(PackHorse, 13);
            Assert.That(world.Positions[PackHorse].Position.z, Is.GreaterThan(0));
        }

        [Test]
        public void DownedHorseRetainsPendingPlacementAndCargoIdentityUntilSafeReleaseAfterLoad()
        {
            var system = Mounted(out var world);
            var death = new ActionExecutionId(Other, 40);
            var collapse = MountTestWorld.Point(3);
            Assert.That(system.RemoveIncapacitated(Horse, Horse, death, collapse, 8), Is.True);
            var snapshot = system.Capture();
            Assert.That(snapshot.States[0].PendingRelease, Is.EqualTo(death));
            Assert.That(snapshot.States[0].CargoContainerId, Is.EqualTo("cargo.one"));
            system = MountTravelSystem.Restore(world, world, world, _ => Definition(), snapshot);
            var facts = new List<SeatChanged>();
            system.SeatCommitted += facts.Add;
            world.ReleaseReady = true;
            Step(system, Horse, 9, 10);
            Assert.That(facts.Count, Is.EqualTo(1));
            Assert.That(facts[0].Rider.Value, Is.EqualTo(Rider.InstanceId));
            Assert.That(facts[0].Occupied, Is.False);
            Assert.That(world.Positions[Rider].Position, Is.EqualTo(collapse.Position));
            Assert.That(system.Capture().States[0].CargoContainerId, Is.EqualTo("cargo.one"));
        }

        private static MountTravelSystem Mounted(out MountTestWorld world)
        {
            var system = Create(out world);
            Assert.That(system.TryOrder(new ActionExecutionId(Rider, 1), Horse, 1, RideOrder.Mount, null), Is.True);
            Step(system, Horse, 1, 8);
            return system;
        }

        private static MountTravelSystem Create(out MountTestWorld world, bool two = false)
        {
            world = new MountTestWorld();
            foreach (var agent in new[] { Horse, Rider, Other, PackHorse }) world.Positions.Add(agent, MountTestWorld.Point());
            var first = State(Horse, "cargo.one");
            var states = two ? new[] { first, State(PackHorse, "cargo.two") } : new[] { first };
            return new MountTravelSystem(world, world, world, _ => Definition(), states);
        }

        private static MountState State(SubjectRef horse, string cargo) => new()
        {
            Horse = horse, DefinitionId = "mount.test", CargoContainerId = cargo,
            Stamina = 1, CalmSince = -1, BlockedSince = -1, LastAlarmTick = -1
        };

        // TODO(author) Fixture tuning. Import measured traversal limits before enabling the playable profile.
        private static MountDefinition Definition() => new("mount.test", "seat.test", new[]
        {
            new MountGait("walk.test", 1.6f, 0, 0, 160),
            new MountGait("trot.test", 3.2f, .05f, .5f, 100)
        }, .025f, .7f, .4f, 2, .05f, .2f, 15, .05f, 40, .1f, .1f, 45, 3, "walk.test");

        private static void Step(MountTravelSystem travel, SubjectRef horse, int start, int end)
        {
            for (int tick = start; tick <= end; tick++) travel.Step(horse, tick);
        }
    }
}
