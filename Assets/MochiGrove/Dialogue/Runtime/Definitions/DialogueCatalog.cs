using System;
using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Timing;

namespace MochiGrove.Dialogue.Runtime.Definitions
{
    public sealed class DialogueCatalog
    {
        private readonly Dictionary<string, DialogueHookDefinition> hooks = new(StringComparer.Ordinal);
        private readonly Dictionary<string, DialogueVoice> voices = new(StringComparer.Ordinal);
        private readonly Dictionary<string, DialogueCommand> commands = new(StringComparer.Ordinal);
        private readonly Dictionary<string, DialogueDefinition> variants = new(StringComparer.Ordinal);
        private readonly Dictionary<string, List<DialogueDefinition>> variantsByHook = new(StringComparer.Ordinal);
        private readonly Dictionary<(string DialogueId, string NodeId), DialogueNode> nodes = new();
        private readonly Dictionary<string, string> aliases = new(StringComparer.Ordinal);

        public DialogueCatalog(IReadOnlyList<DialogueHookDefinition> hooks, IReadOnlyList<DialogueDefinition> variants,
            IReadOnlyList<DialogueVoice> voices, IReadOnlyList<DialogueCommand> commands,
            IReadOnlyList<DialogueAlias> aliases = null)
        {
            var errors = FindErrors(hooks, variants, voices, commands, aliases);
            if (errors.Count != 0)
                throw new ArgumentException(string.Join(System.Environment.NewLine, errors));

            foreach (var hook in hooks)
            {
                this.hooks.Add(hook.Id, hook);
                variantsByHook.Add(hook.Id, new List<DialogueDefinition>());
            }
            foreach (var voice in voices)
                this.voices.Add(voice.Id, voice);
            foreach (var command in commands)
                this.commands.Add(command.Id, command);
            foreach (var variant in variants)
            {
                this.variants.Add(variant.Id, variant);
                variantsByHook[variant.HookId].Add(variant);
                foreach (var node in variant.Nodes)
                    nodes.Add((variant.Id, node.Id), node);
            }
            foreach (var group in variantsByHook.Values)
                group.Sort(CompareVariants);
            if (aliases != null)
                foreach (var alias in aliases)
                    this.aliases.Add(alias.RetiredId, alias.CurrentId);
        }

        public static IReadOnlyList<string> FindErrors(IReadOnlyList<DialogueHookDefinition> hooks,
            IReadOnlyList<DialogueDefinition> variants, IReadOnlyList<DialogueVoice> voices,
            IReadOnlyList<DialogueCommand> commands, IReadOnlyList<DialogueAlias> aliases = null) =>
            new DialogueCatalogValidation(hooks, variants, voices, commands, aliases).Errors;

        public IReadOnlyList<string> FindPriorityOverlaps()
        {
            var warnings = new List<string>();
            foreach (var group in variantsByHook.Values)
                for (int i = 1; i < group.Count; ++i)
                    if (group[i - 1].Priority == group[i].Priority)
                        warnings.Add($"Potential priority overlap in '{group[i].HookId}': '{group[i - 1].Id}' and '{group[i].Id}'.");
            warnings.Sort(StringComparer.Ordinal);
            return warnings;
        }

        public IReadOnlyList<string> ValidateStrings(IEnumerable<KeyValuePair<string, string>> english, bool release,
            IEnumerable<string> ownerReasonKeys = null)
        {
            if (english == null)
                throw new ArgumentNullException(nameof(english));
            var requirements = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var definition in variants.Values)
            {
                if (definition.InviteCue != null)
                    requirements.Add(definition.InviteCue.TextKey);
                foreach (var node in definition.Nodes)
                {
                    if (node.Kind == DialogueNodeKind.Line)
                        requirements.Add(node.TextKey);
                    foreach (var option in node.Options)
                        requirements.Add(option.TextKey);
                }
            }

            var errors = new List<string>();
            if (ownerReasonKeys != null)
                foreach (string key in ownerReasonKeys)
                    if (IsId(key))
                        requirements.Add(key);
                    else
                        errors.Add("Invalid owner reason key.");
            var rows = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var row in english)
            {
                if (!IsId(row.Key))
                    errors.Add("Invalid GameStrings key.");
                else if (!rows.TryAdd(row.Key, row.Value))
                    errors.Add($"Duplicate GameStrings key '{row.Key}'.");
            }
            foreach (string key in requirements)
            {
                if (!rows.TryGetValue(key, out string value) || string.IsNullOrWhiteSpace(value) || value == key)
                    errors.Add($"Missing GameStrings value for '{key}'.");
                else if (release && value.Contains("TODO(author)", StringComparison.Ordinal))
                    errors.Add($"Unfinished GameStrings value for '{key}'.");
            }
            errors.Sort(StringComparer.Ordinal);
            return errors;
        }

        internal bool TryGetHook(string id, out DialogueHookDefinition hook) => hooks.TryGetValue(id, out hook);
        internal IReadOnlyList<DialogueDefinition> Variants(string hookId) => variantsByHook[hookId];
        internal DialogueVoice Voice(string id) => voices[id];
        public bool TryGetVoice(string id, out DialogueVoice voice)
        {
            voice = null;
            return id != null && voices.TryGetValue(id, out voice);
        }

        internal DialogueCommand Command(string id) => commands[id];
        internal DialogueNode Node(string dialogueId, string nodeId) => nodes[(dialogueId, nodeId)];

        internal bool TryResolveHistoryId(string id, out string resolved)
        {
            resolved = aliases.TryGetValue(id, out string current) ? current : id;
            return variants.ContainsKey(resolved);
        }

        internal static bool IsId(string id) => !string.IsNullOrWhiteSpace(id) && id == id.Trim();
        internal static long Ticks(double seconds) => (long)Math.Ceiling(seconds * SimulationClock.TicksPerSecond);
        internal static long Until(long tick, long duration) => Math.Min(tick, long.MaxValue - duration) + duration;

        private static int CompareVariants(DialogueDefinition left, DialogueDefinition right)
        {
            int priority = right.Priority.CompareTo(left.Priority);
            return priority != 0 ? priority : string.CompareOrdinal(left.Id, right.Id);
        }
    }
}
