using System;

namespace MochiGrove.PlayerUI
{
    public static class PlayerUiInputHints
    {
        private static Func<string, string> resolve;

        public static string Hint(string actionName) => resolve?.Invoke(actionName) ?? string.Empty;

        public static void Bind(Func<string, string> resolver) => resolve = resolver;
    }
}
