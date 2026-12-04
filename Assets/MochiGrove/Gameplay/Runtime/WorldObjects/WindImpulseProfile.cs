using System;
using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.WorldObjects
{
    [CreateAssetMenu(menuName = "MochiGrove/Gameplay/Influences/Wind Impulse")]
    public sealed class WindImpulseProfile : WorldInfluenceProfile
    {
        [SerializeField, Min(.05f)] private float radius = 1.1f;
        [SerializeField, Min(.1f)] private float impulse = 54;
        [SerializeField] private LayerMask targetLayers = ~0;
        public float Impulse => impulse;
        public LayerMask TargetLayers => targetLayers;

        public override IWorldInfluence Open(in WorldInfluenceContext context)
        {
            if (!float.IsFinite(radius) || radius <= 0 || !float.IsFinite(impulse) || impulse <= 0)
                throw new InvalidOperationException("Wind requires a positive radius and impulse.");
            return new WindImpulseInfluence(radius, impulse, targetLayers, context.Occluders,
                context.World as IWorldMatterActivator, context.Wind);
        }
    }
}
