using System.Collections.Generic;
using System.Linq;
using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.Gameplay.Runtime.Actions;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.Gameplay.Runtime.Contracts.Melee;
using MochiGrove.Gameplay.Runtime.Melee;
using NUnit.Framework;
using static MochiGrove.Gameplay.Tests.EditMode.Melee.MeleeFixture;

namespace MochiGrove.Gameplay.Tests.EditMode.Melee
{
    public sealed class MeleeOwnerSeamTests
    {
        [Test]
        public void PhysicalReleaseQuoteInvalidatesWhenLeaseEndsAndCommittedCostSurvivesReload()
        {
            var f = new MeleeFixture();
            f.Add(A);
            f.Add(B);
            var execution = new ActionExecutionId(A, 1);
            var entry = new ActionEffectKey(execution, "fixture.entry", 0, B);
            var release = new ActionEffectKey(execution, "fixture.release", 0, B);
            f.Combat.BeginTick(0);
            Assert.That(f.Gate.TryAcquire(execution, ActionKind.Physical, B), Is.True);
            Assert.That(f.Combat.PreparePhysicalCost(entry, 16, 0, out var entryQuote), Is.EqualTo(HitCommitStatus.Committed));
            Assert.That(f.Resources(A).stamina, Is.EqualTo(100));
            Assert.That(f.Combat.CommitPhysicalCost(entryQuote), Is.EqualTo(HitCommitStatus.Committed));
            Assert.That(f.Combat.PreparePhysicalCost(release, 18, 0, out var rejected), Is.EqualTo(HitCommitStatus.Committed));
            f.Gate.Release(execution);
            Assert.That(f.Combat.CommitPhysicalCost(rejected), Is.EqualTo(HitCommitStatus.Stale));
            Assert.That(f.Resources(A).stamina, Is.EqualTo(84));
            f.Step(0);

            f.Combat.BeginTick(1);
            execution = new ActionExecutionId(A, 2);
            release = new ActionEffectKey(execution, "fixture.release", 0, B);
            Assert.That(f.Gate.TryAcquire(execution, ActionKind.Physical, B), Is.True);
            Assert.That(f.Combat.PreparePhysicalCost(release, 18, 1, out var committed), Is.EqualTo(HitCommitStatus.Committed));
            Assert.That(f.Combat.CommitPhysicalCost(committed), Is.EqualTo(HitCommitStatus.Committed));
            Assert.That(f.Combat.CommitPhysicalCost(committed), Is.EqualTo(HitCommitStatus.AlreadyCommitted));
            f.Gate.Release(execution);
            f.Step(1);
            Assert.That(f.Resources(A).stamina, Is.EqualTo(66));
            Assert.That(f.Combat.TryCapture(out var section), Is.True);
            var loaded = new MeleeCombat(f.Definitions, new MeleeFixtureGate(), f.World, f.World);
            Assert.That(loaded.TryRestore(section), Is.True);
            Assert.That(loaded.PreparePhysicalCost(release, 18, 2, out _), Is.EqualTo(HitCommitStatus.AlreadyCommitted));
            Assert.That(loaded.PreparePhysicalCost(release, 17, 2, out _), Is.EqualTo(HitCommitStatus.Rejected));
        }

        [Test]
        public void RestoreCancelsAttackBufferAndGuardButKeepsCostsAndReaction()
        {
            var f = new MeleeFixture();
            f.Add(A);
            f.Add(B, balance: 0);
            f.Add(C);
            f.World.Contacts[A] = new() { Contact(B) };
            f.Submit(A, 1, 0, "swing");
            f.Submit(C, 1, 0, "guard", MeleeIntentKind.RaiseGuard);
            f.Step(0);
            Assert.That(f.Submit(A, 2, 1, "step", MeleeIntentKind.Step), Is.EqualTo(MeleeAdmission.Buffered));
            f.Step(1);
            Assert.That(f.Combat.TryCapture(out var state), Is.True);

            var gate = new MeleeFixtureGate();
            var loaded = new MeleeCombat(f.Definitions, gate, f.World, f.World);
            Assert.That(loaded.TryRestore(state), Is.True);
            Assert.That(gate.Owns(Intent(A, 1, 0, "swing").Execution), Is.False);
            Assert.That(gate.Owns(Intent(C, 1, 0, "guard", MeleeIntentKind.RaiseGuard).Execution), Is.False);
            Assert.That(loaded.Submit(Intent(A, 2, 2, "step", MeleeIntentKind.Step)), Is.EqualTo(MeleeAdmission.Rejected));
            Assert.That(loaded.Submit(Intent(B, 1, 2, "swing")), Is.EqualTo(MeleeAdmission.Rejected));
            Assert.That(loaded.TryReadResources(A, out var attacking), Is.True);
            Assert.That(attacking.stamina, Is.EqualTo(88));
            Assert.That(loaded.TryReadResources(B, out var staggered), Is.True);
            Assert.That(staggered.reactionUntil, Is.EqualTo(19));
        }

        [Test]
        public void LocalUtilityDropsMissingOrBlockedAttacksAndValuesFearAndReportSeparately()
        {
            var identity = new MeleeCurve((0, 0), (1, 1));
            var attack = new MeleeUtilityProfile("attack", 0.2f, new MeleeUtilityTerm("opening", 1, identity, true));
            var retreat = new MeleeUtilityProfile("retreat", 0, new MeleeUtilityTerm("fear", 2, identity, true));
            var report = new MeleeUtilityProfile("report", 0, new MeleeUtilityTerm("urgency", 2, identity, true));
            var local = new Dictionary<string, float> { ["opening"] = 0.5f, ["fear"] = 0.1f, ["urgency"] = 0 };
            Assert.That(attack.TryScore(local, true, out float offense), Is.True);
            Assert.That(attack.TryScore(local, false, out _), Is.False);
            Assert.That(retreat.TryScore(local, true, out float retreatScore), Is.True);
            Assert.That(retreatScore, Is.LessThan(offense));
            local["fear"] = 1;
            local["urgency"] = 0.8f;
            Assert.That(retreat.TryScore(local, true, out retreatScore), Is.True);
            Assert.That(report.TryScore(local, true, out var reportScore), Is.True);
            Assert.That(retreatScore, Is.GreaterThan(reportScore));
            Assert.That(reportScore, Is.GreaterThan(offense));
            local.Remove("opening");
            Assert.That(attack.TryScore(local, true, out _), Is.False);
        }

        [Test]
        public void WallImpactAndMissEffortHaveDifferentKeysAndOnlyExposeContactCoordinates()
        {
            var f = new MeleeFixture();
            f.Add(A);
            f.World.Contacts[A] = new() { Contact(null, ContactKind.Blocker, feature: "wall") };
            f.Submit(A, 1, 0, "swing");
            f.Advance(0, 1);

            var profile = new MeleeTraceProfile("fixture.noise", 1, 8, 60);
            var fact = f.Hits.Single();
            var impact = MeleeEvidence.FromImpact(fact, profile);
            Assert.That(impact.Effect.Equals(MeleeEvidence.FromImpact(fact, profile).Effect), Is.True);
            Assert.That(impact.RegionId, Is.EqualTo(fact.Contact.RegionId));
            Assert.That(impact.RegionId, Is.Not.EqualTo(fact.SourceRegionId));
            Assert.That(impact.Expires, Is.EqualTo(61));
            var key = new ActionEffectKey(fact.Key.Execution, "fixture.effort", 0, null);
            Assert.That(MeleeEvidence.TryFromSource(key, profile, fact.SourceRegionId, fact.SourcePosition, 0,
                false, false, false, false, out var effort), Is.True);
            Assert.That(effort.Effect.Equals(impact.Effect), Is.False);
        }

        [Test]
        public void GagSuppressesVoiceAndStationarySupportedBloodRefreshesTheSameKey()
        {
            var profile = new MeleeTraceProfile("fixture.evidence", 1, 8, 60);
            var key = new ActionEffectKey(new ActionExecutionId(A, 3), "fixture.mark", 7, null);
            Assert.That(MeleeEvidence.TryFromSource(key, profile, "region", default, 1, true, true, false,
                false, out _), Is.False);
            Assert.That(MeleeEvidence.TryFromSource(key, profile, "region", default, 1, false, false, true,
                false, out _), Is.False);
            Assert.That(MeleeEvidence.TryFromSource(key, profile, "region", default, 1, false, false, true,
                true, out var first), Is.True);
            Assert.That(MeleeEvidence.TryFromSource(key, profile, "region", default, 3, false, false, true,
                true, out var refresh), Is.True);
            Assert.That(refresh.Effect.Equals(first.Effect), Is.True);
            Assert.That(refresh.Expires, Is.EqualTo(first.Expires + 2));
        }

        [Test]
        public void SharedLeaseCancelBeforeBurstReleaseKeepsBudgetAndCommitDebitsOnce()
        {
            var gate = new MeleeFixtureGate();
            var budget = new AbilityBudget(30, 0, 30);
            var first = new ActionExecutionId(A, 1);
            Assert.That(gate.TryAcquire(first, ActionKind.Ability, null), Is.True);
            Assert.That(budget.Check("fixture.cast", 10, 0), Is.EqualTo(AbilityFailure.None));
            Assert.That(gate.Release(first), Is.True);
            Assert.That(budget.Mana, Is.EqualTo(30));

            var second = new ActionExecutionId(A, 2);
            Assert.That(gate.TryAcquire(second, ActionKind.Ability, null), Is.True);
            Assert.That(budget.TryCommit("fixture.cast", 10, 60, 1), Is.EqualTo(AbilityFailure.None));
            Assert.That(budget.TryCommit("fixture.cast", 10, 60, 1), Is.EqualTo(AbilityFailure.Cooldown));
            Assert.That(budget.Mana, Is.EqualTo(20));
        }
    }
}
