using System;
using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using MochiGrove.Dialogue.Runtime.Ports;

namespace MochiGrove.Dialogue.Runtime.Definitions
{
    internal sealed class DialogueCatalogValidation
    {
        private readonly List<string> errors = new();
        private readonly Dictionary<string, DialogueVoice> voices;
        private readonly Dictionary<string, DialogueCommand> commands;

        internal IReadOnlyList<string> Errors => errors.AsReadOnly();

        internal DialogueCatalogValidation(IReadOnlyList<DialogueHookDefinition> hookRows,
            IReadOnlyList<DialogueDefinition> variantRows, IReadOnlyList<DialogueVoice> voiceRows,
            IReadOnlyList<DialogueCommand> commandRows, IReadOnlyList<DialogueAlias> aliasRows)
        {
            var hooks = Index(hookRows, hook => hook.Id, "hook");
            var variants = Index(variantRows, variant => variant.Id, "dialogue");
            voices = Index(voiceRows, voice => voice.Id, "voice");
            commands = Index(commandRows, command => command.Id, "command");
            var aliases = Index(aliasRows ?? Array.Empty<DialogueAlias>(), alias => alias.RetiredId, "history alias");
            var variantCounts = new Dictionary<string, int>(StringComparer.Ordinal);

            foreach (var hook in hooks.Values)
            {
                var sources = new HashSet<string>(StringComparer.Ordinal);
                if (hook.SourceKindIds.Count == 0 || !Time(hook.TtlSeconds, 0.1, 30) ||
                    !Enum.IsDefined(typeof(DialogueOpening), hook.Opening) ||
                    !Enum.IsDefined(typeof(DialoguePartnerMode), hook.PartnerMode) ||
                    (hook.PartnerMode == DialoguePartnerMode.Ambient && hook.Opening == DialogueOpening.Interact))
                    errors.Add($"Invalid hook '{hook.Id}'.");
                foreach (string source in hook.SourceKindIds)
                    if (!DialogueCatalog.IsId(source) || !sources.Add(source))
                        errors.Add($"Invalid or duplicate source '{source}' in hook '{hook.Id}'.");
            }

            foreach (var voice in voices.Values)
            {
                var trace = voice.Trace;
                if (!Time(voice.RangeMeters, 0.1, 20) || !Time(voice.DurationSeconds, 0.25, 15) ||
                    !Time(voice.MinReadSeconds, 0, Math.Min(5, voice.DurationSeconds)) ||
                    (trace != null && (!DialogueCatalog.IsId(trace.Id) || (trace.Channels & StimulusChannel.Hearing) == 0 ||
                        !Time(trace.DefaultIntensity, 0, float.MaxValue) || !Time(trace.RangeMeters, 0, float.MaxValue) ||
                        trace.LifetimeTicks <= 0)))
                    errors.Add($"Invalid voice or trace profile '{voice.Id}'.");
            }

            foreach (var command in commands.Values)
                if (!DialogueCatalog.IsId(command.OwnerTargetId) ||
                    (command.Kind == DialogueCommandKind.QuestResponse && !DialogueCatalog.IsId(command.OwnerOptionId)) ||
                    !Enum.IsDefined(typeof(DialogueCommandKind), command.Kind) || !ValidRole(command.Sender, true) ||
                    !ValidRole(command.Recipient, true) || !ValidRole(command.Owner, true) ||
                    command.Sender == command.Recipient)
                    errors.Add($"Invalid command '{command.Id}'.");

            foreach (var variant in variants.Values)
            {
                if (variant.HookId == null || !hooks.TryGetValue(variant.HookId, out var hook))
                {
                    errors.Add($"Dialogue '{variant.Id}' references missing hook '{variant.HookId}'.");
                    continue;
                }
                variantCounts.TryGetValue(hook.Id, out int count);
                variantCounts[hook.Id] = count + 1;
                ValidateVariant(variant, hook);
            }

            foreach (var hook in hooks.Values)
                if (!variantCounts.TryGetValue(hook.Id, out int count) || count > 8)
                    errors.Add($"Hook '{hook.Id}' must have 1–8 variants.");

            foreach (var alias in aliases.Values)
                if (variants.ContainsKey(alias.RetiredId) || !DialogueCatalog.IsId(alias.CurrentId) ||
                    !variants.ContainsKey(alias.CurrentId))
                    errors.Add($"Invalid history alias '{alias.RetiredId}' → '{alias.CurrentId}'.");
        }

        private void ValidateVariant(DialogueDefinition variant, DialogueHookDefinition hook)
        {
            string id = variant.Id;
            bool paired = hook.PartnerMode == DialoguePartnerMode.Paired;
            if (!Enum.IsDefined(typeof(DialogueMode), variant.Mode) ||
                (variant.Mode == DialogueMode.Conversation && !paired) ||
                (hook.Decorative && variant.Mode != DialogueMode.Bark) ||
                variant.Priority < 0 || variant.Priority > 100 || !HasVoice(variant.AccessVoiceProfileId) ||
                !Time(variant.CooldownSeconds, 0, 600) || !Time(variant.DeadlineSeconds, 1, 180) ||
                !Time(variant.GraceSeconds, 0, 2) || variant.Nodes.Count < 1 || variant.Nodes.Count > 32)
                errors.Add($"Invalid dialogue '{id}'.");

            ValidateConditions(variant.Conditions, paired, id);
            if (variant.Nodes.Count > 32)
                return;
            var nodes = Index(variant.Nodes, node => node.Id, $"node in '{id}'");
            if (variant.EntryNodeId == null || !nodes.TryGetValue(variant.EntryNodeId, out var entry))
            {
                errors.Add($"Dialogue '{id}' has no valid entry.");
                return;
            }
            if (variant.Mode == DialogueMode.Bark && (nodes.Count != 1 || entry.Kind != DialogueNodeKind.Line ||
                !string.IsNullOrEmpty(entry.NextNodeId) || variant.InviteCue != null))
                errors.Add($"Bark '{id}' must contain one terminal line.");
            if (variant.InviteCue != null && (hook.Opening != DialogueOpening.Invite ||
                variant.InviteCue.Kind != DialogueNodeKind.Line || !ValidLine(variant.InviteCue, paired) ||
                !string.IsNullOrEmpty(variant.InviteCue.NextNodeId)))
                errors.Add($"Invalid invitation cue in '{id}'.");

            foreach (var node in nodes.Values)
            {
                string label = $"{id}/{node.Id}";
                switch (node.Kind)
                {
                    case DialogueNodeKind.Line:
                        if (!ValidLine(node, paired) ||
                            (variant.Mode == DialogueMode.Conversation && string.IsNullOrEmpty(node.NextNodeId)))
                            errors.Add($"Invalid line '{label}'.");
                        break;
                    case DialogueNodeKind.Choice:
                        if (!ValidRole(node.Role, paired) || node.Options.Count < 1 || node.Options.Count > 6 ||
                            !string.IsNullOrEmpty(node.NextNodeId) || !string.IsNullOrEmpty(node.VoiceProfileId) ||
                            !string.IsNullOrEmpty(node.TextKey))
                            errors.Add($"Invalid choice node '{label}'.");
                        var choices = Index(node.Options, option => option.Id, $"choice in '{label}'");
                        foreach (var option in choices.Values)
                        {
                            bool hasNext = !string.IsNullOrEmpty(option.NextNodeId);
                            bool hasCommand = !string.IsNullOrEmpty(option.CommandId);
                            if (!DialogueCatalog.IsId(option.TextKey) || hasNext == hasCommand ||
                                (hasCommand && !commands.ContainsKey(option.CommandId)))
                                errors.Add($"Invalid choice '{label}/{option.Id}'.");
                            ValidateConditions(option.Conditions, paired, $"{label}/{option.Id}");
                        }
                        break;
                    case DialogueNodeKind.End:
                        if (node.Options.Count != 0 || !string.IsNullOrEmpty(node.TextKey) ||
                            !string.IsNullOrEmpty(node.VoiceProfileId) || !string.IsNullOrEmpty(node.NextNodeId) ||
                            !string.IsNullOrEmpty(node.FallbackNodeId))
                            errors.Add($"Invalid end node '{label}'.");
                        break;
                    default:
                        errors.Add($"Unknown node kind in '{label}'.");
                        break;
                }
            }

            var visited = new HashSet<string>(StringComparer.Ordinal);
            var path = new HashSet<string>(StringComparer.Ordinal);
            Walk(entry.Id, nodes, visited, path, id);
            foreach (string nodeId in nodes.Keys)
                if (!visited.Contains(nodeId))
                    errors.Add($"Unreachable node '{id}/{nodeId}'.");
        }

        private void Walk(string target, Dictionary<string, DialogueNode> nodes, HashSet<string> visited,
            HashSet<string> path, string dialogueId)
        {
            if (string.IsNullOrEmpty(target))
                return;
            if (!nodes.TryGetValue(target, out var node))
                errors.Add($"Missing node '{dialogueId}/{target}'.");
            else if (path.Contains(target))
                errors.Add($"Cycle at '{dialogueId}/{target}'.");
            else if (visited.Add(target))
            {
                path.Add(target);
                Walk(node.NextNodeId, nodes, visited, path, dialogueId);
                Walk(node.FallbackNodeId, nodes, visited, path, dialogueId);
                foreach (var option in node.Options)
                    if (option != null)
                        Walk(option.NextNodeId, nodes, visited, path, dialogueId);
                path.Remove(target);
            }
        }

        private void ValidateConditions(IReadOnlyList<DialogueConditionGroup> groups, bool paired, string label)
        {
            if (groups.Count > 3)
                errors.Add($"Too many condition groups in '{label}'.");
            foreach (var group in groups)
            {
                if (group == null || group.All.Count == 0 || group.All.Count > 6)
                {
                    errors.Add($"Invalid condition group in '{label}'.");
                    continue;
                }
                foreach (var condition in group.All)
                    if (condition == null || !ValidRole(condition.SubjectRole, paired) ||
                        !DialogueCatalog.IsId(condition.OperandId) || !Enum.IsDefined(typeof(DialoguePredicate), condition.Predicate) ||
                        (condition.Predicate == DialoguePredicate.SpeakerEvidence && condition.SubjectRole != DialogueRole.Initiator) ||
                        (condition.Predicate == DialoguePredicate.AlertLevel &&
                         !DialogueAgentConditions.IsAlertLevel(condition.OperandId)))
                        errors.Add($"Invalid condition in '{label}'.");
            }
        }

        private bool ValidLine(DialogueNode node, bool paired) => ValidRole(node.Role, paired) &&
            DialogueCatalog.IsId(node.TextKey) && HasVoice(node.VoiceProfileId) && node.Options.Count == 0 &&
            string.IsNullOrEmpty(node.FallbackNodeId) && (paired || node.Role == DialogueRole.Initiator);

        private bool HasVoice(string id) => DialogueCatalog.IsId(id) && voices.ContainsKey(id);
        private static bool ValidRole(DialogueRole role, bool paired) =>
            role == DialogueRole.Initiator || (paired && role == DialogueRole.Partner);

        private static bool Time(double value, double min, double max) => value >= min && value <= max;

        private Dictionary<string, T> Index<T>(IReadOnlyList<T> rows, Func<T, string> idOf, string label) where T : class
        {
            var index = new Dictionary<string, T>(StringComparer.Ordinal);
            if (rows == null)
                errors.Add($"Missing {label} list.");
            else
                foreach (var row in rows)
                {
                    string id = row == null ? null : idOf(row);
                    if (!DialogueCatalog.IsId(id) || !index.TryAdd(id, row))
                        errors.Add($"Invalid or duplicate {label} ID '{id}'.");
                }
            return index;
        }
    }
}
