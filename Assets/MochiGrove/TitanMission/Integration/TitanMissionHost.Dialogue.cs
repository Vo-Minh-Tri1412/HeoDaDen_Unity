using System;
using System.Collections.Generic;
using System.IO;
using MochiGrove.Agents.Runtime;
using MochiGrove.Dialogue.Runtime;
using MochiGrove.Dialogue.Runtime.Definitions;
using MochiGrove.Dialogue.Runtime.Ports;
using MochiGrove.Gameplay.Runtime.Actions;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.Gameplay.Runtime.Input;
using MochiGrove.Gameplay.Runtime.Localization;
using MochiGrove.PlayerFoundation.Contracts;
using MochiGrove.PlayerUI;
using Unity.Profiling;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    public sealed partial class TitanMissionHost : IDialogueWorld
    {
        private const string TradeDialogue = "sandbox.vendor.offer";
        private const string OpenShop = "sandbox.vendor.shop";
        private const string AppraisalSpeech = "appraisal";
        private const string TradeSpeech = "trade";
        private const string CompanionSpeech = "companion";
        private const string TalkVoice = "sandbox.nearby";
        private const string TabbyAcceptedLine = "dialogue.tabby.accepted";
        private const string TabbyRefusedLine = "dialogue.tabby.refused";
        internal static readonly ProfilerMarker DialogueMarker = new("MochiGrove.Sandbox.Dialogue");

        private DialogueRuntime dialogue;
        private IDisposable dialogueInput;
        private DialogueViewRead? dialogueView;
        private string dialogueLine;
        private bool dialogueFastForward;
        private readonly List<ActionExecutionId> dialogueExecutions = new();
        private readonly List<DialogueChoiceRead> dialogueChoices = new();
        private readonly List<string> dialogueLabels = new();
        private readonly List<string> dialogueChoiceIds = new();

        [SerializeField] private AgentTraceDefinition dialogueSpeechTrace;

        private DialogueCatalog SandboxDialogueCatalog()
        {
            // TODO(author): dialogue text is localized separately. These bindings describe sandbox roles and hooks.
            var hooks = new List<DialogueHookDefinition>();
            var variants = new List<DialogueDefinition>();
            void AddBark(string key, string source)
            {
                hooks.Add(new DialogueHookDefinition(key, new[] { source }, DialoguePartnerMode.Paired,
                    DialogueOpening.Interact, 1, false, false));
                variants.Add(new DialogueDefinition(key, key, DialogueMode.Bark, 20, TalkVoice, "line",
                    new[] { new DialogueNode("line", DialogueNodeKind.Line, textKey: key, voiceProfileId: TalkVoice) },
                    cooldownSeconds: 10));
            }
            AddBark("agent.guard.question.todo", AppraisalSpeech);
            AddBark("agent.guard.notice.todo", AppraisalSpeech);
            AddBark("agent.civilian.greet.todo", AppraisalSpeech);
            AddBark(TabbyAcceptedLine, CompanionSpeech);
            AddBark(TabbyRefusedLine, CompanionSpeech);
            hooks.Add(new DialogueHookDefinition(TradeDialogue, new[] { TradeSpeech }, DialoguePartnerMode.Paired,
                DialogueOpening.Interact, 4, true, false));
            variants.Add(new DialogueDefinition(TradeDialogue, TradeDialogue, DialogueMode.Conversation,
                20, TalkVoice, "line", new[]
                {
                    new DialogueNode("line", DialogueNodeKind.Line, textKey: "dialogue.vendor.offer",
                        voiceProfileId: TalkVoice, nextNodeId: "choose"),
                    new DialogueNode("choose", DialogueNodeKind.Choice, DialogueRole.Partner,
                        options: new[] { new DialogueChoice("shop", "dialogue.vendor.shop", commandId: OpenShop) })
                }, deadlineSeconds: 20, graceSeconds: .15));
            return new DialogueCatalog(hooks, variants,
                new[] { new DialogueVoice(TalkVoice, 4, 2, .2, dialogueSpeechTrace) },
                new[] { new DialogueCommand(OpenShop, DialogueCommandKind.OpenTrade, OpenShop, null,
                    DialogueRole.Partner, DialogueRole.Initiator, DialogueRole.Initiator) });
        }

        private DialogueRuntime PrepareDialogue(AgentMissionCheckpoint saved, string attempt, long tick, IAgentTraceField traceField)
        {
            var candidate = new DialogueRuntime(attempt, SandboxDialogueCatalog(), this, traceField);
            var rows = saved?.dialogue == null ? Array.Empty<DialogueRepeatRead>() :
                Array.ConvertAll(saved.dialogue, value => value == null
                    ? throw new InvalidDataException("Missing dialogue history row.") : value.Read());
            if (!candidate.TryRestore(rows, tick))
                throw new InvalidDataException("Invalid sandbox dialogue history.");
            return candidate;
        }

        private void BindDialogue() => dialogue.LineStarted += PresentBark;

        private SandboxDialogueSave[] CaptureDialogue()
        {
            var rows = new List<DialogueRepeatRead>();
            dialogue.Capture(rows);
            return rows.ConvertAll(row => new SandboxDialogueSave(row)).ToArray();
        }

        private bool RaiseWitnessDialogue(MissionWitnessView witness, string hook) =>
            RaiseSandboxDialogue(AppraisalSpeech, hook, WitnessSubject(witness));

        private bool RaiseTabbyDialogue(bool accepted) =>
            RaiseSandboxDialogue(CompanionSpeech, accepted ? TabbyAcceptedLine : TabbyRefusedLine, TabbySubject);

        internal bool StartVendorDialogue() =>
            CanTradeNow() && RaiseSandboxDialogue(TradeSpeech, TradeDialogue, WitnessSubject(vendorWitness));

        private bool RaiseSandboxDialogue(string source, string hook, SubjectRef initiator)
        {
            if (dialogue == null) return false;
            long now = AgentTick;
            var fact = new DialogueHook(source, $"{source}:{initiator.InstanceId}:{hook}:{now}", hook,
                initiator, TravellerSubject, now, now + 90);
            return dialogue.Raise(fact) is DialogueSubmit.Queued or DialogueSubmit.Duplicate;
        }

        private void PresentBark(DialogueLineStarted line)
        {
            if (dialogue.TryReadView(line.Execution, out var view, null) && view.Phase == DialogueViewPhase.Bark &&
                dialogue.TryReadSubtitle(line.Execution, TravellerSubject, out var key))
                Say(GameStrings.Get(key));
        }

        private void StepDialogue()
        {
            if (dialogue == null) return;
            using var sample = DialogueMarker.Auto();
            bool fastForward = recovering || Session.Data.restUntil > Session.Data.clock;
            if (dialogueFastForward != fastForward)
            {
                dialogue.SetFastForward(fastForward, AgentTick);
                dialogueFastForward = fastForward;
            }
            dialogue.Step(AgentTick);
            dialogueExecutions.Clear();
            dialogue.CollectExecutions(dialogueExecutions);
            foreach (var execution in dialogueExecutions)
            {
                dialogueChoices.Clear();
                if (!dialogue.TryReadView(execution, out var view, dialogueChoices) ||
                    view.Partner?.Equals(TravellerSubject) != true || view.Phase is not (DialogueViewPhase.Line or DialogueViewPhase.Choices))
                    continue;
                if (dialogueView is { } prior && prior.Execution.Equals(execution) && prior.Revision == view.Revision)
                    return;
                PresentDialogue(view);
                return;
            }
            ClearDialogueView();
        }

        private void PresentDialogue(DialogueViewRead view)
        {
            if (foundationView is not PlayerUiView playerUi) return;
            dialogueView = view;
            if (view.TextKey != null) dialogueLine = GameStrings.Get(view.TextKey);
            if (view.ReasonTextKey != null) dialogueLine = GameStrings.Get(view.ReasonTextKey);
            dialogueLabels.Clear();
            dialogueChoiceIds.Clear();
            foreach (var choice in dialogueChoices)
            {
                dialogueLabels.Add(GameStrings.Get(choice.TextKey));
                dialogueChoiceIds.Add(choice.ChoiceId);
            }
            if (view.Phase == DialogueViewPhase.Line) dialogueLabels.Add(GameStrings.Get("dialogue.continue"));
            playerUi.ShowDialogue(dialogueLine, dialogueLabels, index =>
            {
                if (view.Phase == DialogueViewPhase.Line) SubmitDialogue(view, DialogueInputKind.Advance);
                else SubmitDialogue(view, DialogueInputKind.Choose, dialogueChoiceIds[index]);
            }, () => SubmitDialogue(view, DialogueInputKind.Leave));
        }

        private void SubmitDialogue(DialogueViewRead view, DialogueInputKind input, string choice = null) =>
            dialogue.Submit(new DialogueInput(view.Execution, TravellerSubject, view.Revision, input, choice));

        private bool ReadSandboxDialogueInput(bool cancel)
        {
            if (dialogueView is not { } view) return false;
            if (cancel) SubmitDialogue(view, DialogueInputKind.Leave);
            else if (commands.Pressed(MissionAction.Save)) Save();
            return true;
        }

        private void ClearDialogueView()
        {
            if (!dialogueView.HasValue) return;
            dialogueView = null;
            dialogueLine = null;
            if (foundationView is PlayerUiView playerUi) playerUi.HideDialogue();
        }

        private void UnbindDialogue()
        {
            if (dialogue == null) return;
            if (Session != null) dialogue.EndAll(AgentTick);
            dialogue.LineStarted -= PresentBark;
            ClearDialogueView();
            dialogue = null;
        }

        bool IDialogueWorld.TryReadAccess(in SubjectRef speaker, in SubjectRef? listener, long tick,
            out DialogueAccessRead reading)
        {
            reading = default;
            if (listener is not SubjectRef partner || !TrySpeechPoint(speaker, out var source) ||
                !TrySpeechPoint(partner, out var receiver)) return false;
            bool clear = ((MissionField)field).IsUnoccluded(source, receiver, blockers);
            bool safe = !recovering && !Mounted && !TradeOpen && panel == PlayerPanel.None && !sandbox.Orb.Active;
            reading = new DialogueAccessRead(AgentPoint(source), Vector3.Distance(source, receiver), 4,
                true, true, true, true, true, clear, safe);
            return true;
        }

        private bool TrySpeechPoint(SubjectRef subject, out Vector3 point)
        {
            point = default;
            if (subject.Equals(TravellerSubject))
            {
                point = actor.transform.position + Vector3.up;
                return !recovering;
            }
            if (subject.Equals(TabbySubject))
            {
                if (!tabbyAvatar || !tabbyAvatar.gameObject.activeSelf) return false;
                point = tabbyAvatar.position;
                return true;
            }
            if (!perceptionWitnesses.TryGetValue(new AgentId(subject.InstanceId), out var witness) ||
                !witness.CanReactToPlayer(Session) || witness.Physical?.gagged == true ||
                witness.PlayerDecision.Attitude >= AgentAttitude.Alarmed)
                return false;
            point = witness.Eyes.position;
            return true;
        }

        DialogueTruth IDialogueWorld.Evaluate(in DialogueConditionRead query) => DialogueTruth.Unknown;

        bool IDialogueWorld.TryIssueExecution(in SubjectRef initiator, out ActionExecutionId execution)
        {
            execution = new ActionExecutionId(initiator, ++sessionExecution);
            return true;
        }

        bool IDialogueWorld.TryAcquire(in ActionExecutionId execution, in SubjectRef initiator, in SubjectRef partner)
        {
            if (!CanTradeNow() || acting.PaletteOpen || !sessionActions.TryAcquire(execution, ActionKind.Dialogue, partner))
                return false;
            actor.SuppressInput();
            dialogueInput = modes.Acquire(InputMode.UI);
            return true;
        }

        bool IDialogueWorld.Owns(in ActionExecutionId execution) =>
            sessionActions.Owns(execution) && (TradeOpen || CanTradeNow());

        void IDialogueWorld.Release(in ActionExecutionId execution)
        {
            sessionActions.Release(execution);
            dialogueInput?.Dispose();
            dialogueInput = null;
        }

        DialogueHandoffResult IDialogueWorld.TryHandoff(in DialogueHandoff request, out string reasonTextKey)
        {
            reasonTextKey = null;
            if (request.Command.Kind == DialogueCommandKind.OpenTrade && request.Command.OwnerTargetId == OpenShop &&
                request.Sender.Equals(TravellerSubject) && request.Owner.Equals(WitnessSubject(vendorWitness)) &&
                OpenAgentTrade()) return DialogueHandoffResult.Applied;
            reasonTextKey = "trade.unavailable";
            return DialogueHandoffResult.Rejected;
        }
    }
}
