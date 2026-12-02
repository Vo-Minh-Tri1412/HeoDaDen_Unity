using UnityEngine;

namespace MochiGrove.Agents.Runtime
{
    [CreateAssetMenu(menuName = "MochiGrove/Agents/Observable Signal")]
    public sealed class AgentSignalDefinition : ScriptableObject
    {
        [SerializeField] private string id;
        [SerializeField] private StimulusChannel channels;

        public string Id => id;
        public StimulusChannel Channels => channels;
    }
}
