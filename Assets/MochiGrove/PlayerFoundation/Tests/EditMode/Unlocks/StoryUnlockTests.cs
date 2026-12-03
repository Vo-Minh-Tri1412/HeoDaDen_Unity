using System;
using System.IO;
using MochiGrove.PlayerFoundation.Runtime.Unlocks;
using NUnit.Framework;

namespace MochiGrove.PlayerFoundation.Tests.EditMode.Unlocks
{
    public sealed class StoryUnlockTests
    {
        private static readonly string[] Palette = { "fire", "ice", "water", "earth", "wind", "light", "dark" };
        private static readonly string[] Abilities = { "scout-orb", "cloak" };

        [Test]
        public void CommittedStoryAndQuestEventsUnlockOnlyTheirAuthoredSets()
        {
            var unlocks = new StoryUnlocks(StoryProfile(), Palette, Abilities);
            Assert.That(unlocks.HasElement("fire"), Is.True);
            Assert.That(unlocks.HasElement("dark"), Is.False);
            Assert.That(unlocks.HasAbility("scout-orb"), Is.False);
            Assert.That(unlocks.TryGrant("unrelated"), Is.False);
            Assert.That(unlocks.TryGrant("opening-lesson"), Is.True);
            Assert.That(unlocks.HasElement("dark"), Is.True);
            Assert.That(unlocks.HasAbility("scout-orb"), Is.True);
            Assert.That(unlocks.HasAbility("cloak"), Is.True);
            Assert.That(unlocks.TryGrant("opening-lesson"), Is.False);
            Assert.That(unlocks.HasElement("water"), Is.False);
            Assert.That(unlocks.TryGrant("later-quest"), Is.True);
            Assert.That(unlocks.HasElement("water"), Is.True);
            Assert.That(unlocks.HasElement("light"), Is.False);
        }

        [Test]
        public void SaveRestoresLearnedRightsWithoutGrantingTheRestOfThePalette()
        {
            var profile = StoryProfile();
            var unlocks = new StoryUnlocks(profile, Palette, Abilities);
            unlocks.TryGrant("opening-lesson");
            var saved = unlocks.Capture();
            unlocks.TryGrant("later-quest");
            var restored = new StoryUnlocks(profile, Palette, Abilities, saved);

            Assert.That(restored.HasAbility("cloak"), Is.True);
            Assert.That(restored.HasElement("dark"), Is.True);
            Assert.That(restored.HasElement("water"), Is.False);
            Assert.That(restored.TryGrant("opening-lesson"), Is.False);
            Assert.That(() => new StoryUnlocks(StoryUnlockProfile.Sandbox("other"), Palette, Abilities, saved),
                Throws.TypeOf<InvalidDataException>());
        }

        [Test]
        public void SandboxStartsWithEveryElementAndRegisteredAbility()
        {
            var unlocks = new StoryUnlocks(StoryUnlockProfile.Sandbox("sandbox"), Palette, Abilities);
            Assert.That(Array.TrueForAll(Palette, unlocks.HasElement), Is.True);
            Assert.That(Array.TrueForAll(Abilities, unlocks.HasAbility), Is.True);
            Assert.That(unlocks.HasElement("none"), Is.False);
        }

        [Test]
        public void InvalidGrantOrPersistedIdIsRejectedWhenBindingTheCatalogue()
        {
            var invalid = new StoryUnlockProfile("story", null, new[]
            {
                new StoryUnlockGrant("lesson", new StoryUnlockSet(new[] { "unknown" }))
            });
            Assert.That(() => new StoryUnlocks(invalid, Palette, Abilities), Throws.TypeOf<ArgumentException>());

            var saved = new StoryUnlocks(StoryProfile(), Palette, Abilities).Capture();
            saved.abilityIds = new[] { "unknown" };
            Assert.That(() => new StoryUnlocks(StoryProfile(), Palette, Abilities, saved), Throws.TypeOf<InvalidDataException>());
        }

        private static StoryUnlockProfile StoryProfile()
        {
            // TODO(author) Fixture order and grants only. Chapter 2 progression is authored separately.
            return new StoryUnlockProfile("chapter", new StoryUnlockSet(new[] { "fire" }), new[]
            {
                new StoryUnlockGrant("opening-lesson", new StoryUnlockSet(new[] { "dark" }, Abilities)),
                new StoryUnlockGrant("later-quest", new StoryUnlockSet(new[] { "water" }))
            });
        }
    }
}
