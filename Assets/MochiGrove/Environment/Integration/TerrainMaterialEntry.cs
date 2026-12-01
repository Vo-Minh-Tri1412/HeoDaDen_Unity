using System;
using MochiGrove.Environment.Runtime;
using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    [Serializable]
    public sealed class TerrainMaterialEntry
    {
        [SerializeField] private string surfaceId;
        [SerializeField] private EnvironmentalMaterialDefinition material;
        [SerializeField] private ReactiveMaterialProfile surfaceProfile;
        public string SurfaceId => surfaceId;
        public EnvironmentalMaterialDefinition Material => material;
        public ReactiveMaterialProfile SurfaceProfile => surfaceProfile;
    }
}
