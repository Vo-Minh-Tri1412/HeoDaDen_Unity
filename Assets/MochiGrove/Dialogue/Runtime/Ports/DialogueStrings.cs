using System;
using MochiGrove.Gameplay.Runtime.Localization;

namespace MochiGrove.Dialogue.Runtime.Ports
{
    public static class DialogueStrings
    {
        public static bool TryResolve(string key, StringTable english, out string text)
        {
            if (TryApproved(GameStrings.Current, key, out text) || TryApproved(english, key, out text))
                return true;
            text = null;
            return false;
        }

        private static bool TryApproved(StringTable table, string key, out string text)
        {
            text = null;
            return table != null && table.TryGet(key, out text) && !string.IsNullOrWhiteSpace(text) &&
                text != key && !text.Contains("TODO(author)", StringComparison.Ordinal);
        }
    }
}
