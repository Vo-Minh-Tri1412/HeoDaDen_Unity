using System;
using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    /// <summary>Authoring labels for renderer slots. Contains no per-instance simulation state.</summary>
    [DisallowMultipleComponent]
    public sealed class ReactiveMaterialMap : MonoBehaviour
    {
        [SerializeField] private ReactiveMaterialProfile primaryProfile;
        [SerializeField] private ReactiveRendererSlots[] renderers = Array.Empty<ReactiveRendererSlots>();

        public ReactiveMaterialProfile PrimaryProfile => primaryProfile;

        public void Configure(ReactiveMaterialProfile primary, ReactiveRendererSlots[] slots)
        {
            primaryProfile = primary;
            renderers = slots ?? throw new ArgumentNullException(nameof(slots));
        }

        public ReactiveMaterialProfile ProfileFor(Renderer renderer, int slot)
        {
            if (!renderer || slot < 0) return null;
            foreach (var entry in renderers)
                if (entry.Renderer == renderer && slot < entry.Profiles.Length)
                    return entry.Profiles[slot];
            return null;
        }
    }
}
