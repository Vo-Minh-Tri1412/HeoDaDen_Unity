using System;
using System.Linq;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.Gameplay.Runtime.Contracts.Melee;
using MochiGrove.Gameplay.Runtime.Damage;
using MochiGrove.Gameplay.Runtime.Melee;
using NUnit.Framework;
using static MochiGrove.Gameplay.Tests.EditMode.Melee.MeleeFixture;

namespace MochiGrove.Gameplay.Tests.EditMode.Melee
{
    public sealed class MeleeConsequenceTests
    {
        [TestCase(true, 4f, 18f, "metal")]
        [TestCase(false, 20f, 24f, "flesh")]
        public void ArmourLayersMultiplyDistinctEntriesAndSurfaceIsOutermost(
            bool covered, float hp, float impact, string surface)
        {
            var f = new MeleeFixture();
            f.Add(A);
            f.Add(B, balance: 0.3f);
            f.World.Actors[B].FreeMovement = false;
            if (covered)
            {
                var first = new Guid("00000000-0000-0000-0000-000000000001");
                var second = new Guid("00000000-0000-0000-0000-000000000002");
                f.World.Actors[B].Coverage.AddRange(new[] { (second, "inner", 1), (first, "outer", 2), (first, "outer", 2) });
            }
            f.World.Contacts[A] = new() { Contact(B) };
            f.Submit(A, 1, 100, "slash");
            f.Advance(100, 123);

            var hit = f.Hits.Single();
            Assert.That(hit.Health.appliedHp, Is.EqualTo(hp).Within(0.001));
            Assert.That(hit.Impact.impact, Is.EqualTo(impact).Within(0.001));
            Assert.That(hit.Impact.balanceLoad, Is.EqualTo(impact).Within(0.001));
            Assert.That(hit.Reaction, Is.EqualTo(ReactionKind.Stagger));
            Assert.That(hit.Contact.SurfaceId, Is.EqualTo(surface));
            Assert.That(f.World.Actors[B].Condition, Is.EqualTo(1 - hp / 40).Within(0.001));
        }

        [Test]
        public void SectorWrapsAt180AndExcludesEndAndAxial()
        {
            var row = new MeleeCoverageProfile("fixture.sector", "surface", new[] { "part" },
                (170, 30, false), (1, 1, 1, 1));
            foreach (float angle in new[] { 170, 179, -180, -161 })
                Assert.That(row.Covers("part", true, angle), Is.True);
            Assert.That(row.Covers("part", true, -160), Is.False);
            Assert.That(row.Covers("part", true, null), Is.False);
            Assert.That(row.Covers("neighbor", true, 170), Is.False);
        }

        [Test]
        public void CoarseCoverageProtectsHpWithoutProducingInjuryOrSubdual()
        {
            var f = new MeleeFixture();
            f.Add(A);
            f.Add(B, exact: false);
            f.World.Actors[B].Coverage.Add((Guid.Parse("00000000-0000-0000-0000-000000000001"), "coarse", 2));
            f.World.Contacts[A] = new() { Contact(B, ContactKind.WholeBody) };
            f.Submit(A, 1, 0, "swing");
            f.Advance(0, 1);

            Assert.That(f.Hits.Single().Health.appliedHp, Is.EqualTo(10));
            Assert.That(f.World.Actors[B].Condition, Is.EqualTo(1));
            Assert.That(f.World.WakeWrites, Is.Zero);
        }

        [Test]
        public void RawDefensePoliciesKeepTheirIndependentRatios()
        {
            Assert.That(DamageRules.Resolve(20, 100, 10, DamageMitigation.Proportional), Is.EqualTo(20f / 1.8f));
            Assert.That(DamageRules.Resolve(20, 100, 10, DamageMitigation.SandboxFlat), Is.EqualTo(10));
            Assert.That(DamageRules.Resolve(20, 100, 100, DamageMitigation.SandboxFlat), Is.EqualTo(1));
        }

        [TestCase(true, false, 1f, true)]
        [TestCase(false, false, 5f, false)]
        [TestCase(true, true, 5f, false)]
        public void SubdualRequiresPartAndOwnerAcceptanceAndCannotApplyTwice(
            bool eligible, bool refuse, float hp, bool subdued)
        {
            var f = new MeleeFixture();
            f.Add(A);
            f.Add(B);
            f.World.Actors[B].Hp = 5;
            f.World.Actors[B].Subduable = eligible;
            f.World.RefuseSubdual = refuse;
            f.World.Contacts[A] = new() { Contact(B), Contact(B, feature: "duplicate") };
            f.Submit(A, 1, 0, "capture");
            f.Advance(0, 2);

            var hit = f.Hits.Single();
            Assert.That(hit.Health.remainingHp, Is.EqualTo(hp));
            Assert.That(hit.Subdued, Is.EqualTo(subdued));
            Assert.That(f.World.OwnerWrites, Is.EqualTo(1));
            Assert.That(f.World.WakeWrites, Is.EqualTo(subdued ? 1 : 0));
        }

        [Test]
        public void DeathWinsEvenWithMotorLossOfSupportAndStunEligibility()
        {
            var f = new MeleeFixture();
            f.Add(A);
            f.Add(B, balance: 0);
            f.World.Actors[B].Hp = 2;
            f.World.Actors[B].LostSupport = true;
            f.World.Contacts[A] = new() { Contact(B) };
            f.Submit(A, 1, 0, "swing");
            f.Advance(0, 1);

            Assert.That(f.Hits.Single().Reaction, Is.EqualTo(ReactionKind.Death));
            Assert.That(f.Resources(B).reactionUntil, Is.EqualTo(long.MaxValue));
            Assert.That(f.Submit(B, 1, 2, "swing"), Is.EqualTo(MeleeAdmission.Rejected));
        }

        [TestCase(true, ReactionKind.Stun)]
        [TestCase(false, ReactionKind.Stagger)]
        public void ExactPartStunsAtThresholdWhileSameCoarseImpactOnlyStaggers(bool exact, ReactionKind result)
        {
            var f = new MeleeFixture(stunImpact: 20);
            f.Add(A);
            f.Add(B, balance: 0, exact: exact);
            f.World.Contacts[A] = new() { Contact(B, exact ? ContactKind.Part : ContactKind.WholeBody) };
            f.Submit(A, 1, 0, "swing");
            f.Advance(0, 1);

            Assert.That(f.Hits.Single().Reaction, Is.EqualTo(result));
            Assert.That(f.Submit(B, 1, 2, "swing"), Is.EqualTo(MeleeAdmission.Rejected));
        }

        [TestCase(1f, 1f, 20f)]
        [TestCase(1f, 0f, 30f)]
        [TestCase(0.5f, 0f, 45f)]
        public void BalanceLoadUsesPostGuardStaminaAndSupport(float support, float stamina, float load) =>
            Assert.That(MeleeRules.BalanceLoad(20, 75, 75, support, stamina), Is.EqualTo(load).Within(0.001));

        [Test]
        public void StrongerReactionReplacesDeadlineAndRepeatedWeakerHitDoesNotExtendIt()
        {
            var f = new MeleeFixture();
            f.Add(A);
            f.Add(B, balance: 0);
            f.Add(C);
            f.World.Contacts[A] = new() { Contact(B) };
            f.World.Contacts[C] = new() { Contact(B) };
            f.Submit(A, 1, 0, "swing");
            f.Submit(C, 1, 0, "punch");
            f.Advance(0, 1);
            Assert.That(f.Resources(B).reactionUntil, Is.EqualTo(19));
            f.World.Actors[B].LostSupport = true;
            f.Advance(2, 14);
            Assert.That(f.Hits.Last().Reaction, Is.EqualTo(ReactionKind.Knockdown));
            Assert.That(f.Resources(B).reactionUntil, Is.EqualTo(62));
            f.World.Actors[B].LostSupport = false;
            f.Submit(A, 2, 15, "swing");
            f.Advance(15, 16);
            Assert.That(f.Hits.Last().Reaction, Is.EqualTo(ReactionKind.Stagger));
            Assert.That(f.Resources(B).reactionUntil, Is.EqualTo(62));
        }

        [Test]
        public void ExpiredSupportedStaggerRestoresStandReadyReserve()
        {
            var f = new MeleeFixture();
            f.Add(A);
            f.Add(B, balance: 0);
            f.World.Contacts[A] = new() { Contact(B) };
            f.Submit(A, 1, 0, "swing");
            f.Advance(0, 18);
            Assert.That(f.Resources(B).balance, Is.Zero);
            f.Step(19);
            Assert.That(f.Resources(B).balance, Is.EqualTo(10));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void StaleOrRefusedExactDropCannotChangeHealthGripBalanceOrPublish(bool stale)
        {
            var f = new MeleeFixture();
            f.Add(A);
            f.Add(B);
            var grip = new Guid("00000000-0000-0000-0000-000000000001");
            f.World.Actors[B].Grip = grip;
            f.World.Actors[B].Condition = 0.5f;
            f.World.Stale = stale;
            f.World.RefuseDrop = !stale;
            f.World.Contacts[A] = new() { Contact(B) };
            f.Submit(A, 1, 0, "swing");
            f.Advance(0, 1);

            Assert.That(f.Hits, Is.Empty);
            Assert.That(f.World.Actors[B].Hp, Is.EqualTo(100));
            Assert.That(f.World.Actors[B].Grip, Is.EqualTo(grip));
            Assert.That(f.World.Actors[B].Condition, Is.EqualTo(0.5f));
            Assert.That(f.Resources(B).balance, Is.EqualTo(50));
        }

        [Test]
        public void FaultAfterOwnerWriteFencesAllFactOutputsAndCheckpoint()
        {
            var f = new MeleeFixture();
            f.Add(A);
            f.Add(B);
            f.World.Contacts[A] = new() { Contact(B) };
            f.Submit(A, 1, 0, "swing");
            f.Step(0);
            Assert.That(f.Combat.TryCapture(out var boundary), Is.True);
            f.World.FaultAfterWrite = true;

            Assert.Throws<InvalidOperationException>(() => f.Step(1));
            Assert.That(f.Combat.IsFaulted, Is.True);
            Assert.That(f.Combat.TryCapture(out _), Is.False);
            Assert.That(f.Combat.TryReadResources(B, out _), Is.False);
            Assert.That(f.Hits, Is.Empty);
            Assert.That(f.Phases, Has.Count.EqualTo(1));
            var restored = new MeleeCombat(f.Definitions, new MeleeFixtureGate(), f.World, f.World);
            Assert.That(restored.TryRestore(boundary), Is.True);
            Assert.That(restored.TryReadResources(A, out var resources), Is.True);
            Assert.That(resources.stamina, Is.EqualTo(88));
        }

        [Test]
        public void SupportedLandingSurvivesDeadThrowerAndItsOriginalReceiptSurvivesRestore()
        {
            var f = new MeleeFixture();
            f.Add(A);
            f.Add(B);
            f.World.Actors[A].Hp = 0;
            var landing = Landing(0, B);
            Assert.That(f.Combat.QueueLanding(landing), Is.True);
            Assert.That(f.Combat.QueueLanding(landing), Is.False);
            f.Step(0);
            Assert.That(f.Hits.Single().Health.appliedHp, Is.EqualTo(8));
            Assert.That(f.Hits.Single().Impact.balanceLoad, Is.EqualTo(12));
            Assert.That(f.Combat.TryCapture(out var save), Is.True);

            f.World.Actors[B].Revision++;
            var restored = new MeleeCombat(f.Definitions, new MeleeFixtureGate(), f.World, f.World);
            Assert.That(restored.TryRestore(save), Is.True);
            Assert.That(restored.QueueLanding(Landing(1, B)), Is.False);
            Assert.That(restored.TryReadLandingReceipt(landing.Key, out var receipt), Is.True);
            Assert.That(receipt.Health, Is.EqualTo((8f, 92f)));
            Assert.That(receipt.SourceRegionId, Is.EqualTo("fixture.release.region"));
            Assert.That(f.World.OwnerWrites, Is.EqualTo(1));
        }

        [Test]
        public void LandingWithStaleRecipientIncarnationCannotAffectNewLife()
        {
            var f = new MeleeFixture();
            f.Add(A);
            f.Add(new SubjectRef(SubjectKind.Agent, B.InstanceId, B.Generation + 1));
            Assert.That(f.Combat.QueueLanding(Landing(0, B)), Is.True);
            f.Step(0);
            Assert.That(f.Hits, Is.Empty);
            Assert.That(f.World.OwnerWrites, Is.Zero);
        }
    }
}
