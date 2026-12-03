using System;
using System.Collections.Generic;
using MochiGrove.Dialogue.Runtime;
using MochiGrove.Dialogue.Runtime.Definitions;
using MochiGrove.Dialogue.Runtime.Ports;
using MochiGrove.Gameplay.Runtime.Localization;
using NUnit.Framework;
using static MochiGrove.Dialogue.Tests.EditMode.Runtime.DialogueFixture;

namespace MochiGrove.Dialogue.Tests.EditMode.Runtime
{
    public sealed class DialogueAuthoringTests
    {
        [Test]
        public void DraftRowsAcceptPlaceholdersAndReleaseReportsDuplicateMissingAndTodo()
        {
            var catalog = Catalog(new[] { Talk(Line("choice"), new[] { Choices(Option("done", "end")), End() }) });
            var rows = new List<KeyValuePair<string, string>>
            {
                new("draft.line", "TODO(author)"),
                new("draft.choice.done", "TODO(author)")
            };
            Assert.That(catalog.ValidateStrings(rows, release: false), Is.Empty);
            rows[1] = rows[0];
            var errors = catalog.ValidateStrings(rows, release: true);
            Assert.That(errors, Has.Some.Contains("Duplicate"));
            Assert.That(errors, Has.Some.Contains("Missing"));
            Assert.That(errors, Has.Some.Contains("Unfinished"));
            Assert.That(catalog.ValidateStrings(rows, true, new[] { "draft.reason" }),
                Has.Some.Contains("draft.reason"));
        }

        [Test]
        public void LocalizationFallsBackToEnglishAndNeverDisplaysUnknownKeysOrDrafts()
        {
            var original = GameStrings.Current;
            try
            {
                GameStrings.Use(new StringTable(new[] { new KeyValuePair<string, string>("draft.reason", "TODO(author)") }));
                // Implementation fixture only. No author-owned dialogue text.
                var english = new StringTable(new[] { new KeyValuePair<string, string>("draft.reason", "test-value") });
                Assert.That(DialogueStrings.TryResolve("draft.reason", english, out string text), Is.True);
                Assert.That(text, Is.EqualTo("test-value"));
                Assert.That(DialogueStrings.TryResolve("unregistered.reason", english, out text), Is.False);
                Assert.That(text, Is.Null);
            }
            finally
            {
                GameStrings.Use(original);
            }
        }

        [Test]
        public void InvalidGraphAndMissingCommandsAndVoiceAreRejectedBeforeAdmission()
        {
            var loop = new DialogueNode("line", DialogueNodeKind.Line, textKey: "draft.line",
                voiceProfileId: "missing.voice", nextNodeId: "choice");
            var options = Choices(Option("back", "line"), Option("unknown", command: "missing.command"));
            var variant = Talk(loop, new[] { options, End() });
            var errors = DialogueCatalog.FindErrors(new[] { Binding() }, new[] { variant },
                new[] { new DialogueVoice(Voice, 3, 1, 0.25) }, Array.Empty<DialogueCommand>());

            Assert.That(errors, Has.Some.Contains("Cycle"));
            Assert.That(errors, Has.Some.Contains("Invalid line"));
            Assert.That(errors, Has.Some.Contains("Invalid choice"));
            Assert.That(errors, Has.Some.Contains("Unreachable node"));
        }

        [TestCase(DialogueCommandKind.OpenTrade, DialoguePredicate.RoutineActivity)]
        [TestCase(DialogueCommandKind.QuestResponse, DialoguePredicate.OwnerOffer)]
        [TestCase(DialogueCommandKind.CompanionProposal, DialoguePredicate.CompanionAffinityBand)]
        public void NewOwnerBoundContentUsesCatalogDataAndRoleMappingWithoutRuntimeChanges(
            DialogueCommandKind kind, DialoguePredicate predicate)
        {
            var world = new DialogueTestWorld();
            const string ownerId = "draft.owner-target";
            world.Condition = read => read.Predicate == predicate && read.OperandId == ownerId ?
                DialogueTruth.True : DialogueTruth.Unknown;
            var request = new DialogueCommand("owner", kind, ownerId, "draft.owner-option",
                DialogueRole.Initiator, DialogueRole.Partner, DialogueRole.Partner);
            var line = new DialogueNode("choice", DialogueNodeKind.Choice, DialogueRole.Partner, options:
                new[] { Option("accept", command: request.Id) });
            var variant = Talk(line, Array.Empty<DialogueNode>(), conditions: When(predicate, ownerId));
            var runtime = new DialogueRuntime(Attempt, Catalog(new[] { variant }, commands: new[] { request }), world);
            var view = Open(runtime, world);
            runtime.Submit(Input(view, world, DialogueInputKind.Choose, "accept"));
            runtime.Step(1);
            NoSession(runtime);
            Assert.That(world.Handoffs, Has.Count.EqualTo(1));
            Assert.That(world.Handoffs[0].Command.Kind, Is.EqualTo(kind));
            Assert.That(world.Handoffs[0].Command.OwnerTargetId, Is.EqualTo(ownerId));
            Assert.That(world.Handoffs[0].Owner, Is.EqualTo(world.Traveler));
        }
    }
}
