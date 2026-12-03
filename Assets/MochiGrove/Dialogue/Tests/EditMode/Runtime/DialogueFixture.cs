using System;
using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using MochiGrove.Dialogue.Runtime;
using MochiGrove.Dialogue.Runtime.Definitions;
using MochiGrove.Dialogue.Runtime.Ports;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using NUnit.Framework;

namespace MochiGrove.Dialogue.Tests.EditMode.Runtime
{
    internal static class DialogueFixture
    {
        internal const string Attempt = "attempt";
        internal const string Appraisal = "appraisal";
        internal const string Trade = "trade";
        internal const string Companion = "companion";
        internal const string Hook = "draft.hook";
        internal const string Voice = "draft.voice";

        // TODO(author) All IDs, strings and tuning here are technical test fixtures.
        internal static DialogueHookDefinition Binding(string hook = Hook, DialoguePartnerMode pairing = DialoguePartnerMode.Paired,
            DialogueOpening opening = DialogueOpening.Interact, bool wait = true, bool decorative = false) =>
            new(hook, new[] { Appraisal, Trade, Companion }, pairing, opening, 4, wait, decorative);

        internal static DialogueDefinition Bark(string id = "bark", string hook = Hook, int priority = 20,
            DialogueConditionGroup[] conditions = null, double cooldown = 0, bool once = false) =>
            new(id, hook, DialogueMode.Bark, priority, Voice, "line",
                new[] { new DialogueNode("line", DialogueNodeKind.Line, textKey: $"draft.{id}.line", voiceProfileId: Voice) },
                conditions, cooldownSeconds: cooldown, once: once);

        internal static DialogueDefinition Talk(DialogueNode entry, DialogueNode[] rest, string id = "talk",
            string hook = Hook, int priority = 20, DialogueConditionGroup[] conditions = null,
            DialogueNode cue = null, double cooldown = 0, bool once = false, double deadline = 1, double grace = 0.5)
        {
            var nodes = new DialogueNode[1 + rest.Length];
            nodes[0] = entry;
            Array.Copy(rest, 0, nodes, 1, rest.Length);
            return new DialogueDefinition(id, hook, DialogueMode.Conversation, priority, Voice, entry.Id, nodes,
                conditions, cue, cooldown, once, deadline, grace);
        }

        internal static DialogueNode Line(string next = "end") =>
            new("line", DialogueNodeKind.Line, textKey: "draft.line", voiceProfileId: Voice, nextNodeId: next);

        internal static DialogueNode Choices(params DialogueChoice[] options) =>
            new("choice", DialogueNodeKind.Choice, DialogueRole.Partner, options: options);

        internal static DialogueNode End() => new("end", DialogueNodeKind.End);

        internal static DialogueChoice Option(string id, string next = null, string command = null,
            params DialogueConditionGroup[] conditions) => new(id, $"draft.choice.{id}", next, command, conditions);

        internal static DialogueConditionGroup[] When(DialoguePredicate predicate, string operand,
            bool negated = false) => new[] { new DialogueConditionGroup(new[] {
                new DialogueCondition(predicate, operand, negated: negated) }) };

        internal static DialogueCatalog Catalog(DialogueDefinition[] variants, DialogueHookDefinition[] hooks = null,
            DialogueCommand[] commands = null, DialogueAlias[] aliases = null, AgentTraceDefinition trace = null) =>
            new(hooks ?? new[] { Binding() }, variants,
                new[] { new DialogueVoice(Voice, 3, 0.5, 0.25, trace) },
                commands ?? Array.Empty<DialogueCommand>(), aliases);

        internal static DialogueHook Occurrence(DialogueTestWorld world, string occurrence = "episode", long raised = 0,
            long expires = 90, string hook = Hook, bool ambient = false, SubjectRef? initiator = null,
            string source = Appraisal, bool legacyTrace = false) =>
            new(source, occurrence, hook, initiator ?? world.Guard, ambient ? null : world.Traveler, raised, expires,
                legacyTrace);

        internal static DialogueViewRead View(DialogueRuntime runtime, List<DialogueChoiceRead> options = null)
        {
            var ids = new List<ActionExecutionId>();
            runtime.CollectExecutions(ids);
            Assert.That(ids, Has.Count.EqualTo(1));
            Assert.That(runtime.TryReadView(ids[0], out var view, options), Is.True);
            return view;
        }

        internal static void NoSession(DialogueRuntime runtime)
        {
            var ids = new List<ActionExecutionId>();
            runtime.CollectExecutions(ids);
            Assert.That(ids, Is.Empty);
        }

        internal static DialogueInput Input(DialogueViewRead view, DialogueTestWorld world, DialogueInputKind kind,
            string choice = null) => new(view.Execution, world.Traveler, view.Revision, kind, choice);

        internal static DialogueViewRead Open(DialogueRuntime runtime, DialogueTestWorld world)
        {
            Assert.That(runtime.Raise(Occurrence(world)), Is.EqualTo(DialogueSubmit.Queued));
            runtime.Step(0);
            return View(runtime);
        }
    }
}
