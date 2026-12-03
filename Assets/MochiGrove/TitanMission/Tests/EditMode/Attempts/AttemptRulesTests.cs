using System;
using MochiGrove.Agents.Runtime;
using MochiGrove.TitanMission.Runtime;
using MochiGrove.TitanMission.Runtime.Attempts;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.TitanMission.Tests.EditMode.Attempts
{
    public sealed class AttemptRulesTests
    {
        private static readonly Guid First = new("39e91c4a-ccfb-4ce4-aaa3-8d043aabe178");
        private static readonly Guid Last = new("13809fa4-f512-4d3a-8e77-7a85cbc76780");

        [TestCase(EggLoss.Spoiled)]
        [TestCase(EggLoss.Broken)]
        [TestCase(EggLoss.Eaten)]
        public void TerminalTakesPriorityOverSameTickObjectiveAndRespawn(EggLoss lastCause)
        {
            var rules = new AttemptEggLedger("run", 5, new[] { First, Last });
            int endpoints = 0;
            rules.Ended += terminal => endpoints++;
            Assert.That(rules.ApplyLoss("run", 4, new EggLost(First, EggLoss.Broken, 70, 1)), Is.False);
            var firstLoss = new EggLost(First, EggLoss.Broken, 70, 1);
            Assert.That(rules.ApplyLoss("run", 5, firstLoss), Is.True);
            Assert.That(rules.ViableCount, Is.EqualTo(1));
            Assert.That(rules.PermitsMissionAdvance("run", 5), Is.True);

            var unloadedLoss = new EggLost(Last, lastCause, 70, 1);
            Assert.That(rules.ApplyLoss("run", 5, unloadedLoss), Is.True);
            Assert.That(rules.PermitsMissionAdvance("run", 5), Is.False);
            Assert.That(rules.ApplyLoss("run", 5, unloadedLoss), Is.True);
            Assert.That(rules.ApplyLoss("run", 5, new EggLost(Last, EggLoss.None, 70, 1)), Is.False);
            Assert.That(endpoints, Is.EqualTo(1));
            Assert.That(rules.Terminal.Value.LastLoss.Cause, Is.EqualTo(lastCause));
            var restored = new AttemptEggLedger("run", 5, new[] { First, Last }, rules.CaptureLosses(), rules.Terminal);
            Assert.That(restored.Terminal.Value.LastLoss.Egg, Is.EqualTo(Last));
            Assert.That(restored.Terminal.Value.LastLoss.Tick, Is.EqualTo(70L));
            Assert.That(restored.PermitsMissionAdvance("run", 5), Is.False);
            Assert.That(restored.PermitsMissionAdvance("run", 4), Is.False);
        }

        [Test]
        public void MissingRosterAndStaleTerminalAreInvalidCandidates()
        {
            var loss = new EggLost(First, EggLoss.Broken, 90, 1);
            Assert.That(() => new AttemptEggLedger("run", 2, Array.Empty<Guid>()), Throws.ArgumentException);
            Assert.That(() => new AttemptEggLedger("run", 2, new[] { First }, new[] { loss },
                new AttemptTerminal("run", 1, loss)), Throws.ArgumentException);
            Assert.That(() => new AttemptEggLedger("run", 2, new[] { Last }, new[] { loss }, null),
                Throws.ArgumentException);
            Assert.That(() => new AttemptEggLedger("run", 2, new[] { First }, new[] { loss }, null),
                Throws.ArgumentException);
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        public void RestartRetriesEachIOBoundaryWithSameOpeningAndArchive(int boundary)
        {
            var storage = new AttemptRestartTestStorage { FailAt = boundary };
            var restart = new AttemptRestart(storage);
            var request = new AttemptRestartRequest("old.attempt", 2, "new.attempt");
            Assert.That(restart.TryRestart(request), Is.False);
            Assert.That(storage.Promoted, Is.EqualTo(boundary == 5));

            storage.FailAt = 0;
            restart = new AttemptRestart(storage);
            Assert.That(restart.TryRestart(new AttemptRestartRequest("old.attempt", 1, "new.attempt")), Is.False);
            if (boundary > 1)
                Assert.That(restart.TryRestart(new AttemptRestartRequest("old.attempt", 2, "wrong.retry")), Is.False);
            Assert.That(restart.TryRestart(request), Is.True);
            Assert.That(restart.TryRestart(request), Is.True);
            Assert.That(storage.ArchiveCount, Is.EqualTo(1));
            Assert.That(storage.OpeningCount, Is.EqualTo(1));
        }

        [TestCase(SandboxEggOwner.Player)]
        [TestCase(SandboxEggOwner.Nest)]
        [TestCase(SandboxEggOwner.TheBlue)]
        [TestCase(SandboxEggOwner.Ground)]
        public void LegacyMappingRequiresExactlyOneVerifiedHolderAndKeepsThermalIdentity(SandboxEggOwner owner)
        {
            Guid entry = owner == SandboxEggOwner.Player ? Last : Guid.Empty;
            var row = new LegacyEggPlacement(owner, First, entry, "verified.holder",
                new AgentWorldPoint("snow", Vector3.one), -4, .65, .9);
            Assert.That(LegacyEggMigration.TryConvert("run", owner, First, Array.Empty<LegacyEggPlacement>(), out _),
                Is.False);
            Assert.That(LegacyEggMigration.TryConvert("run", owner, First, new[] { row, row }, out _), Is.False);
            Assert.That(LegacyEggMigration.TryConvert("run", owner, First, new[] { row }, out var mapped), Is.True);
            Assert.That(LegacyEggMigration.TryConvert("run", owner, First, new[] { row }, out var retry), Is.True);
            Assert.That(mapped.PhysicalId, Is.EqualTo(First));
            Assert.That(mapped.EntryId, Is.EqualTo(retry.EntryId));
            Assert.That(mapped.EntryId, Is.Not.EqualTo(Guid.Empty));
            Assert.That(mapped.Celsius, Is.EqualTo(-4d));
            Assert.That(mapped.Freshness, Is.EqualTo(.65d));
            if (owner == SandboxEggOwner.Player) Assert.That(mapped.EntryId, Is.EqualTo(entry));
        }
    }
}
