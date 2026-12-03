using System;
using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    [Serializable]
    public sealed class ReactiveRendererSlots
    {
        [SerializeField] private Renderer renderer;
        [SerializeField] private ReactiveMaterialProfile[] profiles;

        public Renderer Renderer => renderer;
        public ReactiveMaterialProfile[] Profiles => profiles;

        public ReactiveRendererSlots(Renderer renderer, ReactiveMaterialProfile[] profiles)
        {
            this.renderer = renderer;
            this.profiles = profiles;
        }
    }
}
