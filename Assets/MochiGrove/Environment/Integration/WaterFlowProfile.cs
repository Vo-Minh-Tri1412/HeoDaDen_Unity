using System;
using MochiGrove.Environment.Runtime;
using MochiGrove.Gameplay.Runtime.WorldObjects;
using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    [CreateAssetMenu(menuName = "MochiGrove/Environment/Influences/Water Flow")]
    public sealed class WaterFlowProfile : WorldInfluenceProfile
    {
        [SerializeField] private EnvironmentalMaterialDefinition waterMaterial;
        [SerializeField] private Material waterVisualMaterial;
        [SerializeField] private Material iceVisualMaterial;
        [SerializeField, Min(.1f)] private float radius = 1.4f;
        [SerializeField, Min(.01f)] private float volumePerCast = 4f;
        [SerializeField] private Vector3 puddleSize = new Vector3(1.65f, .16f, 1.65f);
        [SerializeField] private LayerMask groundLayers = ~(1 << 2);
        public EnvironmentalMaterialDefinition WaterMaterial => waterMaterial;
        public Material WaterVisualMaterial => waterVisualMaterial;
        public float VolumePerCast => volumePerCast;

        public override IWorldInfluence Open(in WorldInfluenceContext context)
        {
            if (context.World is not EnvironmentWorldHost host || !waterMaterial ||
                !float.IsFinite(radius) || radius <= 0 || !float.IsFinite(volumePerCast) || volumePerCast <= 0 ||
                puddleSize.x <= 0 || puddleSize.y <= 0 || puddleSize.z <= 0)
                throw new InvalidOperationException("Water flow requires an environment host, material, and positive dimensions.");
            return new WaterFlowInfluence(host, waterMaterial, waterVisualMaterial, iceVisualMaterial,
                radius, volumePerCast, puddleSize, context.Occluders, groundLayers);
        }
    }
}
