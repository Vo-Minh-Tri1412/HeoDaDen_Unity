using System;
using UnityEngine;

namespace MochiGrove.World.Runtime.Ecosystem
{
    [Serializable]
    public sealed class EcosystemReactiveSlot
    {
        [Tooltip("Imported material to match, across LODs. Leave empty to match any material.")]
        [SerializeField] private Material sourceMaterial;
        [Tooltip("Renderer material index. -1 matches all slots using the selected material.")]
        [SerializeField, Min(-1)] private int materialSlot = -1;
        // The editor field and bake enforce ReactiveMaterialProfile without coupling World.Runtime to Integration.
        [SerializeField] private ScriptableObject profile;

        public Material SourceMaterial => sourceMaterial;
        public int MaterialSlot => materialSlot;
        public ScriptableObject Profile => profile;
    }
}
