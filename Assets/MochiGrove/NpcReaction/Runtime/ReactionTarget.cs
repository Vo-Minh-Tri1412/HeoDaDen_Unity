using UnityEngine;

namespace MochiGrove.NpcReaction.Runtime
{
    [DisallowMultipleComponent]
    public sealed class ReactionTarget : MonoBehaviour
    {
        [SerializeField] private string identity;
        [SerializeField] private Transform[] samples;
        public string Identity => identity;
        public int SampleCount => samples?.Length ?? 0;
        public Transform Sample(int index) => samples[index];

        internal bool IsValid()
        {
            if (string.IsNullOrWhiteSpace(identity) || SampleCount == 0) return false;
            foreach (var sample in samples) if (!sample || !sample.IsChildOf(transform)) return false;
            return true;
        }
    }
}
