using System;
using System.Collections.Generic;
using System.Linq;
using MochiGrove.Gameplay.Runtime.Actions;
using MochiGrove.Gameplay.Runtime.Food;
using NUnit.Framework;
using static MochiGrove.Gameplay.Tests.EditMode.Food.FoodFixture;

namespace MochiGrove.Gameplay.Tests.EditMode.Food
{
    public sealed class MealAndOfferTests
    {
        [TestCase(18, 1, false, FoodStage.Raw)]
        [TestCase(110, 30, false, FoodStage.Burnt)]
        [TestCase(55, 150, true, FoodStage.Spoiled)]
        [TestCase(75, 150, false, FoodStage.Cooked)]
        public void HumanRejectsUnsafeMealsWithoutConsumingTheEntry(double celsius, int ticks, bool quickSpoil,
            FoodStage stage)
        {
            var f = new FoodFixture(age: quickSpoil ? Constant(60) : null);
            Guid entry = f.Harvest();
            f.World.Move(entry, Player, celsius, 1);
            f.Advance(ticks);
            Assert.That(f.Read(f.World.Ledger[entry].Portion).Stage, Is.EqualTo(stage));
            Assert.That(f.Food.Start(f.Use(entry)), Is.EqualTo(FoodResult.Ineligible));
            Assert.That(f.World.Ledger, Has.Count.EqualTo(1));
            Assert.That(f.World.Satiety, Is.EqualTo(90));
        }

        [Test]
        public void EatRechecksTemperatureAndTheExactEntryAtCommit()
        {
            var f = new FoodFixture();
            Guid entry = f.Harvest();
            Guid portion = f.World.Ledger[entry].Portion;
            f.World.Move(entry, Player, 55, 1);
            f.Advance(150);
            var first = f.Use(entry);
            Assert.That(f.Food.Start(first), Is.EqualTo(FoodResult.Accepted));
            f.World.Samples[PortionTarget(portion)] = new FoodTemperature(70, false, 1);
            f.Advance(2);
            Assert.That(f.Result(first), Is.EqualTo(FoodResult.Ineligible));
            f.World.Move(entry, Player, 40, 1);
            f.Advance(1);

            var second = f.Use(entry, number: 2);
            f.Food.Start(second);
            f.World.Ledger.Remove(entry);
            f.Advance(1);
            Assert.That(f.Result(second), Is.EqualTo(FoodResult.Stale));
            Assert.That(f.World.Satiety, Is.EqualTo(90));
            Assert.That(f.Facts.All(x => x.Verb != FoodVerb.Eat), Is.True);
        }

        [Test]
        public void TabbyMayAcceptWithoutGivingUpHerActionAndReceivesTheExactPortion()
        {
            var f = new FoodFixture();
            Guid entry = f.Harvest();
            Guid portion = f.World.Ledger[entry].Portion;
            f.World.Move(entry, Player, 55, 1);
            f.Advance(150);
            var offer = f.Use(entry, FoodVerb.Offer);
            Assert.That(f.Actors[Tabby].TryAcquire(ActionKind.Melee, out var tabbyAction), Is.True);
            Assert.That(f.Food.Start(offer), Is.EqualTo(FoodResult.Pending));
            f.Advance(1);
            Assert.That(f.World.Ledger[entry].Holder, Is.EqualTo(Player));

            bool notifiedAfterTransfer = false;
            f.Food.Committed += fact =>
            {
                notifiedAfterTransfer = f.World.Ledger[entry].Holder.Equals(Tabby) &&
                    f.Food.TryReceipt(fact.Key, out var committed) && committed.FoodInstanceId == portion;
            };
            f.World.Offer = FoodResult.Accepted;
            f.Advance(1);
            Assert.That(notifiedAfterTransfer, Is.True);
            Assert.That(f.Actors[Tabby].Owns(tabbyAction), Is.True);
            Assert.That(f.World.Ledger[entry].Portion, Is.EqualTo(portion));
            Assert.That(f.World.Satiety, Is.EqualTo(90));
            var fact = f.Facts.Last();
            Assert.That(fact.Recipient, Is.EqualTo(Tabby));
            f.Reload();
            Assert.That(f.World.Ledger[entry].Holder, Is.EqualTo(Tabby));
            Assert.That(f.Food.Start(offer), Is.EqualTo(FoodResult.AlreadyCommitted));
            Assert.That(f.Facts.Count(x => x.Verb == FoodVerb.Offer), Is.EqualTo(1));
            Assert.That(f.Food.Start(f.Use(entry, number: 2, actor: Tabby)), Is.EqualTo(FoodResult.Accepted));
            f.Advance(2);
            Assert.That(f.Facts.Last().Actor, Is.EqualTo(Tabby));
        }

        [Test]
        public void BusyGiverCannotOpenAnOffer()
        {
            var f = new FoodFixture();
            Guid entry = f.Harvest();
            f.World.Move(entry, Player, 55, 1);
            f.Advance(150);
            Assert.That(f.Actors[Player].TryAcquire(ActionKind.Melee, out var current), Is.True);
            Assert.That(f.Food.Start(f.Use(entry, FoodVerb.Offer)), Is.EqualTo(FoodResult.Busy));
            Assert.That(f.Actors[Player].Owns(current), Is.True);
            Assert.That(f.World.Ledger[entry].Holder, Is.EqualTo(Player));
        }

        [TestCase("refusal", FoodResult.Refused)]
        [TestCase("expired", FoodResult.Refused)]
        [TestCase("full", FoodResult.NoSpace)]
        [TestCase("out-of-reach", FoodResult.OutOfReach)]
        [TestCase("reload", FoodResult.Interrupted)]
        public void UnfinishedOfferKeepsThePortionWithTheGiver(string reason, FoodResult expected)
        {
            var f = new FoodFixture();
            Guid entry = f.Harvest();
            f.World.Move(entry, Player, 55, 1);
            f.Advance(150);
            var offer = f.Use(entry, FoodVerb.Offer);
            Assert.That(f.Food.Start(offer), Is.EqualTo(FoodResult.Pending));
            if (reason == "full")
            {
                f.World.Offer = FoodResult.Accepted;
                f.World.RecipientFull = true;
            }
            if (reason == "out-of-reach") f.World.Access = FoodResult.OutOfReach;
            if (reason == "refusal") f.World.Offer = FoodResult.Refused;
            if (reason == "reload") f.Reload();
            f.Advance(5);
            Assert.That(f.Result(offer), Is.EqualTo(expected));
            Assert.That(f.World.Ledger[entry].Holder, Is.EqualTo(Player));
            Assert.That(f.Actors[Player].IsBusy, Is.False);
            Assert.That(f.Facts.All(x => x.Verb != FoodVerb.Offer), Is.True);
        }

        [Test]
        public void SameExecutionCannotBeReplayedWithAnotherPayload()
        {
            var f = new FoodFixture();
            f.Food.RegisterDeath(f.Death());
            var cut = f.Cut();
            f.Food.Start(cut);
            f.Advance(3);
            Assert.That(f.Food.Start(cut), Is.EqualTo(FoodResult.AlreadyCommitted));
            var changed = new FoodRequest(cut.Execution, cut.Verb, cut.Target, null, Guid.Empty, Guid.Empty, cut.Tick);
            Assert.That(f.Food.Start(changed), Is.EqualTo(FoodResult.Conflict));
            Assert.That(f.World.Transactions, Has.Count.EqualTo(1));
        }

        [Test]
        public void RestoreRejectsOrphanedYieldAndMissingDefinitions()
        {
            var f = new FoodFixture();
            f.Harvest();
            var saved = f.Food.Capture();
            var body = saved.Carcasses.Single();
            var orphaned = new CarcassSave(body.Source, body.Freshness, body.Tick, new[] { 0 }, null);
            var invalid = new FoodSave(saved.Version, saved.Attempt, saved.Tick, saved.Portions,
                new[] { orphaned }, saved.Actions);
            Assert.Throws<ArgumentException>(() => FoodActions.Restore(invalid, f.Definitions, f.Gate(), f.World));

            var portion = saved.Portions.Single();
            var missing = new FoodPortionSave(portion.InstanceId, "fixture-missing-definition", portion.Origin,
                portion.Freshness, portion.CookDose, portion.BurnDose, portion.Tick, portion.Revision);
            var incompatible = new FoodSave(saved.Version, saved.Attempt, saved.Tick, new[] { missing },
                saved.Carcasses, saved.Actions);
            Assert.Throws<KeyNotFoundException>(() => FoodActions.Restore(incompatible, f.Definitions, f.Gate(), f.World));
        }
    }
}
