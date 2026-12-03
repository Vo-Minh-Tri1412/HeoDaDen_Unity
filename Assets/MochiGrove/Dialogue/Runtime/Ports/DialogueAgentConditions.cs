using System;
using MochiGrove.Agents.Runtime;
using MochiGrove.Dialogue.Runtime.Definitions;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Dialogue.Runtime.Ports
{
    /// <summary>Checks public bands using current observer-qualified readings owned by Agents.</summary>
    public sealed class DialogueAgentConditions
    {
        private readonly Func<SubjectRef, long, string> readAlertLevel;
        private readonly Func<SubjectRef, SubjectRef, long, AgentAttitude?> readAttitude;

        public DialogueAgentConditions(Func<SubjectRef, long, string> readAlertLevel,
            Func<SubjectRef, SubjectRef, long, AgentAttitude?> readAttitude)
        {
            this.readAlertLevel = readAlertLevel ?? throw new ArgumentNullException(nameof(readAlertLevel));
            this.readAttitude = readAttitude ?? throw new ArgumentNullException(nameof(readAttitude));
        }

        public DialogueTruth Evaluate(in DialogueConditionRead query)
        {
            if (query.Predicate == DialoguePredicate.AlertLevel)
            {
                string known = readAlertLevel(query.Subject, query.Tick);
                if (!IsAlertLevel(known) || !IsAlertLevel(query.OperandId))
                    return DialogueTruth.Unknown;
                return known == query.OperandId ? DialogueTruth.True : DialogueTruth.False;
            }
            if (query.Predicate != DialoguePredicate.AttitudeBand || !query.Other.HasValue)
                return DialogueTruth.Unknown;
            var desired = query.OperandId switch
            {
                nameof(AgentAttitude.Normal) => (AgentAttitude?)AgentAttitude.Normal,
                nameof(AgentAttitude.Attentive) => AgentAttitude.Attentive,
                nameof(AgentAttitude.Suspicious) => AgentAttitude.Suspicious,
                nameof(AgentAttitude.Alarmed) => AgentAttitude.Alarmed,
                nameof(AgentAttitude.Hostile) => AgentAttitude.Hostile,
                _ => null
            };
            if (!desired.HasValue)
                return DialogueTruth.Unknown;
            var current = readAttitude(query.Subject, query.Other.Value, query.Tick);
            if (!(current is >= AgentAttitude.Normal and <= AgentAttitude.Hostile))
                return DialogueTruth.Unknown;
            return current.Value == desired ? DialogueTruth.True : DialogueTruth.False;
        }

        internal static bool IsAlertLevel(string value) => value == "C0" || value == "C1" || value == "C2" || value == "C3";
    }
}
