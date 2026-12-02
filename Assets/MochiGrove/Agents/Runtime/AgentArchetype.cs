using System;
using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.Agents.Runtime
{
    [CreateAssetMenu(menuName = "MochiGrove/Agents/Archetype")]
    public sealed class AgentArchetype : ScriptableObject
    {
        [SerializeField] private string contentId;
        [SerializeField] private AgentBodyPlan body;
        [SerializeField] private string[] capabilities = Array.Empty<string>();
        [SerializeField] private AgentNeeds needsPerSecond;
        [SerializeField, Min(0)] private float restRecoveryPerSecond;
        [SerializeField] private AgentSenses senses;
        [SerializeField] private AgentUtilityCurve[] utilityCurves = Array.Empty<AgentUtilityCurve>();
        [SerializeField] private AgentScheduleProfile schedule = AgentScheduleProfile.Default;

        public string ContentId => contentId;
        public AgentBodyPlan Body => body;
        public IReadOnlyList<string> Capabilities => capabilities;
        public AgentNeeds NeedsPerSecond => needsPerSecond;
        public float RestRecoveryPerSecond => restRecoveryPerSecond;
        public AgentSenses Senses => senses;
        public IReadOnlyList<AgentUtilityCurve> UtilityCurves => utilityCurves;
        public AgentScheduleProfile Schedule => schedule;

        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(contentId) || contentId != contentId.Trim() || !body ||
                !needsPerSecond.IsFinite || !senses.IsValid || !schedule.IsValid ||
                !float.IsFinite(restRecoveryPerSecond) || restRecoveryPerSecond < 0)
                throw new InvalidOperationException("Invalid agent archetype: " + contentId);
            body.Validate();

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (string capability in capabilities)
                if (string.IsNullOrWhiteSpace(capability) || !ids.Add(capability))
                    throw new InvalidOperationException("Invalid or duplicate capability: " + capability);
            ids.Clear();
            foreach (var input in utilityCurves)
                if (string.IsNullOrWhiteSpace(input.InputId) || !ids.Add(input.InputId) || input.Curve == null)
                    throw new InvalidOperationException("Invalid or duplicate utility input: " + input.InputId);
        }
    }
}
