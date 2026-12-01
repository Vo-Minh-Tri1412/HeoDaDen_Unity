using System;
using MochiGrove.Environment.Integration;
using UnityEngine;
using UnityEngine.Rendering;

namespace MochiGrove.TitanMission.Editor
{
    /// <summary>Data mapping a source vegetation/rock asset to its LOD threshold, shadow mode, and reactive material profile.</summary>
    [Serializable]
    public sealed class VegetationPaletteEntry
    {
        public GameObject sourcePrefab;
        public ReactiveMaterialProfile materialProfile;
        [Range(0.001f, 0.5f)] public float lodCullHeight = 0.004f;
        public ShadowCastingMode shadowCasting = ShadowCastingMode.On;
        public bool addTrunkCollider;
        public bool addSolidBoxCollider;
        public bool disableInstance;
        public bool flexibleTrigger;
    }
}
