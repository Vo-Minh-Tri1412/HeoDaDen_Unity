using MochiGrove.Agents.Runtime;
using MochiGrove.Agents.Runtime.EggCondition;
using MochiGrove.Agents.Runtime.TitanBehaviour;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.Agents.Tests.EditMode.EggCondition
{
    public sealed class EggCustodyTests
    {
        private static readonly System.Guid Egg = EggTestWorld.Egg;

        [TestCase(true)]
        [TestCase(false)]
        public void ContestedSameTickHasOneWinnerAndRetryReturnsOriginalRevision(bool rollFirst)
        {
            var world = new EggTestWorld();
            var condition = world.Open();
            var custody = new EggCustodyAdapter(world, condition);
            var point = new AgentWorldPoint("snow", Vector3.forward);
            var first = rollFirst ? EggMove.Roll : EggMove.PickUp;
            var second = rollFirst ? EggMove.PickUp : EggMove.Roll;
            string a = rollFirst ? null : "satchel";
            string b = rollFirst ? "satchel" : null;
            var key = EggTestWorld.Key(1);

            Assert.That(custody.TryMove(key, 1, Egg, 0, first, a, point, out long revision), Is.True);
            Assert.That(custody.TryMove(EggTestWorld.Key(2), 1, Egg, 0, second, b, point, out _), Is.False);
            custody = new EggCustodyAdapter(world, condition, custody.Capture());
            Assert.That(custody.TryMove(key, 1, Egg, 0, first, a, point, out long retry), Is.True);
            Assert.That(retry, Is.EqualTo(revision));
            Assert.That(custody.TryMove(key, 1, Egg, 0, second, b, point, out _), Is.False);
            Assert.That(world.Moves, Is.EqualTo(1));
        }

        [TestCase("full", EggMove.Transfer)]
        [TestCase("closed", EggMove.PickUp)]
        [TestCase("socket", EggMove.PickUp)]
        [TestCase("guard", EggMove.Transfer)]
        [TestCase("unsafe", EggMove.Roll)]
        [TestCase("flee", EggMove.Roll)]
        public void FailedAdmissionLeavesTheEntryWhereItWas(string blocker, EggMove move)
        {
            var world = new EggTestWorld
            {
                Full = blocker == "full", Closed = blocker == "closed", SocketBusy = blocker == "socket",
                Guarded = blocker == "guard", Unsafe = blocker == "unsafe", Fleeing = blocker == "flee"
            };
            var condition = world.Open();
            var custody = new EggCustodyAdapter(world, condition);
            Assert.That(custody.TryMove(EggTestWorld.Key(1), 1, Egg, 0, move,
                move == EggMove.Roll ? null : "socket", world.Position, out _), Is.False);
            Assert.That(world.Revision, Is.Zero);
            Assert.That(world.Container, Is.EqualTo("ground"));
            condition.TryRead(Egg, out var state);
            Assert.That(state.loss, Is.EqualTo(EggLoss.None));
        }

        [TestCase("pockets", true)]
        [TestCase("mother.socket", true)]
        [TestCase("saddle", false)]
        [TestCase("ground-pack", false)]
        public void DeathDropsOnlyTheVerifiedCarriedEntryAndSurvivesRetry(string holder, bool drops)
        {
            var world = new EggTestWorld { Container = holder, Dead = true, VerifiedDrop = true };
            var condition = world.Open();
            var custody = new EggCustodyAdapter(world, condition);
            var death = EggTestWorld.Key(7);
            Assert.That(custody.TryDropOnDeath(death, 12, Egg, 0, world.Position, out _), Is.EqualTo(drops));
            custody = new EggCustodyAdapter(world, condition, custody.Capture());
            Assert.That(custody.TryDropOnDeath(death, 12, Egg, 0, world.Position, out _), Is.EqualTo(drops));
            Assert.That(world.Moves, Is.EqualTo(drops ? 1 : 0));
        }

        [Test]
        public void MotherPicksUpTheContactIdentifiedEggThenGuardsTheNestUntilRest()
        {
            var world = new EggTestWorld();
            var custody = new EggCustodyAdapter(world, world.Open());
            var pickup = EggTestWorld.Key(1);
            var deposit = EggTestWorld.Key(2);
            var nest = new AgentWorldPoint("snow", Vector3.right);
            var mother = new TitanEggCare(pickup.Execution.Driver, Egg, custody, "carry", "nest", nest, 6, 4, 3, default);

            Assert.That(mother.TryDeposit(deposit, 3, 0), Is.False);
            Assert.That(mother.TryPickUp(pickup, 3, System.Guid.Empty, 0, world.Position), Is.False);
            Assert.That(mother.TryPickUp(pickup, 3, Egg, 0, world.Position), Is.True);
            Assert.That(mother.TryDeposit(deposit, 4, 1), Is.True);
            Assert.That(mother.TryDeposit(deposit, 4, 1), Is.True);
            Assert.That(mother.IsGuarded(nest, true, false, 9), Is.True);
            Assert.That(mother.IsGuarded(nest, true, false, 10), Is.False);
            Assert.That(mother.IsGuarded(nest, true, true, 10), Is.True);
            Assert.That(mother.IsGuarded(nest, false, false, 9), Is.False);
            Assert.That(mother.IsGuarded(new AgentWorldPoint("elsewhere", nest.Position), true, false, 9), Is.False);
        }

        [Test]
        public void WildlifeOnlyRollsByCommittedContactAndLeavesTheEggAliveWhenFleeing()
        {
            var world = new EggTestWorld();
            var condition = world.Open();
            var custody = new EggCustodyAdapter(world, condition);
            var wildlife = new EggWildlifeWorld("roll.test", world, world, custody);
            var roll = new WildlifeActionRequest(new AgentId("animal"), 1, "roll", "roll.test", "contact", 2);

            world.Unsafe = true;
            Assert.That(wildlife.TryCommit(roll, out _), Is.False);
            world.Unsafe = false;
            Assert.That(wildlife.TryCommit(roll, out var location), Is.True);
            Assert.That(location.Position, Is.EqualTo(Vector3.forward));
            world.Fleeing = true;
            Assert.That(wildlife.TryCommit(new WildlifeActionRequest(roll.Actor, 2, "roll", "roll.test", "contact", 3),
                out _), Is.False);
            Assert.That(wildlife.TryCommit(new WildlifeActionRequest(roll.Actor, 3, "eat", "eat.test", "contact", 3),
                out _), Is.False);
            Assert.That(world.Moves, Is.EqualTo(1));
            condition.TryRead(Egg, out var state);
            Assert.That(state.loss, Is.EqualTo(EggLoss.None));
        }
    }
}
