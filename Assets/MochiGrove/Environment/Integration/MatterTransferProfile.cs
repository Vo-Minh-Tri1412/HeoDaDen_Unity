using System;
using MochiGrove.Environment.Runtime;
using MochiGrove.Gameplay.Runtime.WorldObjects;
using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    [CreateAssetMenu(menuName = "MochiGrove/Environment/Influences/Move Loose Matter")]
    public sealed class MatterTransferProfile : WorldInfluenceProfile
    {
        [SerializeField] private EnvironmentalMaterialDefinition material;
        [SerializeField, Min(.1f)] private float radius = 1.2f;
        [SerializeField, Min(.01f)] private float volumePerCast = .6f;

        public override IWorldInfluence Open(in WorldInfluenceContext context)
        {
            if (!material || !float.IsFinite(radius) || radius <= 0 ||
                !float.IsFinite(volumePerCast) || volumePerCast <= 0)
                throw new InvalidOperationException("Matter transfer requires a material and positive limits.");
            return new MatterTransferInfluence(material, radius, volumePerCast, context.Occluders);
        }
    }
}
