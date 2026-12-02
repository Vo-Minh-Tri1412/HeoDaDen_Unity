using System;
using UnityEngine;

namespace MochiGrove.Agents.Runtime
{
    [Serializable]
    public struct AppraisalResponse
    {
        [SerializeField] private string intentId;
        [SerializeField] private string requiredCapabilityId;
        [SerializeField] private AgentAttitude minimumAttitude;
        [SerializeField] private AgentAttitude maximumAttitude;
        [SerializeField] private AnimationCurve utilityByDetection;
        [SerializeField] private string dialogueHookId;

        public string IntentId => intentId;
        public string RequiredCapabilityId => requiredCapabilityId;
        public AgentAttitude MinimumAttitude => minimumAttitude;
        public AgentAttitude MaximumAttitude => maximumAttitude;
        public AnimationCurve UtilityByDetection => utilityByDetection;
        public string DialogueHookId => dialogueHookId;
    }
}
