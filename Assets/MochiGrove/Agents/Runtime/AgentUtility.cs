using System;
using Unity.Profiling;

namespace MochiGrove.Agents.Runtime
{
    public static class AgentUtility
    {
        private static readonly ProfilerMarker EvaluateMarker = new("MochiGrove.Agents.Evaluate");

        // Callers supply one candidate per intent ID. An illegal current intent cannot retain commitment.
        public static string Select(ReadOnlySpan<AgentUtilityCandidate> candidates, string currentId, float switchMargin)
        {
            using var _ = EvaluateMarker.Auto();
            if (!float.IsFinite(switchMargin) || switchMargin < 0)
                throw new ArgumentOutOfRangeException(nameof(switchMargin));

            AgentUtilityCandidate best = default;
            AgentUtilityCandidate current = default;
            foreach (var candidate in candidates)
            {
                if (!candidate.IsLegal) continue;
                if (candidate.Id == currentId) current = candidate;
                if (best.Id == null || candidate.Score > best.Score || candidate.Score == best.Score &&
                    StringComparer.Ordinal.Compare(candidate.Id, best.Id) < 0)
                    best = candidate;
            }
            if (current.Id != null && best.Id != current.Id && (double)best.Score - current.Score <= switchMargin)
                return current.Id;
            return best.Id;
        }
    }
}
