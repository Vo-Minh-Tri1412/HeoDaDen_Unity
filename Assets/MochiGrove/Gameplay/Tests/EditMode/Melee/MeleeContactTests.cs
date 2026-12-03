using System;
using System.Linq;
using MochiGrove.Gameplay.Runtime.Contracts.Melee;
using MochiGrove.Gameplay.Runtime.Melee;
using NUnit.Framework;
using static MochiGrove.Gameplay.Tests.EditMode.Melee.MeleeFixture;

namespace MochiGrove.Gameplay.Tests.EditMode.Melee
{
    public sealed class MeleeContactTests
    {
        [Test]
        public void FastRelativeCrossingBoundsSubdivisionsAndQuantizesTiesUp()
        {
            Assert.That(MeleeRules.Subdivisions(0.4f, 0.1f, 8), Is.EqualTo(8));
            Assert.That(MeleeRules.Subdivisions(0.4f, 0.1f, 7), Is.Zero);
            Assert.That(MeleeRules.QuantizeTime(0.5), Is.EqualTo(32768));
            Assert.That(MeleeRules.QuantizeTime(0), Is.Zero);
            Assert.That(MeleeRules.QuantizeTime(1), Is.EqualTo(65535));
        }

        [Test]
        public void WallWinsExactTieAndStopsEverythingBehindIt()
        {
            var f = new MeleeFixture();
            f.Add(A);
            f.Add(B);
            f.World.Contacts[A] = new() { Contact(B), Contact(null, ContactKind.Blocker, feature: "wall") };

            f.Submit(A, 1, 0, "swing");
            f.Advance(0, 2);

            Assert.That(f.Hits.Select(x => x.Kind), Is.EqualTo(new[] { ImpactKind.World }));
            Assert.That(f.World.Actors[B].Hp, Is.EqualTo(100));
        }

        [Test]
        public void UnavailableWallReceiptStillStopsThePhysicalPath()
        {
            var f = new MeleeFixture();
            f.Add(A);
            f.Add(B);
            f.World.BlockerUnavailable = true;
            f.World.Contacts[A] = new() { Contact(B, time: 200), Contact(null, ContactKind.Blocker, feature: "wall") };
            f.Submit(A, 1, 0, "swing");
            f.Advance(0, 1);

            Assert.That(f.Hits, Is.Empty);
            Assert.That(f.World.Actors[B].Hp, Is.EqualTo(100));
        }

        [Test]
        public void BodyPriorityAndStableFeatureWinThenCapAndDedupApply()
        {
            var f = new MeleeFixture();
            f.Add(A);
            f.Add(B);
            f.Add(C);
            f.World.Contacts[A] = new()
            {
                Contact(C, feature: "other"),
                Contact(B, feature: "unlikely", priority: 2),
                Contact(B, feature: "z", priority: 1),
                Contact(B, feature: "a", priority: 1),
                Contact(A, time: 0)
            };
            f.Submit(A, 1, 0, "punch");
            f.Advance(0, 18);

            Assert.That(f.Hits, Has.Count.EqualTo(1));
            Assert.That(f.Hits[0].Contact.FeatureId, Is.EqualTo("a"));
            Assert.That(f.Hits[0].Key.Recipient, Is.EqualTo(B));
            Assert.That(f.World.OwnerWrites, Is.EqualTo(1));
        }

        [Test]
        public void DistinctAuthoredWindowsCanHitOneRecipientAgainWithoutAnotherAdmission()
        {
            var f = new MeleeFixture();
            f.Add(A);
            f.Add(B);
            f.World.Contacts[A] = new() { Contact(B), Contact(B, feature: "duplicate") };
            f.Submit(A, 1, 0, "repeat");
            f.Advance(0, 2);

            Assert.That(f.Hits.Select(x => x.Key.WindowId), Is.EqualTo(new[] { "first", "second" }));
            Assert.That(f.World.Actors[B].Hp, Is.EqualTo(80));
            Assert.That(f.Resources(A).stamina, Is.EqualTo(88));
        }

        [Test]
        public void StableCoTimedStaggerInterruptsLaterActorBeforeTheirHit()
        {
            var f = new MeleeFixture();
            f.Add(A);
            f.Add(B, balance: 0.1f);
            f.World.Contacts[A] = new() { Contact(B) };
            f.World.Contacts[B] = new() { Contact(A) };
            f.Submit(B, 1, 0, "swing");
            f.Submit(A, 1, 0, "swing");
            f.Advance(0, 1);

            Assert.That(f.Hits, Has.Count.EqualTo(1));
            Assert.That(f.Hits[0].Key.Execution.Driver, Is.EqualTo(A));
            Assert.That(f.Hits[0].Reaction, Is.EqualTo(ReactionKind.Stagger));
            Assert.That(f.Phases.Any(p => p.phase == MeleePhase.Interrupt && p.execution.Driver.Equals(B)), Is.True);
        }

        [TestCase(100)]
        [TestCase(200)]
        public void GeometryRevisionRequeriesLaterContactsInTheSameTick(int obstacleTime)
        {
            var f = new MeleeFixture();
            f.Add(A);
            f.Add(B);
            f.Add(C);
            f.World.Contacts[A] = new() { Contact(C, time: 100) };
            f.World.Contacts[B] = new() { Contact(A, time: 250) };
            f.World.OnCommit = key =>
            {
                if (!key.Execution.Driver.Equals(A)) return;
                f.World.Contacts[B].Add(Contact(null, ContactKind.Blocker, time: (ushort)obstacleTime,
                    feature: "new obstacle"));
                f.World.InvalidateGeometry();
            };
            f.Submit(A, 1, 0, "swing");
            f.Submit(B, 1, 0, "swing");
            f.Advance(0, 1);

            Assert.That(f.Hits.Select(h => h.Kind), Is.EqualTo(new[] { ImpactKind.Landed, ImpactKind.World }));
            Assert.That(f.World.Actors[A].Hp, Is.EqualTo(100));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void IndeterminateSweepDiscardsWholeResultEvenIfFirstPartitionSucceeded(bool firstPartitionSucceeds)
        {
            var f = new MeleeFixture();
            f.Add(A);
            f.Add(B);
            f.World.Contacts[A] = new() { Contact(B) };
            f.World.Overflow = !firstPartitionSucceeds;
            f.World.FailSecondPartition = firstPartitionSucceeds;
            f.Submit(A, 1, 0, "swing");
            f.Advance(0, 1);

            Assert.That(f.Combat.IndeterminateSweeps, Is.EqualTo(1));
            Assert.That(f.World.Sweeps, Has.Count.EqualTo(firstPartitionSucceeds ? 3 : 2));
            Assert.That(f.Hits, Is.Empty);
            Assert.That(f.World.OwnerWrites, Is.Zero);
        }

        [Test]
        public void TwoOrderedFrontHitsSpendTwelveAndTransmitEightyPercentOnSecond()
        {
            var f = new MeleeFixture();
            f.Add(A);
            f.Add(B, 0.12f);
            f.Add(C);
            foreach (var source in new[] { C, A })
            {
                f.World.Contacts[source] = new() { Contact(B, ContactKind.Guard), Contact(B, time: 200) };
                f.Submit(source, 1, 0, "swing");
            }
            f.Submit(B, 1, 0, "guard", MeleeIntentKind.RaiseGuard);
            f.Advance(0, 1);

            Assert.That(f.Hits.Select(x => (x.Key.Execution.Driver, x.Kind)), Is.EqualTo(new[]
                { (A, ImpactKind.Blocked), (C, ImpactKind.GuardBroken) }));
            Assert.That(f.Hits[1].Health.appliedHp, Is.EqualTo(16).Within(0.001));
            Assert.That(f.Hits[1].Impact.impact, Is.EqualTo(16).Within(0.001));
            Assert.That(f.Resources(B).stamina, Is.Zero);
        }

        [TestCase(true, false)]
        [TestCase(false, true)]
        public void OffArcOrWrongChannelGuardPassesThroughToBody(bool behind, bool slash)
        {
            var f = new MeleeFixture();
            f.Add(A);
            f.Add(B);
            f.World.Contacts[A] = new() { Contact(B, ContactKind.Guard, behind: behind), Contact(B, time: 200) };
            f.Submit(A, 1, 0, slash ? "slash" : "swing");
            f.Submit(B, 1, 0, "guard", MeleeIntentKind.RaiseGuard);
            f.Advance(0, slash ? 22 : 1);

            Assert.That(f.Hits.Single().Kind, Is.EqualTo(ImpactKind.Landed));
            Assert.That(f.Resources(B).stamina, Is.EqualTo(100));
        }

        [TestCase(0, ImpactKind.Parried)]
        [TestCase(1, ImpactKind.Parried)]
        [TestCase(2, ImpactKind.Blocked)]
        public void ParryIsHalfOpenAndUsesSameVictimWindow(int elapsed, ImpactKind result)
        {
            var f = new MeleeFixture(parryTicks: 2);
            f.Add(A);
            f.Add(B);
            f.World.Contacts[A] = new() { Contact(B, ContactKind.Guard), Contact(B, time: 200) };
            f.Submit(A, 1, 0, "punch");
            int raiseTick = 14 - elapsed;
            f.Advance(0, raiseTick - 1);
            f.Submit(B, 1, raiseTick, "guard", MeleeIntentKind.RaiseGuard);
            f.Advance(raiseTick, 14);

            Assert.That(f.Hits.Single().Kind, Is.EqualTo(result));
            Assert.That(f.Gate.Owns(Intent(A, 1, 0, "punch").Execution), Is.EqualTo(result != ImpactKind.Parried));
        }

        [Test]
        public void BrokenGuardWithoutReachableBodyCommitsNoResidualDamage()
        {
            var f = new MeleeFixture();
            f.Add(A);
            f.Add(B, 0.02f);
            f.World.Contacts[A] = new() { Contact(B, ContactKind.Guard) };
            f.Submit(A, 1, 0, "swing");
            f.Submit(B, 1, 0, "guard", MeleeIntentKind.RaiseGuard);
            f.Advance(0, 1);

            var hit = f.Hits.Single();
            Assert.That(hit.Kind, Is.EqualTo(ImpactKind.GuardBroken));
            Assert.That(hit.Health.appliedHp, Is.Zero);
            Assert.That(hit.Impact.impact, Is.Zero);
            Assert.That(f.Resources(B).stamina, Is.Zero);
        }

        [Test]
        public void StaleEligibleGuardDoesNotBecomeAnUnprotectedBodyHit()
        {
            var f = new MeleeFixture();
            f.Add(A);
            f.Add(B, 0.2f);
            f.World.StaleFirstGuard = true;
            f.World.Contacts[A] = new() { Contact(B, ContactKind.Guard), Contact(B, time: 200) };
            f.Submit(A, 1, 0, "swing");
            f.Submit(B, 1, 0, "guard", MeleeIntentKind.RaiseGuard);
            f.Advance(0, 1);

            Assert.That(f.Hits, Is.Empty);
            Assert.That(f.Resources(B).stamina, Is.EqualTo(20));
            Assert.That(f.World.Actors[B].Hp, Is.EqualTo(100));
        }

        [Test]
        public void WorldAlreadyCommittedDoesNotSpendGuardStaminaAgainOrRepublish()
        {
            var f = new MeleeFixture();
            f.Add(A);
            f.Add(B);
            var strike = Intent(A, 1, 0, "swing");
            var key = new ImpactKey(strike.Execution, "hit", B, null);
            f.World.Receipts[key] = (0, 100, false, null);
            f.World.Contacts[A] = new() { Contact(B, ContactKind.Guard), Contact(B, time: 200) };
            f.Combat.Submit(strike);
            f.Submit(B, 1, 0, "guard", MeleeIntentKind.RaiseGuard);
            f.Advance(0, 2);

            Assert.That(f.Hits, Is.Empty);
            Assert.That(f.Resources(B).stamina, Is.EqualTo(100));
            Assert.That(f.World.OwnerWrites, Is.Zero);
        }
    }
}
