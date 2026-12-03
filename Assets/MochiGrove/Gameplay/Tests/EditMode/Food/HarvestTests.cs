using System;
using System.Linq;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.Gameplay.Runtime.Food;
using NUnit.Framework;
using static MochiGrove.Gameplay.Tests.EditMode.Food.FoodFixture;

namespace MochiGrove.Gameplay.Tests.EditMode.Food
{
    public sealed class HarvestTests
    {
        [Test]
        public void OnlyAnAuthoritativeDeathOpensYieldOnce()
        {
            var f = new FoodFixture();
            var death = f.Death();
            f.World.Death = FoodResult.Ineligible;
            Assert.That(f.Food.RegisterDeath(death), Is.EqualTo(FoodResult.Ineligible));
            Assert.That(f.Food.Start(f.Cut()), Is.EqualTo(FoodResult.Unknown));

            f.World.Death = FoodResult.Accepted;
            Assert.That(f.Food.RegisterDeath(death), Is.EqualTo(FoodResult.Accepted));
            Assert.That(f.Food.RegisterDeath(death), Is.EqualTo(FoodResult.AlreadyCommitted));
            Assert.That(f.Food.RegisterDeath(f.Death(1)), Is.EqualTo(FoodResult.Conflict));
            var reusedKey = f.Death(body: new SubjectRef(SubjectKind.Body, "other-body", 0));
            Assert.That(f.Food.RegisterDeath(reusedKey), Is.EqualTo(FoodResult.Conflict));
            Assert.That(f.World.Ledger, Is.Empty);
        }

        [Test]
        public void DispositionCancelsYieldAndASeparateGenerationCanDie()
        {
            var f = new FoodFixture();
            f.Food.RegisterDeath(f.Death());
            var cut = f.Cut();
            f.Food.Start(cut);
            f.Advance(2);
            Assert.That(f.Food.DestroyCarcass(Body, WorldKey(1), 3), Is.EqualTo(FoodResult.Accepted));
            Assert.That(f.Food.DestroyCarcass(Body, WorldKey(1), 3), Is.EqualTo(FoodResult.AlreadyCommitted));
            Assert.That(f.Food.DestroyCarcass(Body, WorldKey(1), 2), Is.EqualTo(FoodResult.Conflict));
            f.Advance(1);
            Assert.That(f.Result(cut), Is.EqualTo(FoodResult.Interrupted));
            Assert.That(f.Food.Start(f.Cut(1)), Is.EqualTo(FoodResult.Stale));
            var newBody = new SubjectRef(Body.Kind, Body.InstanceId, 1);
            Assert.That(f.Food.RegisterDeath(f.Death(2, newBody)), Is.EqualTo(FoodResult.Accepted));
            Assert.That(f.Food.Start(f.Cut(2, body: newBody)), Is.EqualTo(FoodResult.Accepted));
            f.Advance(3);
            Assert.That(f.Facts.Single().Target, Is.EqualTo(newBody));
        }

        [TestCase(FoodResult.MissingTool)]
        [TestCase(FoodResult.Ineligible)]
        [TestCase(FoodResult.OutOfReach)]
        public void CutNeedsUsableToolCapabilityAndContact(FoodResult denied)
        {
            var f = new FoodFixture();
            f.Food.RegisterDeath(f.Death());
            Assert.That(f.Food.Start(f.Cut(tool: Guid.Empty)), Is.EqualTo(FoodResult.MissingTool));
            f.World.Access = denied;
            Assert.That(f.Food.Start(f.Cut()), Is.EqualTo(denied));
            Assert.That(f.Actors[Player].IsBusy, Is.False);
            Assert.That(f.Traces.Any(x => x.Kind == FoodTraceKind.CutSound), Is.False);
        }

        [TestCase("cancel")]
        [TestCase("hit")]
        [TestCase("tool-change")]
        public void InterruptedCutLeavesRowOnTheBody(string interruption)
        {
            var f = new FoodFixture();
            f.Food.RegisterDeath(f.Death());
            var cut = f.Cut();
            f.Food.Start(cut);
            f.Advance(2);
            if (interruption == "cancel") f.Food.Cancel(cut.Execution, 3);
            if (interruption == "hit") f.Actors[Player].CancelAll();
            if (interruption == "tool-change") f.World.AccessRevision++;
            f.Advance(1);
            Assert.That(f.Result(cut), Is.EqualTo(FoodResult.Interrupted));
            Assert.That(f.World.Ledger, Is.Empty);
            Assert.That(f.Actors[Player].IsBusy, Is.False);
            Assert.That(f.Food.Start(f.Cut(1)), Is.EqualTo(FoodResult.Accepted));
            f.Advance(3);
            Assert.That(f.World.Ledger, Has.Count.EqualTo(1));
        }

        [Test]
        public void FullBagFallsBackToPileAndFailedBatchPreservesTheRow()
        {
            var f = new FoodFixture(portionsPerRow: 2);
            f.Food.RegisterDeath(f.Death());
            f.World.BagFull = f.World.PileFull = true;
            var failed = f.Cut();
            f.Food.Start(failed);
            f.Advance(3);
            Assert.That(f.Result(failed), Is.EqualTo(FoodResult.NoSpace));
            Assert.That(f.World.Ledger, Is.Empty);
            Assert.That(f.Facts, Is.Empty);
            Assert.That(f.Traces.Any(x => x.Kind == FoodTraceKind.Blood), Is.False);

            f.World.PileFull = false;
            f.Food.Start(f.Cut(1));
            f.Advance(3);
            Assert.That(f.World.Ledger.Values.Select(x => x.Portion).Distinct().Count(), Is.EqualTo(2));
            Assert.That(f.World.Ledger.Values.All(x => !x.Holder.HasValue), Is.True);
            Assert.That(f.Food.Start(f.Cut(2)), Is.EqualTo(FoodResult.Ineligible));
        }

        [Test]
        public void OutputStartsWithBodyFreshnessAndTemperatureFromTheCommitTick()
        {
            var f = new FoodFixture(carcassAge: Constant(3));
            f.Food.RegisterDeath(f.Death());
            f.Food.Start(f.Cut());
            f.Advance(2);
            f.World.Samples[Body] = new FoodTemperature(33, false, 5);
            f.Advance(1);
            var portion = f.Read(f.World.Ledger.Values.Single().Portion);
            Assert.That(portion.Freshness01, Is.EqualTo(0.85).Within(1e-12));
            Assert.That(portion.Celsius, Is.EqualTo(33));
            Assert.That(portion.CookDose01, Is.Zero);
        }

        [Test]
        public void AnimalNeedsContactAndClaimsTheSameYieldAsCutting()
        {
            var f = new FoodFixture();
            f.Food.RegisterDeath(f.Death());
            f.World.Access = FoodResult.OutOfReach;
            Assert.That(f.Food.Start(f.Feed()), Is.EqualTo(FoodResult.OutOfReach));
            f.World.Access = FoodResult.Accepted;
            var cut = f.Cut();
            var feed = f.Feed();
            f.Food.Start(cut);
            f.Food.Start(feed);
            f.Advance(3);
            Assert.That(f.Facts.Single().Verb, Is.EqualTo(FoodVerb.FeedOnCarcass));
            Assert.That(f.Result(cut), Is.EqualTo(FoodResult.Stale));
            Assert.That(f.World.Ledger, Is.Empty);
            Assert.That(f.World.Transactions.Single().Meal.Satiety, Is.EqualTo(0.4f));
        }

        [Test]
        public void RejectedEffectPublishesNothingAndLeavesYieldAvailable()
        {
            var f = new FoodFixture();
            f.Food.RegisterDeath(f.Death());
            var request = f.Cut();
            f.Food.Start(request);
            f.World.CommitResult = FoodResult.Conflict;
            f.Advance(3);
            Assert.That(f.Facts, Is.Empty);
            Assert.That(f.World.Ledger, Is.Empty);
            Assert.That(f.Food.Start(request), Is.EqualTo(FoodResult.Conflict));
            f.World.CommitResult = FoodResult.Accepted;
            f.Food.Start(f.Cut(1));
            f.Advance(3);
            Assert.That(f.Facts, Has.Count.EqualTo(1));
        }

        [Test]
        public void WriterExceptionClosesTheSessionToFurtherWritesAndCapture()
        {
            var f = new FoodFixture();
            f.Food.RegisterDeath(f.Death());
            f.Food.Start(f.Cut());
            f.World.ThrowDuringCommit = true;
            Assert.Throws<InvalidOperationException>(() => f.Advance(3));
            Assert.That(f.World.Ledger, Is.Empty);
            Assert.That(f.Facts, Is.Empty);
            Assert.Throws<InvalidOperationException>(() => f.Food.Capture());
            Assert.Throws<InvalidOperationException>(() => f.Food.Start(f.Cut(1)));
        }
    }
}
