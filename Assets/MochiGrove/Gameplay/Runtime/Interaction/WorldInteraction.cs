using System;
using MochiGrove.Gameplay.Runtime.Localization;
using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Interaction
{
    public sealed class WorldInteraction
    {
        public string VerbId { get; }
        public string PromptKey { get; }
        public Func<string> PromptArg { get; }
        public Func<string> HintKey { get; }
        internal Func<Vector3?> Position { get; }
        internal Func<bool> Execute { get; }

        // A null position withdraws this action, for example after pickup or unload.
        public WorldInteraction(string verbId, string promptKey, Func<Vector3?> position, Func<bool> execute,
            Func<string> promptArg = null, Func<string> hintKey = null)
        {
            if (string.IsNullOrWhiteSpace(verbId)) throw new ArgumentException(nameof(verbId));
            if (string.IsNullOrWhiteSpace(promptKey)) throw new ArgumentException(nameof(promptKey));
            VerbId = verbId;
            PromptKey = promptKey;
            Position = position ?? throw new ArgumentNullException(nameof(position));
            Execute = execute ?? throw new ArgumentNullException(nameof(execute));
            PromptArg = promptArg;
            HintKey = hintKey;
        }

        public string ResolveText(StringTable strings = null)
        {
            var table = strings ?? GameStrings.Current;
            string arg = PromptArg?.Invoke();
            string verb = string.IsNullOrEmpty(arg) ? table.Get(PromptKey) : table.Format(PromptKey, arg);
            string hintId = HintKey?.Invoke();
            if (string.IsNullOrEmpty(hintId)) return verb;
            string hint = table.Get(hintId);
            return string.IsNullOrEmpty(hint) ? verb : $"{verb} ({hint})";
        }

        public string FormatPrompt(string bindingDisplay, StringTable strings = null)
        {
            string text = ResolveText(strings);
            return string.IsNullOrWhiteSpace(bindingDisplay) ? text : $"{bindingDisplay} {text}";
        }
    }
}
