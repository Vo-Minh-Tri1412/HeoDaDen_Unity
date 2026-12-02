using System;

namespace MochiGrove.Agents.Runtime
{
    public readonly struct AgentUtilityCandidate
    {
        public string Id { get; }
        public float Score { get; }
        public bool IsLegal { get; }

        public AgentUtilityCandidate(string id, float score, bool isLegal = true)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Expected an intent ID.", nameof(id));
            if (!float.IsFinite(score)) throw new ArgumentOutOfRangeException(nameof(score));
            Id = id;
            Score = score;
            IsLegal = isLegal;
        }
    }
}
