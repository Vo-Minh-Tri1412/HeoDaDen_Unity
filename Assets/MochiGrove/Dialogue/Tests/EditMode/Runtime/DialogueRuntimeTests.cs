using System;
using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using MochiGrove.Agents.Runtime.Contracts.Companions;
using MochiGrove.Dialogue.Runtime;
using MochiGrove.Dialogue.Runtime.Definitions;
using MochiGrove.Dialogue.Runtime.Ports;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using NUnit.Framework;
using static MochiGrove.Dialogue.Tests.EditMode.Runtime.DialogueFixture;

namespace MochiGrove.Dialogue.Tests.EditMode.Runtime
{
    public sealed class DialogueRuntimeTests
    {
        [Test]
        public void RetryMatchesWholePayloadAndExpiryIsHalfOpen()
        {
            var world = new DialogueTestWorld();
            var runtime = new DialogueRuntime(Attempt, Catalog(new[] { Bark() }), world);
            Assert.That(runtime.Raise(Occurrence(world, expires: 3)), Is.EqualTo(DialogueSubmit.Queued));
            Assert.That(runtime.Raise(Occurrence(world, expires: 3)), Is.EqualTo(DialogueSubmit.Duplicate));
            Assert.That(runtime.Raise(Occurrence(world, expires: 4)), Is.EqualTo(DialogueSubmit.Invalid));
            Assert.That(runtime.Raise(Occurrence(world, source: "wrong.source")), Is.EqualTo(DialogueSubmit.Unbound));
            runtime.Step(3);
            NoSession(runtime);
            Assert.That(runtime.Raise(Occurrence(world, expires: 3)), Is.EqualTo(DialogueSubmit.Expired));
        }

        [Test]
        public void AppraisalTradeAndCompanionUseStableOwnerOccurrences()
        {
            var world = new DialogueTestWorld();
            var runtime = new DialogueRuntime(Attempt, Catalog(new[] { Bark() }), world);
            var appraisal = new DialogueHookSource(runtime, Appraisal);
            var trade = new DialogueHookSource(runtime, Trade);
            var companion = new DialogueHookSource(runtime, Companion);
            var selected = new AppraisalDecision(AgentAttitude.Normal, "draft.intent", Hook);
            var request = new CompanionRequest(new AgentId(world.Traveler.InstanceId), new AgentId(world.Guard.InstanceId),
                "tx", "job", "plan", "target", 2, 1, default, default, 100);
            var reply = new ReplyFact(request, default, null, null, 0);

            Assert.That(appraisal.AppraisalReady(selected, "tx", world.Guard, world.Traveler, 0, 60),
                Is.EqualTo(DialogueSubmit.Queued));
            Assert.That(trade.TradeCommitted(Hook, "tx", world.Guard, world.Traveler, 0, 60),
                Is.EqualTo(DialogueSubmit.Queued));
            Assert.That(trade.TradeCommitted(Hook, "tx", world.Guard, world.Traveler, 0, 60),
                Is.EqualTo(DialogueSubmit.Duplicate));
            Assert.That(companion.CompanionDecided(Hook, reply, world.Guard, world.Traveler, 60),
                Is.EqualTo(DialogueSubmit.Queued));
            Assert.That(companion.CompanionDecided(Hook, reply, world.Guard, world.Traveler, 60),
                Is.EqualTo(DialogueSubmit.Duplicate));
        }

        [Test]
        public void EvidenceAndCanonBandsAreReadForTheActualObserver()
        {
            var world = new DialogueTestWorld();
            var agent = new DialogueAgentConditions((subject, _) => subject.Equals(world.Guard) ? "C2" : "C0",
                (subject, other, _) => subject.Equals(world.Guard) && other.Equals(world.Traveler) ?
                    AgentAttitude.Suspicious : null);
            world.Condition = query => query.Predicate == DialoguePredicate.SpeakerEvidence ?
                (query.Subject.Equals(world.Guard) ? DialogueTruth.True : DialogueTruth.Unknown) : agent.Evaluate(query);
            var known = new DialogueConditionGroup(new[] {
                new DialogueCondition(DialoguePredicate.AlertLevel, "C2"),
                new DialogueCondition(DialoguePredicate.AttitudeBand, "Suspicious"),
                new DialogueCondition(DialoguePredicate.SpeakerEvidence, "description.from.report") });
            var unknownNegated = When(DialoguePredicate.SpeakerEvidence, "description.from.report", negated: true);
            var catalog = Catalog(new[] { Bark("guard.known", priority: 90, conditions: new[] { known }),
                Bark("negated", priority: 80, conditions: unknownNegated), Bark("fallback") });
            var ended = new List<DialogueEnded>();
            var runtime = new DialogueRuntime(Attempt, catalog, world);
            runtime.Ended += ended.Add;
            runtime.Raise(Occurrence(world, "known"));
            runtime.Raise(Occurrence(world, "unknown", initiator: world.Bystander));
            runtime.Step(0);
            runtime.Step(30);

            Assert.That(ended.ConvertAll(fact => fact.DialogueId), Is.EqualTo(new[] { "guard.known", "fallback" }));
        }

        [TestCase("C0")]
        [TestCase("C1")]
        [TestCase("C2")]
        [TestCase("C3")]
        public void EachAlertBandIsAnExactRead(string band)
        {
            var world = new DialogueTestWorld();
            var reads = new DialogueAgentConditions((_, _) => band, (_, _, _) => null);
            var exact = new DialogueConditionRead(DialoguePredicate.AlertLevel, band, world.Guard, world.Traveler, 12);
            var unknown = new DialogueConditionRead(DialoguePredicate.AttitudeBand, "Normal", world.Guard, world.Traveler, 12);
            Assert.That(reads.Evaluate(exact), Is.EqualTo(DialogueTruth.True));
            Assert.That(reads.Evaluate(unknown), Is.EqualTo(DialogueTruth.Unknown));
        }

        [Test]
        public void ConversationRequiresBothDirectionsAndBarkDoesNot()
        {
            var world = new DialogueTestWorld();
            var reverse = (world.Traveler, world.Guard);
            world.Blocked.Add(reverse);
            var talk = Talk(Line(), new[] { End() }, priority: 100);
            var runtime = new DialogueRuntime(Attempt, Catalog(new[] { talk, Bark() }), world);
            Assert.That(Open(runtime, world).Phase, Is.EqualTo(DialogueViewPhase.Bark));
            Assert.That(world.Capacity, Is.Zero);
            world.Distance = 3.01f;
            runtime.Step(1);
            NoSession(runtime);
        }

        [Test]
        public void VariantTieUsesOrdinalIdAndCooldownDoesNotFallThrough()
        {
            var world = new DialogueTestWorld();
            var ended = new List<DialogueEnded>();
            var runtime = new DialogueRuntime(Attempt, Catalog(new[] { Bark("zebra"), Bark("alpha", cooldown: 2) }), world);
            runtime.Ended += ended.Add;
            Open(runtime, world);
            runtime.Step(30);
            runtime.Raise(Occurrence(world, "retry", raised: 31, expires: 100));
            runtime.Step(31);
            NoSession(runtime);
            Assert.That(ended.ConvertAll(fact => fact.DialogueId), Is.EqualTo(new[] { "alpha" }));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SimultaneousOffersUsePriorityThenRaisedTickThenOccurrence(bool reverseDispatch)
        {
            var world = new DialogueTestWorld();
            var high = Talk(Line(), new[] { End() }, "high", "high", 80);
            var low = Talk(Line(), new[] { End() }, "low", "low", 20);
            var runtime = new DialogueRuntime(Attempt, Catalog(new[] { low, high },
                new[] { Binding("low"), Binding("high") }), world);
            var onsets = new List<DialogueLineStarted>();
            runtime.LineStarted += onsets.Add;
            var queued = new[] {
                Occurrence(world, "a", raised: 1, hook: "high", initiator: world.Bystander),
                Occurrence(world, "0", hook: "low"),
                Occurrence(world, "b", hook: "high", initiator: world.Bystander),
                Occurrence(world, "a", hook: "high") };
            if (reverseDispatch)
                Array.Reverse(queued);
            foreach (var hook in queued)
                Assert.That(runtime.Raise(hook), Is.EqualTo(DialogueSubmit.Queued));
            runtime.Step(1);

            Assert.That(onsets, Has.Count.EqualTo(1));
            Assert.That(onsets[0].Speaker, Is.EqualTo(world.Guard));
            Assert.That(world.Capacity, Is.EqualTo(1));
        }

        [Test]
        public void FullQueueDropsDecorativeBarkForAnInteractiveOffer()
        {
            var world = new DialogueTestWorld();
            var talk = Talk(Line(), new[] { End() }, hook: "offer");
            var catalog = Catalog(new[] { talk, Bark(hook: "decorative", priority: 90) },
                new[] { Binding("offer"), Binding("decorative", decorative: true) });
            var runtime = new DialogueRuntime(Attempt, catalog, world, hookCapacity: 1);
            var bark = Occurrence(world, "bark", hook: "decorative");
            var offer = Occurrence(world, "offer", hook: "offer");
            Assert.That(runtime.Raise(bark), Is.EqualTo(DialogueSubmit.Queued));
            Assert.That(runtime.Raise(offer), Is.EqualTo(DialogueSubmit.Queued));
            Assert.That(runtime.Raise(bark), Is.EqualTo(DialogueSubmit.Duplicate));
            runtime.Step(0);
            Assert.That(View(runtime).Phase, Is.EqualTo(DialogueViewPhase.Line));
        }

        [Test]
        public void AccessLossDuringAcquireReleasesAndDoesNotStartCooldown()
        {
            var world = new DialogueTestWorld { RevokeReadOnAcquire = true };
            var talk = Talk(Line(), new[] { End() }, cooldown: 20);
            var runtime = new DialogueRuntime(Attempt, Catalog(new[] { talk }), world);
            runtime.Raise(Occurrence(world));
            runtime.Step(0);
            NoSession(runtime);
            Assert.That(world.ReleaseCount, Is.EqualTo(1));

            world.RevokeReadOnAcquire = false;
            world.Missing.Clear();
            runtime.Raise(Occurrence(world, "second", raised: 1));
            runtime.Step(1);
            Assert.That(View(runtime).Phase, Is.EqualTo(DialogueViewPhase.Line));
        }

        [Test]
        public void InvitationCueKeepsVoiceWithoutTakingFocusUntilAccepted()
        {
            var world = new DialogueTestWorld();
            var cue = new DialogueNode("cue", DialogueNodeKind.Line, textKey: "draft.cue", voiceProfileId: Voice);
            var talk = Talk(Line(), new[] { End() }, cue: cue);
            var runtime = new DialogueRuntime(Attempt, Catalog(new[] { talk, Bark(hook: "bark") },
                new[] { Binding(opening: DialogueOpening.Invite), Binding("bark") }), world);
            var onsets = new List<DialogueLineStarted>();
            var stops = new List<DialogueLineStarted>();
            runtime.LineStarted += onsets.Add;
            runtime.LineStopped += stops.Add;
            var invite = Open(runtime, world);
            Assert.That(invite.Phase, Is.EqualTo(DialogueViewPhase.Invite));
            Assert.That(world.Capacity, Is.Zero);
            Assert.That(runtime.TryReadSubtitle(invite.Execution, world.Traveler, out string key), Is.True);
            Assert.That(key, Is.EqualTo(cue.TextKey));
            runtime.Raise(Occurrence(world, "other", raised: 1, hook: "bark"));
            runtime.Submit(Input(invite, world, DialogueInputKind.Accept));
            runtime.Step(1);

            Assert.That(View(runtime).Phase, Is.EqualTo(DialogueViewPhase.Line));
            Assert.That(world.Capacity, Is.EqualTo(1));
            Assert.That(stops, Has.Count.EqualTo(1));
            Assert.That(onsets, Has.Count.EqualTo(2));
        }

        [Test]
        public void InvitesWithoutCueCanWaitForFocusUntilTheirExpiry()
        {
            var world = new DialogueTestWorld { DenyLease = true };
            var runtime = new DialogueRuntime(Attempt, Catalog(new[] { Talk(Line(), new[] { End() }) },
                new[] { Binding(opening: DialogueOpening.Invite) }), world);
            runtime.Raise(Occurrence(world, expires: 3));
            runtime.Step(0);
            var invite = View(runtime);
            runtime.Submit(Input(invite, world, DialogueInputKind.Accept));
            runtime.Step(1);
            Assert.That(View(runtime).Revision, Is.EqualTo(invite.Revision));
            world.DenyLease = false;
            runtime.Submit(Input(invite, world, DialogueInputKind.Accept));
            runtime.Step(3);
            NoSession(runtime);
            Assert.That(world.Capacity, Is.Zero);
        }

        [Test]
        public void AdvanceRequiresMinReadAndOnlyCurrentRevision()
        {
            var world = new DialogueTestWorld();
            var runtime = new DialogueRuntime(Attempt, Catalog(new[] { Talk(Line("choice"),
                new[] { Choices(Option("leave", "end")), End() }) }), world);
            var first = Open(runtime, world);
            var advance = Input(first, world, DialogueInputKind.Advance);

            Assert.That(runtime.Submit(advance), Is.EqualTo(DialogueSubmit.Queued));
            Assert.That(runtime.Submit(advance), Is.EqualTo(DialogueSubmit.Duplicate));
            runtime.Step(14);
            Assert.That(View(runtime).Revision, Is.EqualTo(first.Revision));
            runtime.Submit(advance);
            runtime.Step(15);
            Assert.That(View(runtime).Phase, Is.EqualTo(DialogueViewPhase.Choices));
            Assert.That(runtime.Submit(advance), Is.EqualTo(DialogueSubmit.Invalid));
        }

        [Test]
        public void LosingChoiceEligibilityInvalidatesInputBeforeCommit()
        {
            var world = new DialogueTestWorld();
            bool available = true;
            world.Condition = _ => available ? DialogueTruth.True : DialogueTruth.False;
            var conditions = When(DialoguePredicate.TradeAvailability, "draft.shop");
            var choices = Choices(Option("shop", command: "shop", conditions: conditions), Option("leave", "end"));
            var command = new DialogueCommand("shop", DialogueCommandKind.OpenTrade, "draft.shop", null,
                DialogueRole.Partner, DialogueRole.Initiator, DialogueRole.Initiator);
            var runtime = new DialogueRuntime(Attempt, Catalog(new[] { Talk(choices, new[] { End() }) },
                commands: new[] { command }), world);
            var start = Open(runtime, world);
            runtime.Submit(Input(start, world, DialogueInputKind.Choose, "shop"));
            available = false;
            runtime.Step(1);
            var options = new List<DialogueChoiceRead>();
            var current = View(runtime, options);

            Assert.That(current.Revision, Is.GreaterThan(start.Revision));
            Assert.That(options.ConvertAll(option => option.ChoiceId), Is.EqualTo(new[] { "leave" }));
            runtime.Submit(Input(current, world, DialogueInputKind.Choose, "shop"));
            runtime.Step(2);
            Assert.That(world.Handoffs, Is.Empty);
            Assert.That(View(runtime).Revision, Is.EqualTo(current.Revision));
        }

        [TestCase(true, DialogueStop.Completed)]
        [TestCase(false, DialogueStop.NoEligibleChoice)]
        public void NoVisibleOptionsUseTheAuthoredFallbackOrEnd(bool fallback, DialogueStop expected)
        {
            var world = new DialogueTestWorld();
            var hidden = Option("hidden", "end", conditions: When(DialoguePredicate.WorldState, "draft.world"));
            var choices = new DialogueNode("choice", DialogueNodeKind.Choice, DialogueRole.Partner,
                options: new[] { hidden }, fallbackNodeId: fallback ? "end" : null);
            var runtime = new DialogueRuntime(Attempt, Catalog(new[] { Talk(choices, new[] { End() }) }), world);
            var ended = new List<DialogueEnded>();
            runtime.Ended += ended.Add;
            runtime.Raise(Occurrence(world));
            runtime.Step(0);

            NoSession(runtime);
            Assert.That(ended[0].Reason, Is.EqualTo(expected));
        }

        [TestCase(DialogueHandoffResult.Applied)]
        [TestCase(DialogueHandoffResult.AlreadyApplied)]
        public void SuccessfulOwnerHandoffTransfersFocusAndDefersItsReceiptHook(DialogueHandoffResult success)
        {
            var world = new DialogueTestWorld { ReasonTextKey = "draft.reason" };
            var command = new DialogueCommand("shop", DialogueCommandKind.OpenTrade, "draft.shop", null,
                DialogueRole.Partner, DialogueRole.Initiator, DialogueRole.Initiator);
            var talk = Talk(Choices(Option("shop", command: "shop")), Array.Empty<DialogueNode>(), once: true);
            var runtime = new DialogueRuntime(Attempt, Catalog(new[] { talk, Bark(hook: "receipt") },
                new[] { Binding(), Binding("receipt") }, new[] { command }), world);
            var ended = new List<DialogueEnded>();
            runtime.Ended += ended.Add;
            world.Commit = _ => DialogueHandoffResult.Rejected;
            var start = Open(runtime, world);
            runtime.Submit(Input(start, world, DialogueInputKind.Choose, "shop"));
            runtime.Step(1);
            Assert.That(View(runtime).ReasonTextKey, Is.EqualTo("draft.reason"));
            Assert.That(world.Capacity, Is.EqualTo(1));

            world.Commit = commit =>
            {
                world.ShopOwnsFocus = true;
                runtime.Raise(Occurrence(world, "receipt", raised: commit.Tick, hook: "receipt", source: Trade));
                return success;
            };
            runtime.Submit(Input(View(runtime), world, DialogueInputKind.Choose, "shop"));
            runtime.Step(2);
            NoSession(runtime);
            Assert.That(world.Handoffs, Has.Count.EqualTo(2));
            Assert.That(world.Handoffs[1].Sender, Is.EqualTo(world.Traveler));
            Assert.That(world.Handoffs[1].Owner, Is.EqualTo(world.Guard));
            Assert.That(ended[0].Reason, Is.EqualTo(DialogueStop.HandedOff));
            Assert.That(world.ShopOwnsFocus, Is.True);
            Assert.That(world.Capacity, Is.Zero);

            runtime.Step(3);
            Assert.That(View(runtime).Phase, Is.EqualTo(DialogueViewPhase.Bark));
        }

        [Test]
        public void SameTickHardInterruptWinsOverChoiceAndCleansUpOnce()
        {
            var world = new DialogueTestWorld();
            var command = new DialogueCommand("quest", DialogueCommandKind.QuestResponse, "offer", "option",
                DialogueRole.Partner, DialogueRole.Initiator, DialogueRole.Initiator);
            var talk = Talk(Choices(Option("ask", command: "quest")), Array.Empty<DialogueNode>());
            var runtime = new DialogueRuntime(Attempt, Catalog(new[] { talk }, commands: new[] { command }), world);
            var ended = new List<DialogueEnded>();
            runtime.Ended += ended.Add;
            var start = Open(runtime, world);

            runtime.Submit(Input(start, world, DialogueInputKind.Choose, "ask"));
            runtime.Interrupt(world.Traveler, 1);
            runtime.Step(1);
            runtime.EndAll(1);
            runtime.EndAll(1);

            Assert.That(world.Handoffs, Is.Empty);
            Assert.That(world.ReleaseCount, Is.EqualTo(1));
            Assert.That(ended, Has.Count.EqualTo(1));
            Assert.That(ended[0].Reason, Is.EqualTo(DialogueStop.Interrupted));
        }

        [Test]
        public void ConfirmedChannelLossSuspendsAndRecoveryDoesNotReplayOnset()
        {
            var world = new DialogueTestWorld();
            var runtime = new DialogueRuntime(Attempt, Catalog(new[] { Talk(Line(), new[] { End() }) }), world);
            var onsets = new List<DialogueLineStarted>();
            var stops = new List<DialogueLineStarted>();
            runtime.LineStarted += onsets.Add;
            runtime.LineStopped += stops.Add;
            var first = Open(runtime, world);
            world.Distance = 6;
            runtime.Submit(Input(first, world, DialogueInputKind.Advance));
            runtime.Step(15);

            Assert.That(View(runtime).Phase, Is.EqualTo(DialogueViewPhase.Suspended));
            Assert.That(runtime.TryReadSubtitle(first.Execution, world.Traveler, out _), Is.False);
            Assert.That(stops, Has.Count.EqualTo(1));
            world.Distance = 3;
            runtime.Step(16);
            Assert.That(View(runtime).TextKey, Is.EqualTo(first.TextKey));
            Assert.That(View(runtime).Revision, Is.GreaterThan(first.Revision));
            Assert.That(onsets, Has.Count.EqualTo(1));
            runtime.Submit(Input(View(runtime), world, DialogueInputKind.Advance));
            runtime.Step(17);
            NoSession(runtime);
        }

        [TestCase("gag")]
        [TestCase("unload")]
        [TestCase("respawn")]
        public void MissingReadinessOrSpeechEndsWithoutGrace(string cause)
        {
            var world = new DialogueTestWorld();
            var runtime = new DialogueRuntime(Attempt, Catalog(new[] { Talk(Line(), new[] { End() }) }), world);
            Open(runtime, world);
            if (cause == "gag")
                world.Gagged.Add(world.Guard);
            else if (cause == "unload")
                world.Missing.Add(world.Guard);
            else
                world.Generations.Add(world.Guard, world.Guard.Generation + 1);
            runtime.Step(1);
            NoSession(runtime);
            Assert.That(world.ReleaseCount, Is.EqualTo(1));
        }

        [Test]
        public void RecoveryAtGraceExpiryDoesNotReopenConversation()
        {
            var world = new DialogueTestWorld();
            var runtime = new DialogueRuntime(Attempt, Catalog(new[] { Talk(Line(), new[] { End() }) }), world);
            Open(runtime, world);
            world.Distance = 4;
            runtime.Step(1);
            Assert.That(View(runtime).Phase, Is.EqualTo(DialogueViewPhase.Suspended));

            world.Distance = 3;
            runtime.Step(31);
            NoSession(runtime);
        }

        [Test]
        public void LosingScheduleEligibilityEndsTheConversationBeforeAnAdvance()
        {
            var world = new DialogueTestWorld();
            world.Condition = _ => DialogueTruth.True;
            var talk = Talk(Line(), new[] { End() }, conditions: When(DialoguePredicate.RoutineActivity, "draft.shift"));
            var runtime = new DialogueRuntime(Attempt, Catalog(new[] { talk }), world);
            var ended = new List<DialogueEnded>();
            runtime.Ended += ended.Add;
            var view = Open(runtime, world);
            runtime.Submit(Input(view, world, DialogueInputKind.Advance));
            world.Condition = _ => DialogueTruth.False;
            runtime.Step(15);
            NoSession(runtime);
            Assert.That(ended[0].Reason, Is.EqualTo(DialogueStop.Interrupted));
        }

        [Test]
        public void AmbientBarkRequiresQualifiedAudienceOnlyForSubtitles()
        {
            var world = new DialogueTestWorld();
            var runtime = new DialogueRuntime(Attempt, Catalog(new[] { Bark() },
                new[] { Binding(pairing: DialoguePartnerMode.Ambient, opening: DialogueOpening.Invite) }), world);
            var onsets = new List<DialogueLineStarted>();
            runtime.LineStarted += onsets.Add;
            world.CannotUnderstand.Add(world.Bystander);
            runtime.Raise(Occurrence(world, ambient: true));
            runtime.Step(0);
            var bark = View(runtime);
            Assert.That(bark.TextKey, Is.Null);
            Assert.That(runtime.TryReadSubtitle(bark.Execution, world.Bystander, out _), Is.False);
            Assert.That(runtime.TryReadSubtitle(bark.Execution, world.Traveler, out string first), Is.True);
            Assert.That(runtime.TryReadSubtitle(bark.Execution, world.Traveler, out string second), Is.True);
            Assert.That(first, Is.EqualTo(second));
            world.Blocked.Add((world.Guard, world.Traveler));
            Assert.That(runtime.TryReadSubtitle(bark.Execution, world.Traveler, out _), Is.False);
            Assert.That(world.Capacity, Is.Zero);
            Assert.That(onsets, Has.Count.EqualTo(1));
        }
    }
}
