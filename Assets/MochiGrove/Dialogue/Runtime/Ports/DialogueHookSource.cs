using System;
using MochiGrove.Agents.Runtime;
using MochiGrove.Agents.Runtime.Contracts.Companions;
using MochiGrove.Dialogue.Runtime.Definitions;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Dialogue.Runtime.Ports
{
    /// <summary>Bound by the host to one producer source. Call only from committed owner events or a selected intent.</summary>
    public sealed class DialogueHookSource
    {
        private readonly IDialogue dialogue;
        private readonly string sourceKindId;

        public DialogueHookSource(IDialogue dialogue, string sourceKindId)
        {
            this.dialogue = dialogue ?? throw new ArgumentNullException(nameof(dialogue));
            if (!DialogueCatalog.IsId(sourceKindId))
                throw new ArgumentException("Expected a bound dialogue source kind.", nameof(sourceKindId));
            this.sourceKindId = sourceKindId;
        }

        public DialogueSubmit AppraisalReady(in AppraisalDecision selected, string episodeId, in SubjectRef observer,
            in SubjectRef? partner, long raisedTick, long expiresTick, bool existingSpeechTrace = false) =>
            Publish(selected.DialogueHookId, episodeId, observer, partner, raisedTick, expiresTick, existingSpeechTrace);

        // The Trade adapter passes Request.TradeId and Request.Tick from IVendorTrade.Traded,
        // with the hook selected by its authored binding and the original actor incarnations.
        public DialogueSubmit TradeCommitted(string hookId, string tradeId, in SubjectRef vendor,
            in SubjectRef customer, long receiptTick, long expiresTick) =>
            Publish(hookId, tradeId, vendor, customer, receiptTick, expiresTick, false);

        public DialogueSubmit CompanionDecided(string hookId, in ReplyFact reply, in SubjectRef companion,
            in SubjectRef sender, long expiresTick)
        {
            var request = reply.Request;
            if (!request.Recipient.IsValid || !request.Sender.IsValid ||
                !DialogueCatalog.IsId(request.RequestId) || request.Revision < 0 ||
                request.Recipient.Value != companion.InstanceId || request.Sender.Value != sender.InstanceId)
                return DialogueSubmit.Invalid;

            string occurrence = FormattableString.Invariant(
                $"{sender.InstanceId.Length}:{sender.InstanceId}/{request.RequestId.Length}:{request.RequestId}/{request.Revision}");
            return Publish(hookId, occurrence, companion, sender, reply.Tick, expiresTick, false);
        }

        public DialogueSubmit Publish(string hookId, string occurrenceId, in SubjectRef initiator,
            in SubjectRef? partner, long raisedTick, long expiresTick, bool existingSpeechTrace = false)
        {
            if (string.IsNullOrEmpty(hookId))
                return DialogueSubmit.Unbound;
            return dialogue.Raise(new DialogueHook(sourceKindId, occurrenceId, hookId, initiator, partner,
                raisedTick, expiresTick, existingSpeechTrace));
        }
    }
}
