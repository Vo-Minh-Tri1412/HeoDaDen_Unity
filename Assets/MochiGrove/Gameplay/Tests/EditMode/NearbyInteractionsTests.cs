using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Interaction;
using MochiGrove.Gameplay.Runtime.Localization;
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
                new WorldInteraction("pickup.egg", "interact.pickup_egg", () => egg, () => ++eggs == 1),
                new WorldInteraction("pickup.meal", "interact.pickup_meal", () => Vector3.left, () => ++meals == 1));
            Assert.That(interactions.PromptAt(Vector3.zero), Is.EqualTo("interact.pickup_egg"));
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
                new WorldInteraction("first", "interact.first", () => Vector3.up, () => { calls++; return false; }),
                new WorldInteraction("second", "interact.second", () => Vector3.right * 2, () => throw new AssertionException("Unexpected fallback")));
            Assert.That(interactions.PromptAt(Vector3.zero), Is.Null);
            Assert.That(interactions.TryExecute(Vector3.zero), Is.EqualTo(InteractionOutcome.Blocked));
            Assert.That(calls, Is.Zero);
            blocked = false;
            Assert.That(interactions.TryExecute(Vector3.zero), Is.EqualTo(InteractionOutcome.Rejected));
            Assert.That(calls, Is.EqualTo(1));
        }

        [Test]
        public void TargetSelectionPrefersWhatThePlayerLooksAtOverCloserBehindTarget()
        {
            int ahead = 0, behind = 0;
            var interactions = new NearbyInteractions(3, (_, _) => false,
                new WorldInteraction("behind", "interact.behind", () => Vector3.back * 0.9f, () => ++behind == 1),
                new WorldInteraction("ahead", "interact.ahead", () => Vector3.forward * 1.4f, () => ++ahead == 1));

            var target = interactions.TargetAt(Vector3.zero, Vector3.forward);
            Assert.That(target, Is.Not.Null);
            Assert.That(target.VerbId, Is.EqualTo("ahead"));
            Assert.That(interactions.TryExecute(Vector3.zero, Vector3.forward), Is.EqualTo(InteractionOutcome.Completed));
            Assert.That(ahead, Is.EqualTo(1));
            Assert.That(behind, Is.Zero);
        }

        [Test]
        public void PromptUsesBindingDisplayLocalizedTextAndOptionalHintData()
        {
            bool chilled = true;
            var strings = new StringTable(new[]
            {
                new KeyValuePair<string, string>("interact.pickup_egg", "Pick up egg"),
                new KeyValuePair<string, string>("interact.hint.chilled_scent", "chilled · faint scent"),
                new KeyValuePair<string, string>("interact.push_prop", "Push {0}")
            });
            var interactions = new NearbyInteractions(3, (_, _) => false,
                new WorldInteraction("pickup.egg", "interact.pickup_egg", () => Vector3.forward, () => true,
                    hintKey: () => chilled ? "interact.hint.chilled_scent" : null),
                new WorldInteraction("push.prop", "interact.push_prop", () => Vector3.right * 2, () => true,
                    promptArg: () => "Crate"));

            Assert.That(interactions.PromptAt(Vector3.zero, Vector3.forward, "E", strings),
                Is.EqualTo("E Pick up egg (chilled · faint scent)"));
            chilled = false;
            Assert.That(interactions.PromptAt(Vector3.zero, Vector3.forward, "F", strings),
                Is.EqualTo("F Pick up egg"));
            Assert.That(interactions.PromptAt(Vector3.right * 2, Vector3.right, "E", strings),
                Is.EqualTo("E Push Crate"));
        }

        [Test]
        public void StringTableFromJsonFallsBackToMissingKey()
        {
            var table = StringTable.FromJson("{\"entries\":[{\"id\":\"hello\",\"text\":\"Hello {0}\"}]}");
            Assert.That(table.Format("hello", "World"), Is.EqualTo("Hello World"));
            Assert.That(table.Get("missing.key"), Is.EqualTo("missing.key"));
        }
    }
}
