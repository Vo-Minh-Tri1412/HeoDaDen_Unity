using System;
using System.Collections.Generic;

namespace MochiGrove.Agents.Runtime
{
    internal static class AppraisalReadings
    {
        private const StimulusChannel KnownChannels =
            StimulusChannel.Sight | StimulusChannel.Hearing | StimulusChannel.Scent;

        internal static bool IsId(string value) => !string.IsNullOrWhiteSpace(value) && value == value.Trim();

        internal static bool Is01(float value) => float.IsFinite(value) && value >= 0 && value <= 1;

        internal static bool HasUsableChannels(StimulusChannel channels) =>
            channels != StimulusChannel.None && (channels & ~KnownChannels) == 0;

        internal static bool IsWorldPoint(in AgentWorldPoint point) =>
            IsId(point.RegionId) && float.IsFinite(point.Position.x) && float.IsFinite(point.Position.y) &&
            float.IsFinite(point.Position.z);

        internal static bool Contains(IReadOnlyList<string> values, string value)
        {
            if (values == null) return false;
            for (int i = 0; i < values.Count; i++)
                if (values[i] == value) return true;
            return false;
        }

        internal static bool ContainsAll(IReadOnlyList<string> values, IReadOnlyList<string> required)
        {
            if (required == null) return true;
            for (int i = 0; i < required.Count; i++)
                if (!Contains(values, required[i])) return false;
            return true;
        }

        internal static IReadOnlyList<T> Copy<T>(IReadOnlyList<T> values)
        {
            if (values == null || values.Count == 0) return Array.Empty<T>();
            var copy = new T[values.Count];
            for (int i = 0; i < copy.Length; i++) copy[i] = values[i];
            return Array.AsReadOnly(copy);
        }
    }
}
