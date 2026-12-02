using System;
using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.Agents.Runtime
{
    [Serializable]
    public struct WildlifeIntent
    {
        [SerializeField] private string id;
        [SerializeField] private string requiredCapabilityId;
        [SerializeField] private string[] requiredPerceivedTags;
        [SerializeField] private string worldEffectId;
        [SerializeField] private AgentTraceDefinition emittedTrace;
        [SerializeField] private AgentUtilityCurve[] utility;

        public string Id => id;
        public string RequiredCapabilityId => requiredCapabilityId;
        public IReadOnlyList<string> RequiredPerceivedTags => requiredPerceivedTags ?? Array.Empty<string>();
        public string WorldEffectId => worldEffectId;
        public AgentTraceDefinition EmittedTrace => emittedTrace;
        public IReadOnlyList<AgentUtilityCurve> Utility => utility ?? Array.Empty<AgentUtilityCurve>();
    }
}
