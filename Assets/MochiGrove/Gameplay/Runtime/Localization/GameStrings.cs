using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Localization
{
    /// <summary>
    /// Active string table lookup for gameplay prompts and notices. Missing keys return the key text.
    /// </summary>
    public static class GameStrings
    {
        public static StringTable Current { get; private set; } = StringTable.Empty;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => Current = StringTable.Empty;

        public static void Use(StringTable table) => Current = table ?? StringTable.Empty;

        public static void Load(TextAsset asset) =>
            Current = asset != null ? StringTable.FromJson(asset.text) : StringTable.Empty;

        public static void LoadJson(string json) => Current = StringTable.FromJson(json);

        public static string Get(string key) => Current.Get(key);

        public static string Format(string key, params object[] args) => Current.Format(key, args);
    }
}
