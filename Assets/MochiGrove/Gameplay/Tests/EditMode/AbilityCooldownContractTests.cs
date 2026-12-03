using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Abilities;
using NUnit.Framework;

namespace MochiGrove.Gameplay.Tests.EditMode
{
    public sealed class AbilityCooldownContractTests
    {
        [Test]
        public void CollectionAppendsOnlyLiveDeadlinesInOrdinalSkillOrder()
        {
            var budget = new AbilityBudget(100, 0, 0);
            budget.TryCommit("zeta", 10, 12, 0);
            budget.RestoreCooldown("alpha", 20, 0);
            budget.RestoreCooldown("Alpha", 15, 0);
            budget.TryCommit("expired", 1, 3, 0);
            var rows = new List<(string SkillId, long ReadyTick)> { ("existing", 100) };

            budget.CollectCooldowns(3, rows);

            Assert.That(rows, Is.EqualTo(new[] { ("existing", 100L), ("Alpha", 15L), ("alpha", 20L), ("zeta", 12L) }));
            Assert.That(budget.RemainingCooldown("zeta", 3), Is.EqualTo(9));
        }
    }
}
