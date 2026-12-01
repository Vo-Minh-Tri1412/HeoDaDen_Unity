using MochiGrove.Gameplay.Runtime.Interaction;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.Gameplay.Tests.EditMode
{
    public sealed class NearbyInteractionsTests
    {
        [Test]
        public void APreviewDoesNotReserveAnObjectOrOverrideLaterMovement()
        {
            Vector3? egg = Vector3.right;
            int eggs = 0, meals = 0;
            var interactions = new NearbyInteractions(2, (_, _) => false,
                new WorldInteraction("Egg", () => egg, () => ++eggs == 1),
                new WorldInteraction("Meal", () => Vector3.left, () => ++meals == 1));
            Assert.That(interactions.PromptAt(Vector3.zero), Is.EqualTo("Egg"));
            egg = null;
            Assert.That(interactions.TryExecute(Vector3.right * 2), Is.EqualTo(InteractionOutcome.NoTarget));
            Assert.That(interactions.TryExecute(Vector3.zero), Is.EqualTo(InteractionOutcome.Completed));
            Assert.That(eggs, Is.Zero);
            Assert.That(meals, Is.EqualTo(1));
        }

        [Test]
        public void BlockedOrRejectedClosestTargetDoesNotExecuteTheNextAction()
        {
            bool blocked = true;
            int calls = 0;
            var interactions = new NearbyInteractions(2, (_, _) => blocked,
                new WorldInteraction("First", () => Vector3.up, () => { calls++; return false; }),
                new WorldInteraction("Second", () => Vector3.right * 2, () => throw new AssertionException("Unexpected fallback")));
            Assert.That(interactions.PromptAt(Vector3.zero), Is.Null);
            Assert.That(interactions.TryExecute(Vector3.zero), Is.EqualTo(InteractionOutcome.Blocked));
            Assert.That(calls, Is.Zero);
            blocked = false;
            Assert.That(interactions.TryExecute(Vector3.zero), Is.EqualTo(InteractionOutcome.Rejected));
            Assert.That(calls, Is.EqualTo(1));
        }
    }
}
