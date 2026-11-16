using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.Gameplay.Runtime.Actions;
using NUnit.Framework;

namespace MochiGrove.Gameplay.Tests.EditMode
{
    public sealed class AbilityBudgetTests
    {
        [Test]
        public void ASpellCooldownDoesNotOccupyMeleeOrAnotherSpell()
        {
            var budget = new AbilityBudget(100, 15, 60);
            Assert.That(budget.TryCommit("ice", 20, 45, 0), Is.EqualTo(AbilityFailure.None));
            Assert.That(budget.Check("ice", 20, 20), Is.EqualTo(AbilityFailure.Cooldown));
            Assert.That(budget.Check("other", 20, 20), Is.EqualTo(AbilityFailure.None));
            var actions = new ActionCoordinator();
            Assert.That(actions.TryAcquire(ActionKind.Melee, out _), Is.True);
            Assert.That(budget.Check("ice", 20, 45), Is.EqualTo(AbilityFailure.None));
        }

        [Test]
        public void RejectedCommitDoesNotSpendManaAndRegenerationCannotRunTwiceForOneTick()
        {
            var budget = new AbilityBudget(100, 15, 60);
            budget.TryCommit("ice", 20, 45, 0);
            Assert.That(budget.TryCommit("ice", 20, 45, 1), Is.EqualTo(AbilityFailure.Cooldown));
            budget.Step(60);
            Assert.That(budget.Mana, Is.EqualTo(80));
            budget.Step(90); budget.Step(90);
            Assert.That(budget.Mana, Is.EqualTo(87.5f));
            budget.Reset(0);
            Assert.That(budget.Mana, Is.EqualTo(100));
            Assert.That(budget.Check("ice", 20, 0), Is.EqualTo(AbilityFailure.None));
        }
    }
}
