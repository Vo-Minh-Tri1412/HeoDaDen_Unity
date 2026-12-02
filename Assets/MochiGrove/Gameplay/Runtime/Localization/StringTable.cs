using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Localization
{
    /// <summary>
    /// Minimal key-to-text string table loaded from JSON. Missing keys fall back to the key text.
    /// </summary>
    public sealed class StringTable
    {
        public static readonly StringTable Empty = new(Array.Empty<KeyValuePair<string, string>>());

        private readonly Dictionary<string, string> entries;

        public int Count => entries.Count;

        public StringTable(IEnumerable<KeyValuePair<string, string>> pairs)
        {
            entries = new Dictionary<string, string>(StringComparer.Ordinal);
            if (pairs == null) return;
            foreach (var pair in pairs)
            {
                if (!string.IsNullOrWhiteSpace(pair.Key))
                    entries[pair.Key] = pair.Value ?? pair.Key;
            }
        }

        public static StringTable FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return Empty;
            var payload = JsonUtility.FromJson<JsonPayload>(json);
            if (payload?.entries == null || payload.entries.Length == 0) return Empty;
            var pairs = new List<KeyValuePair<string, string>>(payload.entries.Length);
            for (int i = 0; i < payload.entries.Length; i++)
            {
                var row = payload.entries[i];
                if (!string.IsNullOrWhiteSpace(row.id))
                    pairs.Add(new KeyValuePair<string, string>(row.id, row.text ?? row.id));
            }
            return new StringTable(pairs);
        }

        public bool TryGet(string key, out string text)
        {
            if (!string.IsNullOrEmpty(key) && entries.TryGetValue(key, out text)) return true;
            text = key ?? string.Empty;
            return false;
        }

        public string Get(string key)
        {
            if (string.IsNullOrEmpty(key)) return string.Empty;
            return entries.TryGetValue(key, out var text) ? text : key;
        }

        public string Format(string key, params object[] args)
        {
            string template = Get(key);
            if (args == null || args.Length == 0) return template;
            try
            {
                return string.Format(CultureInfo.InvariantCulture, template, args);
            }
            catch (FormatException)
            {
                return template;
            }
        }

        [Serializable]
        private sealed class JsonPayload
        {
            public JsonEntry[] entries;
        }

        [Serializable]
        private struct JsonEntry
        {
            public string id;
            public string text;
        }
    }
}
