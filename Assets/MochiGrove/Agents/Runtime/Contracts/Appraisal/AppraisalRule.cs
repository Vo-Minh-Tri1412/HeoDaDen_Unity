using System;
using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.Agents.Runtime
{
    [Serializable]
    public struct AppraisalRule
    {
        [SerializeField] private AgentSignalDefinition signal;
        [SerializeField] private string[] qualifierIds;
        [SerializeField] private StimulusChannel channels;
        [SerializeField, Min(0)] private float minimumStrength;
        [SerializeField] private string relationId;
        [SerializeField] private string temperamentId;
        [SerializeField] private string[] requiredMemoryTags;
        [SerializeField] private string[] requiredPlaceTags;
        [SerializeField] private bool restrictHours;
        [SerializeField, Range(0, 24)] private float startHour;
        [SerializeField, Range(0, 24)] private float endHour;
        [SerializeField] private int attitudeSteps;
        [SerializeField] private int priority;

        public AgentSignalDefinition Signal => signal;
        public IReadOnlyList<string> QualifierIds => qualifierIds ?? Array.Empty<string>();
        public StimulusChannel Channels => channels;
        public float MinimumStrength => minimumStrength;
        public string RelationId => relationId;
        public string TemperamentId => temperamentId;
        public IReadOnlyList<string> RequiredMemoryTags => requiredMemoryTags ?? Array.Empty<string>();
        public IReadOnlyList<string> RequiredPlaceTags => requiredPlaceTags ?? Array.Empty<string>();
        public bool RestrictHours => restrictHours;
        public float StartHour => startHour;
        public float EndHour => endHour;
        public int AttitudeSteps => attitudeSteps;
        public int Priority => priority;
    }
}
