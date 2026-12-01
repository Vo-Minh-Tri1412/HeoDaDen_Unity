using System;
using MochiGrove.Environment.Runtime;
using MochiGrove.Gameplay.Runtime.WorldObjects;
using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    [CreateAssetMenu(menuName = "MochiGrove/Environment/Influences/Earth Shaping")]
    public sealed class EarthShapingProfile : WorldInfluenceProfile
    {
        [SerializeField] private EnvironmentalMaterialDefinition earthMaterial;
        [SerializeField] private Material earthVisualMaterial;
        [SerializeField, Min(.1f)] private float radius = 1.25f;
        [SerializeField, Min(.01f)] private float volumePerCast = 4f;
        [SerializeField] private Vector3 moundSize = new Vector3(1.45f, 1.05f, 1.35f);
        [SerializeField] private LayerMask groundLayers = ~(1 << 2);

        public override IWorldInfluence Open(in WorldInfluenceContext context)
        {
            if (context.World is not EnvironmentWorldHost host || !earthMaterial ||
                !float.IsFinite(radius) || radius <= 0 || !float.IsFinite(volumePerCast) || volumePerCast <= 0 ||
                moundSize.x <= 0 || moundSize.y <= 0 || moundSize.z <= 0)
                throw new InvalidOperationException("Earth shaping requires an environment host, material, and positive dimensions.");
            return new EarthShapingInfluence(host, earthMaterial, earthVisualMaterial, radius, volumePerCast, moundSize,
                context.Occluders, groundLayers);
        }
    }
}
