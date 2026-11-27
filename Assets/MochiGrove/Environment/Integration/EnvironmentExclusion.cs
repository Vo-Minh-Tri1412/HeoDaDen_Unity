using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    // Explicit classification for diagnostics/presentation-only geometry, never an implicit material fallback.
    public sealed class EnvironmentExclusion : MonoBehaviour
    {
        [SerializeField, TextArea] private string reason;
        public string Reason => reason;
    }
}
