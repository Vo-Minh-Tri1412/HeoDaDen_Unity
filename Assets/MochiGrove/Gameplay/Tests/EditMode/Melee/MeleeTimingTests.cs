using System;
using System.Linq;
using MochiGrove.Gameplay.Runtime.Actions;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.Gameplay.Runtime.Contracts.Melee;
using MochiGrove.Gameplay.Runtime.Melee;
using NUnit.Framework;
using static MochiGrove.Gameplay.Tests.EditMode.Melee.MeleeFixture;

namespace MochiGrove.Gameplay.Tests.EditMode.Melee
{
    public sealed class MeleeTimingTests
    {
        [Test]
        public void SlashAt100UsesHalfOpenWindowsAndChargesEvenWhenItMisses()
        {
            var f = new MeleeFixture();
            f.Add(A, 0.30f);
            Assert.That(f.Submit(A, 1, 100, "slash"), Is.EqualTo(MeleeAdmission.Accepted));
            Assert.That(f.Submit(A, 1, 100, "slash"), Is.EqualTo(MeleeAdmission.Duplicate));
            Assert.That(f.Submit(A, 1, 100, "kick"), Is.EqualTo(MeleeAdmission.Rejected));
            f.Advance(100, 121);
            Assert.That(f.World.Sweeps, Is.Empty);
            f.Advance(122, 129);
            Assert.That(f.World.Sweeps, Has.Count.EqualTo(8));
            Assert.That(f.World.Sweeps.All(s => s == (0, ushort.MaxValue)), Is.True);
            f.Advance(130, 160);
            Assert.That(f.World.Sweeps, Has.Count.EqualTo(8));
            Assert.That(f.Resources(A).stamina, Is.EqualTo(9).Within(0.001));
            f.Step(161);
            Assert.That(f.Phases.Select(x => (x.phase, x.startTick)), Is.EqualTo(new[]
            {
                (MeleePhase.Entry, 100L), (MeleePhase.Active, 122L),
                (MeleePhase.Recovery, 130L), (MeleePhase.Finished, 161L)
            }));
        }

        [Test]
        public void GripLossInterruptsAndKeepsAdmittedCost()
        {
            var f = new MeleeFixture();
            f.Add(A);
            f.Submit(A, 1, 0, "swing");
            f.Step(0);
            f.World.Actors[A].GripUsable = false;
            f.Step(1);

            Assert.That(f.Phases.Last().phase, Is.EqualTo(MeleePhase.Interrupt));
            Assert.That(f.Resources(A).stamina, Is.EqualTo(88));
            Assert.That(f.World.Sweeps, Is.Empty);
        }

        [Test]
        public void EarlyEligibleStepBuffersAndUsesFreshAdmissionInLateRecovery()
        {
            var f = new MeleeFixture();
            f.Add(A);
            f.Submit(A, 1, 0, "swing");
            f.Step(0);
            Assert.That(f.Submit(A, 2, 1, "punch"), Is.EqualTo(MeleeAdmission.Rejected));
            Assert.That(f.Submit(A, 2, 1, "step", MeleeIntentKind.Step), Is.EqualTo(MeleeAdmission.Buffered));
            Assert.That(f.Submit(A, 3, 1, "step", MeleeIntentKind.Step), Is.EqualTo(MeleeAdmission.Rejected));
            f.Advance(1, 3);
            Assert.That(f.Resources(A).stamina, Is.EqualTo(88));
            f.Step(4);
            Assert.That(f.Phases.Last().definitionId, Is.EqualTo("step"));
            Assert.That(f.Phases.Last().startTick, Is.EqualTo(4));
            Assert.That(f.Resources(A).stamina, Is.EqualTo(74));
        }

        [Test]
        public void LoadAndSupportAreReadBeforeStaminaAndBalanceChanges()
        {
            var f = new MeleeFixture();
            f.Add(A, 0.15f);
            f.World.Actors[A].Load = 1;
            f.World.Actors[A].FunctionalSupport = 0.5f;
            f.World.Actors[A].Stance = 0.5f;

            Assert.That(f.Submit(A, 1, 0, "swing"), Is.EqualTo(MeleeAdmission.Rejected));
            f.Step(0);
            Assert.That(f.Resources(A).balanceCap, Is.EqualTo(12.5f));
            f.World.Actors[A].LoadLegal = false;
            f.World.Actors[A].Load = 0;
            Assert.That(f.Submit(A, 1, 1, "swing"), Is.EqualTo(MeleeAdmission.Rejected));
            f.World.Actors[A].LoadLegal = true;
            f.World.Actors[A].Held = true;
            Assert.That(f.Submit(A, 1, 1, "swing"), Is.EqualTo(MeleeAdmission.Rejected));
        }

        [Test]
        public void ZeroCapacityIsAdmissibleOnlyWithEmptyLoad()
        {
            Assert.That(MeleeRules.TryLoadRatio(0, 0, out float empty), Is.True);
            Assert.That(empty, Is.Zero);
            Assert.That(MeleeRules.TryLoadRatio(0.01f, 0, out _), Is.False);
            Assert.That(MeleeRules.TryLoadRatio(1, 2, out float half), Is.True);
            Assert.That(half, Is.EqualTo(0.5f));
        }

        [Test]
        public void EventBoundedRegenMatchesSingleTicksAfterSpendingAndFinishing()
        {
            var stepped = new MeleeFixture();
            var elapsed = new MeleeFixture();
            foreach (var f in new[] { stepped, elapsed })
            {
                f.Add(A);
                f.Submit(A, 1, 0, "swing");
                f.Advance(0, 8);
            }

            stepped.Advance(9, 50);
            Assert.That(elapsed.Combat.TryAdvanceIdle(50), Is.True);
            Assert.That(elapsed.Resources(A).stamina, Is.EqualTo(stepped.Resources(A).stamina).Within(0.0001));
            Assert.That(elapsed.Resources(A).stamina, Is.EqualTo(89.8f).Within(0.0001));
        }

        [Test]
        public void GuardAndHoldUpkeepCloseAtZeroBeforeContacts()
        {
            var f = new MeleeFixture(guardUpkeep: 60);
            f.Add(A, 0.005f);
            f.Add(B, 0.005f);
            f.World.Actors[B].Holding = true;
            var guard = Intent(A, 1, 0, "guard", MeleeIntentKind.RaiseGuard);
            Assert.That(f.Combat.Submit(guard), Is.EqualTo(MeleeAdmission.Accepted));
            f.Step(0);

            Assert.That(f.Gate.Owns(guard.Execution), Is.False);
            Assert.That(f.Resources(A).stamina, Is.Zero);
            Assert.That(f.Resources(B).stamina, Is.Zero);
            Assert.That(f.World.HoldEnds, Is.EqualTo(1));
        }

        [Test]
        public void CastGateRejectsDuringRecoveryAndMeleeWaitsForPhysicalLease()
        {
            var f = new MeleeFixture();
            f.Add(A);
            f.Add(B);
            var attack = Intent(A, 1, 0, "swing");
            f.Combat.Submit(attack);
            f.Advance(0, 3);

            var burst = new ActionExecutionId(A, 2);
            Assert.That(f.Gate.TryAcquire(burst, ActionKind.Ability, null), Is.False);
            var hold = new ActionExecutionId(B, 1);
            Assert.That(f.Gate.TryAcquire(hold, ActionKind.Physical, A), Is.False);
            f.Advance(4, 6);
            Assert.That(f.Gate.TryAcquire(hold, ActionKind.Physical, A), Is.True);
            Assert.That(f.Submit(A, 2, 7, "swing"), Is.EqualTo(MeleeAdmission.Rejected));
            Assert.That(f.Gate.Release(hold), Is.True);
            Assert.That(f.Gate.TryAcquire(burst, ActionKind.Ability, null), Is.True);
        }

        [TestCase(false, 0)]
        [TestCase(true, 1)]
        public void StepEvadesOnlyWhenMotorCanActuallyMove(bool wall, int hitCount)
        {
            var f = new MeleeFixture();
            f.Add(A);
            f.Add(B);
            f.World.BlockMovement = wall;
            f.World.Contacts[A] = new() { Contact(B) };
            f.Submit(A, 1, 0, "swing");
            f.Submit(B, 1, 0, "step", MeleeIntentKind.Step);
            f.Advance(0, 1);

            Assert.That(f.World.StepLength, Is.EqualTo(0.55f).Within(0.0001));
            Assert.That(f.Hits, Has.Count.EqualTo(hitCount));
        }

        [Test]
        public void MotionSamplesRejectNonfiniteAndUnreviewedPerTickTravel()
        {
            var far = UnityEngine.Vector3.right;
            Assert.Throws<ArgumentException>(() => new MeleeTrack("invalid", 0.01f, 0.1f, 5,
                (default, default, default, 0), (default, far, default, 0)));
        }
    }
}
