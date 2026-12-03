using System.Linq;
using MochiGrove.Agents.Runtime.Companions.Content;
using MochiGrove.Agents.Runtime.Letters;
using NUnit.Framework;
using static MochiGrove.Agents.Tests.EditMode.Letters.LetterTestWorld;

namespace MochiGrove.Agents.Tests.EditMode.Letters
{
    public sealed class AuthoredLetterMediaTests
    {
        [Test]
        public void DelayedJournalFactSelectsItsAuthoredPanelAndClipWithoutEventCapture()
        {
            // TODO(author) Fixture IDs and captions represent writer-selected resources.
            var panels = new LetterStorylet("specific", 2, "test.letter",
                new[] { new[] { new LetterCondition(LetterConditionKind.Event, "recollection") } }, new[]
                {
                    new LetterMediaSlot(new LetterAttachment("panel", LetterMediaKind.AuthoredImage, "comic", "test.caption")),
                    new LetterMediaSlot(new LetterAttachment("clip", LetterMediaKind.AuthoredClip, "flashback"))
                });
            var plain = new LetterStorylet("plain", 1, "test.plain");
            var letters = AuthoredLetterMedia.CreateCorrespondence("attempt", Tabby, Tuxedo, new[] { plain, panels },
                30, (kind, id) => (kind, id) is (LetterMediaKind.AuthoredImage, "comic") or (LetterMediaKind.AuthoredClip, "flashback"));

            Assert.That(letters.Record(new JournalFact("attempt", "fact", Tabby, "recollection", "forest", 3, 5), 5),
                Is.EqualTo(LetterWriteResult.Accepted));
            Assert.That(letters.CloseDay(new LetterDay(0, 0, 10, 12), 10, true, out var chosen),
                Is.EqualTo(LetterWriteResult.Accepted));
            Assert.That(chosen.StoryletId, Is.EqualTo("specific"));
            Assert.That(chosen.Attachments.Select(item => item.MediaId), Is.EqualTo(new[] { "comic", "flashback" }));
            Assert.That(chosen.Attachments[0].CaptionKey, Is.EqualTo("test.caption"));

            letters.CloseDay(new LetterDay(1, 10, 20, 22), 20, true, out var later);
            Assert.That(later.StoryletId, Is.EqualTo("plain"));
            Assert.That(later.Attachments, Is.Empty);
        }

        [Test]
        public void MissingArtUsesRegisteredIllustrationOrOmitsOptionalSlot()
        {
            var slots = new[]
            {
                new LetterMediaSlot(new LetterAttachment("legacy", LetterMediaKind.LiveSnapshot, "camera", "test.old"),
                    required: true, fallbackImageId: "legacy-illustration"),
                new LetterMediaSlot(new LetterAttachment("clip", LetterMediaKind.AuthoredClip, "missing-clip", "test.clip")),
                new LetterMediaSlot(new LetterAttachment("image", LetterMediaKind.AuthoredImage, "missing-optional"))
            };
            var letters = AuthoredLetterMedia.CreateCorrespondence("attempt", Tabby, Tuxedo,
                new[] { new LetterStorylet("day", 1, "test.letter", media: slots) }, 30,
                (kind, id) => kind == LetterMediaKind.LiveSnapshot
                    ? throw new AssertionException("Live snapshots must never reach media resolution.")
                    : id is "legacy-illustration" or "clip-illustration",
                (storylet, slot) => storylet == "day" && slot == "clip" ? "clip-illustration" : null);
            Assert.That(letters.RequestCapture("something", "event", "camera", 0, 5), Is.False);
            letters.CloseDay(new LetterDay(0, 0, 10, 12), 10, true, out var chosen);

            Assert.That(chosen.Attachments.Select(item => item.MediaId),
                Is.EqualTo(new[] { "legacy-illustration", "clip-illustration" }));
            Assert.That(chosen.Attachments.All(item => item.Kind == LetterMediaKind.AuthoredImage), Is.True);
            Assert.That(chosen.Attachments[1].CaptionKey, Is.EqualTo("test.clip"));
        }

        [Test]
        public void MissingRequiredIllustrationLeavesAnotherStoryletEligible()
        {
            var missing = new LetterStorylet("missing", 1, "test.letter", media: new[]
            {
                new LetterMediaSlot(new LetterAttachment("panel", LetterMediaKind.AuthoredImage, "missing-image"), required: true)
            }, priority: 80);
            var plain = new LetterStorylet("plain", 1, "test.plain");
            var letters = AuthoredLetterMedia.CreateCorrespondence("attempt", Tabby, Tuxedo, new[] { missing, plain },
                30, (_, _) => false, (_, _) => "missing-fallback");
            letters.CloseDay(new LetterDay(0, 0, 10, 12), 10, true, out var chosen);

            Assert.That(chosen.StoryletId, Is.EqualTo("plain"));
            Assert.That(chosen.Attachments, Is.Empty);
        }

        [TestCase(false, "panel,portrait")]
        [TestCase(true, "panel,illustration")]
        public void ClipFallbackSharesImageQuotaWithAuthoredPanels(bool required, string expected)
        {
            var storylet = new LetterStorylet("day", 1, "test.letter", media: new[]
            {
                new LetterMediaSlot(new LetterAttachment("panel", LetterMediaKind.AuthoredImage, "panel"), required: true),
                new LetterMediaSlot(new LetterAttachment("portrait", LetterMediaKind.AuthoredImage, "portrait")),
                new LetterMediaSlot(new LetterAttachment("clip", LetterMediaKind.AuthoredClip, "missing"), required)
            });
            var letters = AuthoredLetterMedia.CreateCorrespondence("attempt", Tabby, Tuxedo, new[] { storylet },
                30, (_, id) => id != "missing", (_, _) => "illustration");
            letters.CloseDay(new LetterDay(0, 0, 10, 12), 10, true, out var chosen);

            Assert.That(chosen.Attachments.Select(item => item.MediaId), Is.EqualTo(expected.Split(',')));
        }
    }
}
