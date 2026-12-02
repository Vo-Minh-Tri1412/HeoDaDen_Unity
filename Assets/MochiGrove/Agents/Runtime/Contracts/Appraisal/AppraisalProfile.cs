using System;
using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.Agents.Runtime
{
    [CreateAssetMenu(menuName = "MochiGrove/Agents/Appraisal Profile")]
    public sealed class AppraisalProfile : ScriptableObject
    {
        [SerializeField] private AgentArchetype archetype;
        [SerializeField] private AppraisalRule[] rules = Array.Empty<AppraisalRule>();
        [SerializeField] private AppraisalResponse[] responses = Array.Empty<AppraisalResponse>();
        [SerializeField, Min(0)] private float switchMargin;

        public AgentArchetype Archetype => archetype;
        public IReadOnlyList<AppraisalRule> Rules => rules;
        public IReadOnlyList<AppraisalResponse> Responses => responses;
        public float SwitchMargin => switchMargin;
    }
}
