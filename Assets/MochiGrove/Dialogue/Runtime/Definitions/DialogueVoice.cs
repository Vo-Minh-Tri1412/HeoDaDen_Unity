using System;
using MochiGrove.Agents.Runtime;
using UnityEngine;

namespace MochiGrove.Dialogue.Runtime.Definitions
{
    [Serializable]
    public sealed class DialogueVoice
    {
        [SerializeField] private string id;
        [SerializeField] private float rangeMeters = 3f;
        [SerializeField] private double durationSeconds = 3;
        [SerializeField] private double minReadSeconds = 0.5;
        [SerializeField] private AgentTraceDefinition trace;
        [SerializeField] private string cueId;

        public string Id => id;
        public float RangeMeters => rangeMeters;
        public double DurationSeconds => durationSeconds;
        public double MinReadSeconds => minReadSeconds;
        public AgentTraceDefinition Trace => trace;
        public string CueId => cueId;

        public DialogueVoice(string id, float rangeMeters, double durationSeconds, double minReadSeconds, AgentTraceDefinition trace = null, string cueId = null)
        {
            this.id = id;
            this.rangeMeters = rangeMeters;
            this.durationSeconds = durationSeconds;
            this.minReadSeconds = minReadSeconds;
            this.trace = trace;
            this.cueId = cueId;
        }
    }
}
