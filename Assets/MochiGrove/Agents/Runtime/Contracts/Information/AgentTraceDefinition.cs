using UnityEngine;

namespace MochiGrove.Agents.Runtime
{
    [CreateAssetMenu(menuName = "MochiGrove/Agents/Trace")]
    public sealed class AgentTraceDefinition : ScriptableObject
    {
        [SerializeField] private string id;
        [SerializeField] private StimulusChannel channels;
        [SerializeField, Min(0)] private float defaultIntensity;
        [SerializeField, Min(0)] private float rangeMeters;
        [SerializeField, Min(1)] private int lifetimeTicks;

        public string Id => id;
        public StimulusChannel Channels => channels;
        public float DefaultIntensity => defaultIntensity;
        public float RangeMeters => rangeMeters;
        public int LifetimeTicks => lifetimeTicks;
    }
}
