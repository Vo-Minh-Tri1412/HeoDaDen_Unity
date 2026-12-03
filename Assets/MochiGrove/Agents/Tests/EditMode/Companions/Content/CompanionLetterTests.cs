using System;
using System.Collections.Generic;
using MochiGrove.Agents.Runtime.Companions.Content;
using MochiGrove.Agents.Runtime.Letters;
using MochiGrove.Agents.Tests.EditMode.Letters;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using NUnit.Framework;
using static MochiGrove.Agents.Tests.EditMode.Letters.LetterTestWorld;

namespace MochiGrove.Agents.Tests.EditMode.Companions.Content
{
    public sealed class CompanionLetterTests
    {
        [Test]
        public void DelayedKnowledgeUsesKnownDayAndRejectsOldIncarnation()
        {
            var world = new LetterTestWorld();
            var letters = world.Content(Storylet("late", LetterConditionKind.Event, "observed"));
            var late = new JournalFact("attempt", "late", Tabby, "observed", "forest", 9, 10);
            var stale = new JournalFact("attempt", "stale", new SubjectRef(SubjectKind.Agent, "tabby", 0),
                "observed", "forest", 9, 9);
            Assert.That(letters.Record(stale, 9), Is.EqualTo(LetterWriteResult.Rejected));
            Assert.That(letters.Record(late, 9), Is.EqualTo(LetterWriteResult.Rejected));
            Assert.That(letters.Record(late, 10), Is.EqualTo(LetterWriteResult.Accepted));
            Assert.That(letters.Record(late, 10), Is.EqualTo(LetterWriteResult.AlreadyApplied));
            Assert.That(letters.CloseDay(new LetterDay(1, 0, 10, 12), 10, true, out var dayOne), Is.EqualTo(LetterWriteResult.Accepted));
            Assert.That(dayOne, Is.Null);
            Assert.That(letters.CloseDay(new LetterDay(2, 10, 20, 22), 20, true, out var dayTwo), Is.EqualTo(LetterWriteResult.Accepted));
            Assert.That(dayTwo.SourceFactId, Is.EqualTo("late"));
        }

        [Test]
        public void SealedContextRanksSameEntryBeforeOrdinalTieAndUnknownNegationNeverPasses()
        {
            var world = new LetterTestWorld();
            var sight = new LetterCondition(LetterConditionKind.Event, "sight");
            var forest = new LetterCondition(LetterConditionKind.EventPlace, "forest");
            var affection = new LetterCondition(LetterConditionKind.Affinity, 50, 60);
            var letterA = new LetterStorylet("a", 1, "test.letter", new[] { new[] { sight, forest, affection } });
            var letterB = new LetterStorylet("b", 1, "test.letter", new[] { new[] { sight, forest, affection } });
            var generic = Storylet("0", LetterConditionKind.Event, "sight");
            var unknown = new LetterStorylet("unknown", 1, "test.letter",
                new[] { new[] { new LetterCondition(LetterConditionKind.Mission, "mission", true) } }, priority: 100);
            var letters = world.Content(generic, letterB, unknown, letterA);
            letters.Record(Fact("forest", "travel", "forest", 4), 4);
            letters.Record(Fact("road", "sight", "road", 5), 5);
            letters.Record(Fact("first", "sight", "forest", 6), 6);
            letters.Record(Fact("second", "sight", "forest", 6), 6);
            Assert.That(letters.CloseDay(new LetterDay(1, 0, 10, 20, affinity: 55), 10, false, out _),
                Is.EqualTo(LetterWriteResult.Deferred));
            var restored = letters.ForkCheckpoint(world);
            Assert.That(restored.CloseDay(new LetterDay(1, 0, 10, 20, affinity: 10), 11, true, out var letter),
                Is.EqualTo(LetterWriteResult.Accepted));
            Assert.That(letter.StoryletId, Is.EqualTo("a"));
            Assert.That(letter.SourceFactId, Is.EqualTo("first"));
            Assert.That(restored.CloseDay(new LetterDay(1, 0, 10, 20), 12, true, out var existing),
                Is.EqualTo(LetterWriteResult.AlreadyApplied));
            Assert.That(existing, Is.SameAs(letter));

            var unmatched = world.Content(letterA, generic);
            unmatched.Record(Fact("forest", "travel", "forest", 4), 4);
            unmatched.Record(Fact("road", "sight", "road", 5), 5);
            unmatched.CloseDay(new LetterDay(1, 0, 10, 20, affinity: 55), 10, true, out var fallback);
            Assert.That(fallback.StoryletId, Is.EqualTo("0"));
        }

        [Test]
        public void OnceAndCooldownStartAtPackagingAndCompositionEndsAtDeadline()
        {
            var world = new LetterTestWorld();
            var letters = world.Content(new LetterStorylet("one", 1, "test.letter", priority: 30, once: true),
                new LetterStorylet("repeat", 1, "test.letter", cooldownDays: 1));
            var chosen = new List<string>();
            letters.Committed += fact => chosen.Add(fact.StoryletId);
            Assert.That(letters.CloseDay(new LetterDay(0, 0, 10, 12), 12, true, out var expired), Is.EqualTo(LetterWriteResult.Accepted));
            Assert.That(expired, Is.Null);
            for (int day = 1; day <= 4; day++)
                letters.CloseDay(new LetterDay(day, day * 10, day * 10 + 10, day * 10 + 12), day * 10 + 10, true, out _);
            Assert.That(chosen, Is.EqualTo(new[] { "one", "repeat", "repeat" }));
        }

        [TestCase(true, LetterMediaKind.LiveSnapshot)]
        [TestCase(false, LetterMediaKind.AuthoredImage)]
        public void SnapshotIsRequestedOnlyAtTheOccurrenceAndFreezesWithFallback(bool ready, LetterMediaKind expected)
        {
            var world = new LetterTestWorld { CaptureReady = ready };
            var slot = new LetterMediaSlot(new LetterAttachment("snap", LetterMediaKind.LiveSnapshot, "profile"),
                required: true, fallbackImageId: "placeholder");
            var letters = world.Content(new LetterStorylet("photo", 1, "test.letter", media: new[] { slot }));
            var fact = Fact("event", "sight", "forest", 5);
            letters.Record(fact, 5);
            Assert.That(letters.RequestCapture("event", "sight", "profile", 0, 6), Is.False);
            Assert.That(letters.RequestCapture("event", "sight", "profile", 0, 5), Is.True);
            Assert.That(letters.RequestCapture("event", "sight", "profile", 0, 5), Is.True);
            Assert.That(world.Captures, Has.Count.EqualTo(1));
            Assert.That(world.Captures[0].EventTick, Is.EqualTo(5));
            letters.ForkCheckpoint(world).CloseDay(new LetterDay(0, 0, 10, 12), 10, true, out var letter);
            Assert.That(letter.Attachments[0].Kind, Is.EqualTo(expected));
            world.CaptureReady = !ready;
            Assert.That(letter.Attachments[0].Kind, Is.EqualTo(expected));
        }

        [Test]
        public void WriterRoomTemplateRequiresAllDayEventsAndImportsAttachmentAndReplyRows()
        {
            const string markdown = @"---
kind: tabby-letter
status: nháp
role: Mèo mướp
id: fixture
placeType: forest
dayEvents:
  - sight
  - travel
affinity: 40–60
health:
mission:
conditions: []
imageAttachments:
  - snapshot:fixture
clipAttachments: []
---

# TODO(author)

## Nội dung thư

TODO(author)

## Tin đính kèm trên bản đồ

| Mã tin | Nội dung hiện cho người chơi | Nguồn hoặc độ chắc chắn |
| --- | --- | --- |
| claim | TODO(author) | TODO(author) |

## Hồi âm của người chơi

| Mã hồi âm | Lời hồi âm | Điều kiện hiện | Gợi ý hệ quả |
| --- | --- | --- | --- |
| option | TODO(author) | check | policy |
";
            var world = new LetterTestWorld();
            Assert.Throws<FormatException>(() => WriterRoomLetterReader.Read(markdown, 1, world));
            var storylet = WriterRoomLetterReader.Read(markdown, 1, world, preview: true);

            var incomplete = world.Content(storylet);
            incomplete.Record(Fact("s", "sight", "forest", 5), 5);
            incomplete.CloseDay(new LetterDay(0, 0, 10, 12, affinity: 50), 10, true, out var noLetter);
            Assert.That(noLetter, Is.Null);

            var complete = world.Content(storylet);
            complete.Record(Fact("s", "sight", "forest", 5), 5);
            complete.Record(Fact("t", "travel", "road", 6), 6);
            complete.CloseDay(new LetterDay(0, 0, 10, 12, affinity: 50), 10, true, out var letter);
            Assert.That(letter.TextKey, Is.EqualTo("letter.fixture"));
            Assert.That(letter.Payload.Claims[0].ClaimId, Is.EqualTo("claim"));
            Assert.That(storylet.Media[0].Attachment.Kind, Is.EqualTo(LetterMediaKind.LiveSnapshot));
            Assert.That(letter.Choices[0].PolicyId, Is.EqualTo("policy"));
        }

        private static JournalFact Fact(string id, string kind, string place, long tick) =>
            new("attempt", id, Tabby, kind, place, tick, tick, Point(1));

        private static LetterStorylet Storylet(string id, LetterConditionKind kind, string value) =>
            new(id, 1, "letter." + id, new[] { new[] { new LetterCondition(kind, value) } });
    }
}
