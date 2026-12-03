using System;
using System.Linq;
using MochiGrove.Gameplay.Runtime.Food;
using NUnit.Framework;
using static MochiGrove.Gameplay.Tests.EditMode.Food.FoodFixture;

namespace MochiGrove.Gameplay.Tests.EditMode.Food
{
    public sealed class CookingTests
    {
        [Test]
        public void ButcherPlaceCookContinuePickUpAndEatKeepsTheSamePortion()
        {
            var f = new FoodFixture();
            Guid entry = f.Harvest();
            Guid portion = f.World.Ledger[entry].Portion;
            Assert.That(entry, Is.Not.EqualTo(portion));

            f.World.Move(entry, null, 55, 1);
            f.Advance(149);
            Assert.That(f.Read(portion).Stage, Is.EqualTo(FoodStage.Raw));
            double dose = f.Read(portion).CookDose01;
            f.Reload();
            Assert.That(f.Read(portion).CookDose01, Is.EqualTo(dose));
            Assert.That(f.World.Ledger[entry].Holder, Is.Null);
            f.World.Move(entry, Player, 55, 2); // Residual heat after picking it up.
            f.Advance(1);

            Assert.That(f.Read(portion).Stage, Is.EqualTo(FoodStage.Cooked));
            Assert.That(f.Read(portion).CookDose01, Is.EqualTo(1));
            Assert.That(f.Read(portion).InstanceId, Is.EqualTo(portion));
            var eat = f.Use(entry);
            Assert.That(f.Food.Start(eat), Is.EqualTo(FoodResult.Accepted));
            f.Advance(2);
            Assert.That(f.World.Ledger, Is.Empty);
            Assert.That(f.Food.TryRead(portion, f.Food.Tick, out _), Is.False);
            Assert.That(f.World.Satiety, Is.EqualTo(100));
            Assert.That(f.World.Warmth, Is.EqualTo(23));
            Assert.That(f.World.Health, Is.EqualTo(70));
            Assert.That(f.World.Rest, Is.EqualTo(42));

            var receipt = f.Facts.Last();
            f.Reload();
            Assert.That(f.Food.Start(eat), Is.EqualTo(FoodResult.AlreadyCommitted));
            Assert.That(f.Food.TryReceipt(receipt.Key, out var retried), Is.True);
            Assert.That(retried.FoodInstanceId, Is.EqualTo(portion));
            Assert.That(f.Facts.Count(x => x.Verb == FoodVerb.Eat), Is.EqualTo(1));
        }

        [Test]
        public void ColdHolderSlowsDecayAndAmbientOnlySamplesNeverCook()
        {
            var f = new FoodFixture();
            Guid entry = f.Harvest();
            Guid portion = f.World.Ledger[entry].Portion;
            f.World.Move(entry, null, -4, 1);
            f.Advance(60);
            Assert.That(f.Read(portion).Freshness01, Is.EqualTo(1 - 1.0 / 28800).Within(1e-12));
            f.World.Samples[PortionTarget(portion)] = new FoodTemperature(55, true, 2);
            f.Advance(60);
            Assert.That(f.Read(portion).Freshness01, Is.EqualTo(1 - 1.0 / 28800 - 1.0 / 7200).Within(1e-12));
            Assert.That(f.Read(portion).TemperatureKnown, Is.False);
            Assert.That(f.Read(portion).CookDose01, Is.Zero);
        }

        [Test]
        public void MissingIntervalsDoNotUseTheLastOrNextTemperature()
        {
            var f = new FoodFixture();
            Guid entry = f.Harvest();
            Guid portion = f.World.Ledger[entry].Portion;
            f.World.Move(entry, null, 55, 1);
            f.Advance(1);
            var before = f.Read(portion);
            f.World.Samples.Remove(PortionTarget(portion));
            f.World.MissingHeat = true;
            f.Advance(20);
            Assert.That(f.Read(portion).TemperatureKnown, Is.False);
            Assert.That(f.Read(portion).Freshness01, Is.EqualTo(before.Freshness01));
            Assert.That(f.Food.MissingThermalIntervals, Is.GreaterThanOrEqualTo(20));
            f.World.Move(entry, null, 55, 1);
            f.Advance(1);
            Assert.That(f.Read(portion).CookDose01, Is.EqualTo(2 * before.CookDose01).Within(1e-12));
        }

        [Test]
        public void EqualTemperatureHistoriesGiveEqualCookingRegardlessOfSource()
        {
            var f = new FoodFixture(portionsPerRow: 2);
            f.Food.RegisterDeath(f.Death());
            f.Food.Start(f.Cut());
            f.Advance(3);
            Guid[] entries = f.World.Ledger.Keys.ToArray();
            f.World.Move(entries[0], null, 55, 1);
            f.World.Move(entries[1], null, 55, 2);
            f.Advance(150);
            var first = f.Read(f.World.Ledger[entries[0]].Portion);
            var second = f.Read(f.World.Ledger[entries[1]].Portion);
            Assert.That(first.Stage, Is.EqualTo(FoodStage.Cooked));
            Assert.That(second.Stage, Is.EqualTo(first.Stage));
            Assert.That(second.Freshness01, Is.EqualTo(first.Freshness01));
            Assert.That(second.CookDose01, Is.EqualTo(first.CookDose01));
        }

        [TestCase(120, 60, FoodStage.Cooked, FoodStage.Burnt)]
        [TestCase(60, 60, FoodStage.Burnt)]
        [TestCase(60, 120, FoodStage.Burnt)]
        public void SameTickThresholdCrossingsUseChronologicalOrderWithBurnTies(double cook, double burn,
            params FoodStage[] expected)
        {
            var f = new FoodFixture(cook: Constant(cook), burn: Constant(burn));
            Guid entry = f.Harvest();
            f.Advance(1);
            Assert.That(f.Read(f.World.Ledger[entry].Portion).Stage, Is.EqualTo(FoodStage.Burnt));
            Assert.That(f.Stages.Select(x => x.State.Stage), Is.EqualTo(expected));
        }

        [Test]
        public void SpoiledTakesPriorityAndCookingCannotRestoreFreshness()
        {
            var f = new FoodFixture(age: Constant(60), cook: Constant(60), burn: Constant(60));
            Guid entry = f.Harvest();
            f.Advance(1);
            var state = f.Read(f.World.Ledger[entry].Portion);
            Assert.That(state.BurnDose01, Is.EqualTo(1));
            Assert.That(state.Freshness01, Is.Zero);
            Assert.That(state.Stage, Is.EqualTo(FoodStage.Spoiled));
            Assert.That(f.Stages.Select(x => x.State.Stage), Is.EqualTo(new[] { FoodStage.Spoiled }));
            Assert.That(f.Traces.Last(x => x.Kind == FoodTraceKind.PortionScent).Intensity, Is.EqualTo(0.9));
        }

        [Test]
        public void CutTraceUsesEffectIdentityAndCookingSmokeRetainsItsOwnLifetime()
        {
            var f = new FoodFixture();
            var death = f.Death();
            f.Food.RegisterDeath(death);
            var cut = f.Cut();
            f.Food.Start(cut);
            f.Food.Start(cut);
            f.Advance(3);
            var fact = f.Facts.Single();
            var sound = f.Traces.Single(x => x.Kind == FoodTraceKind.CutSound);
            var blood = f.Traces.Single(x => x.Kind == FoodTraceKind.Blood);
            Assert.That(sound.Effect.Value, Is.EqualTo(fact.Key));
            Assert.That(blood.Effect.Value, Is.EqualTo(fact.Key));
            Guid entry = f.World.Ledger.Keys.Single();
            f.World.Move(entry, null, 110, 17);
            f.Advance(30);
            var smoke = f.Traces.Last(x => x.Kind == FoodTraceKind.CookingSmoke);
            Assert.That(smoke.SiteRevision, Is.EqualTo(17));
            Assert.That(smoke.Intensity, Is.EqualTo(0.8));
            Assert.That(smoke.LifetimeTicks, Is.Positive);
            Assert.That(smoke.Source, Is.EqualTo(PortionTarget(f.World.Ledger[entry].Portion)));
            f.World.Move(entry, Player, 18, 18);
            f.Advance(90);
            Assert.That(f.Traces.Last(x => x.Kind == FoodTraceKind.CookingSmoke).Tick, Is.EqualTo(smoke.Tick));
            Assert.That(f.Traces.Last(x => x.Kind == FoodTraceKind.PortionScent).SiteRevision, Is.EqualTo(18));
        }
    }
}
