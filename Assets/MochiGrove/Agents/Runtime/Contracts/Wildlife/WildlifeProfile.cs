using System;
using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.Agents.Runtime
{
    [CreateAssetMenu(menuName = "MochiGrove/Agents/Wildlife Profile")]
    public sealed class WildlifeProfile : ScriptableObject
    {
        [SerializeField] private AgentArchetype archetype;
        [SerializeField] private string[] avoidThreatTags = Array.Empty<string>();
        [SerializeField] private string avoidIntentId;
        [SerializeField, Min(0)] private float switchMargin;
        [SerializeField] private WildlifeIntent[] intents = Array.Empty<WildlifeIntent>();

        public AgentArchetype Archetype => archetype;
        public IReadOnlyList<string> AvoidThreatTags => avoidThreatTags;
        public string AvoidIntentId => avoidIntentId;
        public float SwitchMargin => switchMargin;
        public IReadOnlyList<WildlifeIntent> Intents => intents;
    }
}
