using System;
using System.Collections.Generic;
using System.Linq;
using MochiGrove.Agents.Runtime.Companions.Content;
using MochiGrove.Agents.Runtime.Contracts.Companions;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Agents.Runtime.Letters
{
    public sealed class LetterInbox
    {
        private readonly CompanionLetters content;
        private readonly IOrbDelivery delivery;
        private readonly ILetterKnowledge knowledge;
        private readonly Func<SubjectRef, string, string, long, LetterTruth> evaluateReply;
        private readonly Action<KnownChoice> recordKnownChoice;
        private readonly int replyLifetimeTicks;
        private readonly Dictionary<string, LetterRead> received = new(StringComparer.Ordinal);
        private readonly Dictionary<string, LetterReply> replies = new(StringComparer.Ordinal);
        private readonly HashSet<string> deliveredReplies = new(StringComparer.Ordinal);
        private bool projecting;

        public event Action<LetterRead> LetterDelivered;
        public event Action<LetterReply, OrbReceipt> ReplyDelivered;

        // The registered Companion adapter validates KnownChoice against the committed receipt and applies its own policy.
        public LetterInbox(CompanionLetters content, IOrbDelivery delivery, ILetterKnowledge knowledge,
            Func<SubjectRef, string, string, long, LetterTruth> evaluateReply, Action<KnownChoice> recordKnownChoice,
            int replyLifetimeTicks)
        {
            this.content = content ?? throw new ArgumentNullException(nameof(content));
            this.delivery = delivery ?? throw new ArgumentNullException(nameof(delivery));
            this.knowledge = knowledge ?? throw new ArgumentNullException(nameof(knowledge));
            this.evaluateReply = evaluateReply ?? throw new ArgumentNullException(nameof(evaluateReply));
            this.recordKnownChoice = recordKnownChoice ?? throw new ArgumentNullException(nameof(recordKnownChoice));
            this.replyLifetimeTicks = replyLifetimeTicks > 0 ? replyLifetimeTicks :
                throw new ArgumentOutOfRangeException(nameof(replyLifetimeTicks));
        }

        public LetterWriteResult AcceptReceipt(in OrbReceipt input)
        {
            if (projecting)
                return LetterWriteResult.Deferred;
            if (!delivery.TryGetReceipt(input.Message, out var receipt) || !input.Message.Equals(receipt.Message) ||
                !InformationReadings.HasId(receipt.DeliveryId) || input.DeliveryId != receipt.DeliveryId ||
                input.ReceivedTick != receipt.ReceivedTick || input.SentTick != receipt.SentTick ||
                receipt.SentTick < 0 || receipt.ReceivedTick < receipt.SentTick)
                return LetterWriteResult.Rejected;

            projecting = true;
            try
            {
                return receipt.Message.Purpose switch
                {
                    OrbPurpose.Letter => AcceptLetter(receipt),
                    OrbPurpose.Reply => AcceptReply(receipt),
                    _ => LetterWriteResult.Rejected
                };
            }
            finally
            {
                projecting = false;
            }
        }

        public bool TryReadReceived(in SubjectRef recipient, string letterId, out LetterRead letter)
        {
            if (letterId != null && received.TryGetValue(letterId, out letter) &&
                letter.Receipt.Message.Recipient.Equals(recipient))
                return true;
            letter = default;
            return false;
        }

        public bool MarkRead(in SubjectRef recipient, string letterId)
        {
            if (!TryReadReceived(recipient, letterId, out var letter))
                return false;
            received[letterId] = new LetterRead(letter.Content, letter.Receipt, true);
            return true;
        }

        public IReadOnlyList<(string Id, string TextKey)> ReadReplyChoices(in SubjectRef sender, string letterId, long tick)
        {
            if (!TryReadReceived(sender, letterId, out var letter) || tick < letter.Receipt.ReceivedTick ||
                tick >= InformationReadings.AddTicks(letter.Receipt.ReceivedTick, replyLifetimeTicks) ||
                replies.ContainsKey(ReplyId(letterId)))
                return Array.Empty<(string, string)>();

            var player = sender;
            return letter.Content.Choices.Where(choice => ChoiceAvailable(choice, player, letterId, tick))
                .Select(choice => (choice.Id, choice.TextKey)).ToArray();
        }

        public bool TryReadReply(in SubjectRef sender, string letterId, out OrbMessageRef message, out bool delivered)
        {
            message = default;
            delivered = false;
            if (!TryReadReceived(sender, letterId, out _) || !replies.TryGetValue(ReplyId(letterId), out var reply))
                return false;

            message = reply.Payload.Message;
            delivered = deliveredReplies.Contains(message.MessageId);
            return true;
        }

        public LetterWriteResult SubmitReply(in SubjectRef sender, string letterId, int revision,
            string choiceId, IReadOnlyList<string> sharedEntries, long tick, out OrbMessageRef message)
        {
            message = default;
            if (!TryReadReceived(sender, letterId, out var letter) || revision != letter.Receipt.Message.Revision ||
                tick < letter.Receipt.ReceivedTick ||
                tick >= InformationReadings.AddTicks(letter.Receipt.ReceivedTick, replyLifetimeTicks) ||
                sharedEntries == null || sharedEntries.Count > 2 ||
                !InformationReadings.HasId(choiceId))
                return LetterWriteResult.Rejected;

            var entries = sharedEntries.ToArray();
            if (entries.Any(entry => !InformationReadings.HasId(entry)) ||
                entries.Distinct(StringComparer.Ordinal).Count() != entries.Length)
                return LetterWriteResult.Rejected;

            Array.Sort(entries, StringComparer.Ordinal);
            string replyId = ReplyId(letterId);
            if (replies.TryGetValue(replyId, out var previous))
            {
                if (previous.Choice.Id != choiceId || !previous.EntryIds.SequenceEqual(entries))
                    return LetterWriteResult.Rejected;
                message = previous.Payload.Message;
                return deliveredReplies.Contains(replyId) ? LetterWriteResult.AlreadyApplied : delivery.Queue(previous.Payload, tick);
            }

            var choice = letter.Content.Choices.FirstOrDefault(option => option.Id == choiceId);
            if (choice == null || !ChoiceAvailable(choice, sender, letterId, tick))
                return LetterWriteResult.Rejected;

            var recipient = letter.Receipt.Message.Sender;
            IReadOnlyList<LetterMapClaim> claims = Array.Empty<LetterMapClaim>();
            if (entries.Length > 0 && (choice.ShareKinds.Count == 0 ||
                !knowledge.TryFreeze(sender, recipient, choice.ShareKinds, entries, tick, out claims) ||
                claims == null || claims.Count != entries.Length ||
                claims.Any(claim => claim == null || !choice.ShareKinds.Contains(claim.KindId))))
                return LetterWriteResult.Rejected;

            var candidate = new OrbMessageRef(letter.Receipt.Message.AttemptId, replyId, sender, recipient, OrbPurpose.Reply, revision);
            long expires = InformationReadings.AddTicks(letter.Receipt.ReceivedTick, replyLifetimeTicks);
            if (expires <= tick)
                return LetterWriteResult.Rejected;
            var payload = new OrbPayload(candidate, tick, expires, claims);
            var result = delivery.Queue(payload, tick);
            if (result == LetterWriteResult.Accepted)
            {
                replies.Add(replyId, new LetterReply(letterId, choice, payload, entries));
                message = candidate;
            }
            return result;
        }

        public LetterInbox ForkCheckpoint(CompanionLetters restoredContent, IOrbDelivery restoredDelivery,
            ILetterKnowledge restoredKnowledge, Func<SubjectRef, string, string, long, LetterTruth> restoredConditions,
            Action<KnownChoice> restoredChoices)
        {
            if (projecting)
                throw new InvalidOperationException("Checkpoint at a committed boundary.");
            var copy = new LetterInbox(restoredContent, restoredDelivery, restoredKnowledge, restoredConditions,
                restoredChoices, replyLifetimeTicks);
            foreach (var pair in received) copy.received.Add(pair.Key, pair.Value);
            foreach (var pair in replies) copy.replies.Add(pair.Key, pair.Value);
            copy.deliveredReplies.UnionWith(deliveredReplies);
            return copy;
        }

        private LetterWriteResult AcceptLetter(in OrbReceipt receipt)
        {
            string id = receipt.Message.MessageId;
            if (!content.TryReadContent(receipt.Message, out var letter) || !MatchesPayload(receipt, letter.Payload))
                return LetterWriteResult.Rejected;
            if (received.ContainsKey(id))
                return LetterWriteResult.AlreadyApplied;
            var result = knowledge.Apply(receipt, letter.Payload);
            if (result != LetterWriteResult.Accepted && result != LetterWriteResult.AlreadyApplied)
                return result;
            var read = new LetterRead(letter, receipt, false);
            received.Add(id, read);
            LetterDelivered?.Invoke(read);
            return LetterWriteResult.Accepted;
        }

        private LetterWriteResult AcceptReply(in OrbReceipt receipt)
        {
            string id = receipt.Message.MessageId;
            if (id == null || !replies.TryGetValue(id, out var reply) || !MatchesPayload(receipt, reply.Payload))
                return LetterWriteResult.Rejected;
            if (deliveredReplies.Contains(id))
                return LetterWriteResult.AlreadyApplied;

            var result = knowledge.Apply(receipt, reply.Payload);
            if (result != LetterWriteResult.Accepted && result != LetterWriteResult.AlreadyApplied)
                return result;

            if (reply.Choice.PolicyId != null)
            {
                var choice = new KnownChoice(reply.LetterId, id + ":" + receipt.DeliveryId, reply.Choice.PolicyId,
                    new AgentId(receipt.Message.Sender.InstanceId), new AgentId(receipt.Message.Recipient.InstanceId),
                    receipt.ReceivedTick);
                recordKnownChoice(choice);
            }

            deliveredReplies.Add(id);
            ReplyDelivered?.Invoke(reply, receipt);
            return LetterWriteResult.Accepted;
        }

        private static bool MatchesPayload(in OrbReceipt receipt, OrbPayload payload) =>
            receipt.Message.Equals(payload.Message) && receipt.SentTick >= payload.CreatedTick &&
            receipt.ReceivedTick < payload.ExpiresTick;

        private bool ChoiceAvailable(LetterReplyChoice choice, in SubjectRef sender, string letterId, long tick) =>
            choice.ConditionId == null || evaluateReply(sender, letterId, choice.ConditionId, tick) == LetterTruth.True;

        private static string ReplyId(string letterId) => "reply:" + letterId;
    }
}
