using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using MochiGrove.Agents.Runtime.Companions.Content;
using MochiGrove.Agents.Runtime.Letters;
using MochiGrove.Agents.Runtime.Letters.Transport;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using NUnit.Framework;
using static MochiGrove.Agents.Tests.EditMode.Letters.LetterTestWorld;

namespace MochiGrove.Agents.Tests.EditMode.Letters
{
    public sealed class OrbLetterTests
    {
        [Test]
        public void InFlightCheckpointKeepsCarrierAndLetterHiddenUntilCanonicalReceipt()
        {
            var world = new LetterTestWorld();
            var content = world.Content(Storylet());
            var lane = world.Transit();
            var inbox = world.Inbox(content, lane);
            var message = QueueLetter(content, lane);
            lane.Step(10);
            lane.Step(11);
            lane.Step(12);
            Assert.That(lane.TryRead(message.MessageId, Tuxedo, out var flight), Is.True);
            Assert.That(flight.DisclosedPosition, Is.EqualTo(Point(1)));
            Assert.That(flight.EstimatedArrivalTick, Is.EqualTo(14));
            Assert.That(inbox.TryReadReceived(Tuxedo, message.MessageId, out _), Is.False);
            Assert.That(inbox.AcceptReceipt(new OrbReceipt(message, flight.DeliveryId, 11, 12)), Is.EqualTo(LetterWriteResult.Rejected));

            var restoredContent = content.ForkCheckpoint(world);
            var restoredLane = lane.ForkCheckpoint(world);
            var restoredInbox = inbox.ForkCheckpoint(restoredContent, restoredLane, world, (_, _, _, _) => LetterTruth.True, world.Choices.Add);
            world.RouteStatus = OrbRouteStatus.Unknown;
            restoredLane.Step(13);
            Assert.That(restoredLane.TryRead(message.MessageId, Tuxedo, out var unknown), Is.True);
            Assert.That(unknown.DisclosedPosition, Is.EqualTo(Point(1)));
            Assert.That(unknown.EstimatedArrivalTick, Is.Null);

            world.RouteStatus = OrbRouteStatus.Ready;
            world.TargetX = 2;
            restoredLane.Step(14);
            Assert.That(restoredLane.TryGetReceipt(message, out var receipt), Is.True);
            Assert.That(receipt.ReceivedTick, Is.EqualTo(14));
            Assert.That(receipt.DeliveryId, Is.EqualTo(flight.DeliveryId));
            Assert.That(restoredInbox.AcceptReceipt(receipt), Is.EqualTo(LetterWriteResult.Accepted));
            Assert.That(restoredInbox.TryReadReceived(Tuxedo, message.MessageId, out var letter), Is.True);
            Assert.That(letter.TextKey, Is.EqualTo("letter.fixture"));
            Assert.That(letter.IsRead, Is.False);
            Assert.That(restoredInbox.TryReadReceived(Tabby, message.MessageId, out _), Is.False);
        }

        [Test]
        public void ReceiptProjectionRetriesWithoutLeakingOrReplayAndKeepsClaimAge()
        {
            var world = new LetterTestWorld();
            var observation = new AgentEvidence("obs", AgentEvidenceKind.UnidentifiedSight, "patrol", new AgentId("tabby"),
                default, Point(1), 3, StimulusChannel.Sight, 0.7f, 4, 13);
            var authored = new LetterMapClaim("authored", "patrol", null, Point(8), 6, 0.3f);
            var content = world.Content(Storylet(claims: new[] { new StoryletMapClaim("observed"), new StoryletMapClaim("authored", authoredClaim: authored) }));
            content.Record(new JournalFact("attempt", "fact", Tabby, "observed", "forest", 4, 4, observation: observation), 4);
            var lane = world.Transit();
            var inbox = world.Inbox(content, lane);
            var message = QueueLetter(content, lane, new[] { observation });
            Run(lane, 10, 14);
            lane.TryGetReceipt(message, out var receipt);

            var wrongRevision = new OrbMessageRef("attempt", message.MessageId, Tabby, Tuxedo, OrbPurpose.Letter, 2);
            Assert.That(inbox.AcceptReceipt(new OrbReceipt(wrongRevision, receipt.DeliveryId, 11, 14)), Is.EqualTo(LetterWriteResult.Rejected));
            world.DeferKnowledge = true;
            Assert.That(inbox.AcceptReceipt(receipt), Is.EqualTo(LetterWriteResult.Deferred));
            Assert.That(inbox.TryReadReceived(Tuxedo, message.MessageId, out _), Is.False);
            world.DeferKnowledge = false;
            int signals = 0;
            inbox.LetterDelivered += _ => signals++;
            Assert.That(inbox.AcceptReceipt(receipt), Is.EqualTo(LetterWriteResult.Accepted));
            Assert.That(inbox.AcceptReceipt(receipt), Is.EqualTo(LetterWriteResult.AlreadyApplied));
            Assert.That(inbox.MarkRead(Tuxedo, message.MessageId), Is.True);
            var restored = inbox.ForkCheckpoint(content.ForkCheckpoint(world), lane.ForkCheckpoint(world), world,
                (_, _, _, _) => LetterTruth.True, world.Choices.Add);
            restored.LetterDelivered += _ => signals++;
            Assert.That(restored.AcceptReceipt(receipt), Is.EqualTo(LetterWriteResult.AlreadyApplied));
            Assert.That(signals, Is.EqualTo(1));
            Assert.That(restored.TryReadReceived(Tuxedo, message.MessageId, out var letter), Is.True);
            Assert.That(letter.IsRead, Is.True);
            var payload = world.Knowledge[message.MessageId];
            Assert.That(payload.Claims[0].ObservedTick, Is.EqualTo(4));
            Assert.That(payload.Claims[0].ObservationId, Is.EqualTo("obs"));
            Assert.That(payload.TacticalEvidence[0].ExpiresTick, Is.LessThan(receipt.ReceivedTick));
            Assert.That(payload.Claims[1].Point, Is.EqualTo(Point(8)));
            Assert.That(payload.Claims[1].ObservedTick, Is.Null);
        }

        [Test]
        public void TacticalWinsTiedDeadlineAndExpiryBeatsArrival()
        {
            var world = new LetterTestWorld();
            var lane = world.Transit(capacity: 2);
            var tactical = new OrbMessageRef("attempt", "tactical", Tabby, Tuxedo, OrbPurpose.Tactical, 1);
            var letter = new OrbMessageRef("attempt", "letter", Tabby, Tuxedo, OrbPurpose.Letter, 1);
            var reply = new OrbMessageRef("attempt", "reply", Tuxedo, Tabby, OrbPurpose.Reply, 1);
            var evidence = new AgentEvidence("obs", AgentEvidenceKind.UnidentifiedSight, "patrol", new AgentId("tabby"),
                default, Point(1), 3, StimulusChannel.Sight, 0.7f, 0, 4);
            Assert.That(lane.Queue(new OrbPayload(letter, 0, 4), 0), Is.EqualTo(LetterWriteResult.Accepted));
            Assert.That(lane.Queue(new OrbPayload(tactical, 0, 4, tacticalEvidence: new[] { evidence }), 0), Is.EqualTo(LetterWriteResult.Accepted));
            Assert.That(lane.Queue(new OrbPayload(reply, 0, 4), 0), Is.EqualTo(LetterWriteResult.Deferred));
            Assert.That(lane.Queue(new OrbPayload(new OrbMessageRef("attempt", "bad", Tabby, Tuxedo, OrbPurpose.Reply, 1), 0, 4), 0),
                Is.EqualTo(LetterWriteResult.Rejected));

            lane.Step(1);
            lane.TryRead("tactical", Tuxedo, out var active);
            lane.TryRead("letter", Tuxedo, out var queued);
            Assert.That(active.Status, Is.EqualTo(OrbTransitStatus.InTransit));
            Assert.That(queued.Status, Is.EqualTo(OrbTransitStatus.Queued));
            Run(lane, 2, 4);
            Assert.That(lane.TryGetReceipt(tactical, out _), Is.False);
            lane.TryRead("tactical", Tuxedo, out var lost);
            Assert.That(lost.Status, Is.EqualTo(OrbTransitStatus.Lost));
            Assert.That(lane.TryRead("letter", new SubjectRef(SubjectKind.Agent, "tuxedo", 2), out _), Is.False);
        }

        [Test]
        public void RouteChangeUpdatesEtaAndTheViewerCanLosePositionDisclosure()
        {
            var world = new LetterTestWorld { TargetX = 5 };
            var lane = world.Transit();
            var message = QueueLetter(world.Content(Storylet()), lane);
            Run(lane, 10, 13);
            lane.TryRead(message.MessageId, Tuxedo, out var before);
            Assert.That(before.EstimatedArrivalTick, Is.EqualTo(16));
            Assert.That(before.DisclosedPosition, Is.EqualTo(Point(2)));

            world.DetourX = 0;
            lane.Step(14);
            lane.TryRead(message.MessageId, Tuxedo, out var detour);
            Assert.That(detour.DisclosedPosition, Is.EqualTo(Point(1)));
            Assert.That(detour.EstimatedArrivalTick, Is.EqualTo(20));
            world.Disclose = false;
            lane.TryRead(message.MessageId, Tuxedo, out var redacted);
            Assert.That(redacted.DisclosedPosition, Is.Null);
            Assert.That(lane.TryGetReceipt(message, out _), Is.False);
        }

        [Test]
        public void ReplyFreezesShareRetriesLostFlightAndCreatesOneKnownChoiceAtReceipt()
        {
            var world = new LetterTestWorld();
            var choice = new LetterReplyChoice("share", "letter.reply.fixture", "eligible", "policy", new[] { "patrol" });
            var content = world.Content(Storylet(new[] { choice }));
            var lane = world.Transit();
            var inbox = world.Inbox(content, lane);
            var letter = QueueLetter(content, lane);
            Run(lane, 10, 14);
            lane.TryGetReceipt(letter, out var letterReceipt);
            inbox.AcceptReceipt(letterReceipt);

            world.Condition = LetterTruth.Unknown;
            Assert.That(inbox.ReadReplyChoices(Tuxedo, letter.MessageId, 14), Is.Empty);
            Assert.That(inbox.SubmitReply(Tuxedo, letter.MessageId, 1, "share", new[] { "memory" }, 14, out _), Is.EqualTo(LetterWriteResult.Rejected));
            world.Condition = LetterTruth.True;
            Assert.That(inbox.ReadReplyChoices(Tuxedo, letter.MessageId, 14).Count, Is.EqualTo(1));
            world.AllowSharing = false;
            Assert.That(inbox.SubmitReply(Tuxedo, letter.MessageId, 1, "share", new[] { "memory" }, 14, out _), Is.EqualTo(LetterWriteResult.Rejected));
            world.AllowSharing = true;
            Assert.That(inbox.SubmitReply(Tuxedo, letter.MessageId, 1, "share", new[] { "memory" }, 14, out var reply), Is.EqualTo(LetterWriteResult.Accepted));
            lane.Step(15);
            Assert.That(inbox.TryReadReply(Tuxedo, letter.MessageId, out _, out bool delivered), Is.True);
            Assert.That(delivered, Is.False);
            lane.TryRead(reply.MessageId, Tuxedo, out var first);
            world.RouteStatus = OrbRouteStatus.CarrierLost;
            lane.Step(16);
            Assert.That(world.Choices, Is.Empty);
            Assert.That(inbox.SubmitReply(Tuxedo, letter.MessageId, 1, "share", new[] { "changed" }, 16, out _), Is.EqualTo(LetterWriteResult.Rejected));
            Assert.That(inbox.SubmitReply(Tuxedo, letter.MessageId, 1, "share", new[] { "memory" }, 16, out var retry), Is.EqualTo(LetterWriteResult.Accepted));
            Assert.That(retry, Is.EqualTo(reply));
            world.RouteStatus = OrbRouteStatus.Ready;
            Run(lane, 17, 20);
            Assert.That(lane.TryGetReceipt(reply, out var receipt), Is.True);
            Assert.That(receipt.DeliveryId, Is.Not.EqualTo(first.DeliveryId));

            Assert.That(inbox.AcceptReceipt(receipt), Is.EqualTo(LetterWriteResult.Accepted));
            Assert.That(inbox.AcceptReceipt(receipt), Is.EqualTo(LetterWriteResult.AlreadyApplied));
            Assert.That(inbox.TryReadReply(Tuxedo, letter.MessageId, out _, out delivered), Is.True);
            Assert.That(delivered, Is.True);
            Assert.That(world.Choices, Has.Count.EqualTo(1));
            Assert.That(world.Choices[0].IncidentId, Is.EqualTo(letter.MessageId));
            Assert.That(world.Choices[0].Observer, Is.EqualTo(new AgentId("tabby")));
            Assert.That(world.Choices[0].Tick, Is.EqualTo(receipt.ReceivedTick));
            Assert.That(world.Knowledge[reply.MessageId].Claims[0].ClaimId, Is.EqualTo("memory"));
        }

        private static LetterStorylet Storylet(IEnumerable<LetterReplyChoice> choices = null, IEnumerable<StoryletMapClaim> claims = null) =>
            new("fixture", 1, "letter.fixture", choices: choices, claims: claims);

        private static OrbMessageRef QueueLetter(CompanionLetters content, IOrbDelivery lane, IEnumerable<AgentEvidence> evidence = null)
        {
            Assert.That(content.CloseDay(new LetterDay(1, 0, 10, 20), 10, true, out var letter, evidence),
                Is.EqualTo(LetterWriteResult.Accepted));
            Assert.That(lane.Queue(letter.Payload, 10), Is.EqualTo(LetterWriteResult.Accepted));
            return letter.Payload.Message;
        }

        private static void Run(OrbTransitLane lane, long from, long to)
        {
            for (long tick = from; tick <= to; tick++)
                lane.Step(tick);
        }
    }
}
