using System;
using MochiGrove.Gameplay.Runtime.WorldObjects;
using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    [CreateAssetMenu(menuName = "MochiGrove/Environment/Influences/Illumination")]
    public sealed class IlluminationInfluenceProfile : WorldInfluenceProfile
    {
        [SerializeField, Min(.2f)] private float radius = 3.5f;
        [SerializeField, Range(-1, 1)] private float strength = .6f;
        [SerializeField, Min(.1f)] private float seconds = 6;

        public override IWorldInfluence Open(in WorldInfluenceContext context)
        {
            if (context.World is not EnvironmentWorldHost host || !(radius >= .2f) || !(seconds >= .1f) ||
                !float.IsFinite(strength) || !float.IsFinite(radius) || !float.IsFinite(seconds))
                throw new InvalidOperationException("Illumination requires a world, a bounded radius and a finite duration.");
            return new IlluminationInfluence(host, radius, strength, seconds);
        }
    }
}
