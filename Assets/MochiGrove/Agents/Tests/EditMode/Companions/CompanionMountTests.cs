using MochiGrove.Agents.Runtime;
using MochiGrove.Agents.Runtime.Companions;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using NUnit.Framework;

namespace MochiGrove.Agents.Tests.EditMode.Companions
{
    public sealed class CompanionMountTests
    {
        private static readonly AgentId Scout = new("scout"), Player = new("player");
        private static readonly SubjectRef Horse = new(SubjectKind.Agent, "scout-horse", 1);
        private static readonly SubjectRef OtherHorse = new(SubjectKind.Agent, "player-horse", 1);

        [TestCase(StepSupport.Ready, StepSupport.Ready, true, true, CompanionTravelMode.RequestMount)]
        [TestCase(StepSupport.Blocked, StepSupport.Ready, true, true, CompanionTravelMode.Walk)]
        [TestCase(StepSupport.Unknown, StepSupport.Unknown, true, true, CompanionTravelMode.Wait)]
        [TestCase(StepSupport.Ready, StepSupport.Ready, false, true, CompanionTravelMode.Walk)]
        [TestCase(StepSupport.Ready, StepSupport.Ready, true, false, CompanionTravelMode.Walk)]
        public void MountChoiceRespectsSupportFearAndCargo(StepSupport mount, StepSupport walk,
            bool horseCanTravel, bool custody, CompanionTravelMode expected)
        {
            var world = new CompanionMountWorld();
            world.Seats.Add(Horse, (SeatPhase.OnFoot, default));
            world.Seats.Add(OtherHorse, (SeatPhase.Seated, Player));
            Assert.That(CompanionMountChoice.Evaluate(world, Horse, Scout, mount, walk, horseCanTravel, custody),
                Is.EqualTo(expected));
            Assert.That(world.Seats[OtherHorse].Rider, Is.EqualTo(Player));
        }

        [Test]
        public void SeatContestAndDismountUseCommittedHorseState()
        {
            var world = new CompanionMountWorld();
            world.Seats[Horse] = (SeatPhase.Mounting, Player);
            Assert.That(Read(world), Is.EqualTo(CompanionTravelMode.Walk));
            world.Seats[Horse] = (SeatPhase.Mounting, Scout);
            Assert.That(Read(world), Is.EqualTo(CompanionTravelMode.Wait));
            world.Seats[Horse] = (SeatPhase.Seated, Scout);
            Assert.That(Read(world), Is.EqualTo(CompanionTravelMode.Ride));
            Assert.That(Read(world, false), Is.EqualTo(CompanionTravelMode.RequestDismount));
            world.Seats[Horse] = (SeatPhase.Dismounting, Scout);
            Assert.That(Read(world, false), Is.EqualTo(CompanionTravelMode.Wait));
            world.Seats[Horse] = (SeatPhase.OnFoot, default);
            Assert.That(Read(world, false), Is.EqualTo(CompanionTravelMode.Walk));
        }

        [Test]
        public void MissingOrReplacedHorseIncarnationDoesNotPermitSeatAssumption()
        {
            var world = new CompanionMountWorld();
            world.Seats[new SubjectRef(SubjectKind.Agent, Horse.InstanceId, 2)] = (SeatPhase.Seated, Scout);
            Assert.That(Read(world), Is.EqualTo(CompanionTravelMode.Wait));
            world.Seats[Horse] = (SeatPhase.Seated, Scout);
            Assert.That(Read(world), Is.EqualTo(CompanionTravelMode.Ride));
        }

        private static CompanionTravelMode Read(CompanionMountWorld world, bool horseCanTravel = true) =>
            CompanionMountChoice.Evaluate(world, Horse, Scout, StepSupport.Ready, StepSupport.Ready, horseCanTravel, true);
    }
}
