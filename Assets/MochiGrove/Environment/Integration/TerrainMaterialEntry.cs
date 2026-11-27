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
        public string SurfaceId => surfaceId;
        public EnvironmentalMaterialDefinition Material => material;
    }
}
