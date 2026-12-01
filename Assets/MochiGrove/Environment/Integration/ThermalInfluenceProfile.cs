using System;
using MochiGrove.Environment.Runtime;
using MochiGrove.Gameplay.Runtime.WorldObjects;
using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    [CreateAssetMenu(menuName = "MochiGrove/Environment/Influences/Heat Transfer")]
    public sealed class ThermalInfluenceProfile : WorldInfluenceProfile
    {
        [SerializeField] private ThermalSourceProfile source;
        [SerializeField, Min(0)] private float impactExposureSeconds;

        public override IWorldInfluence Open(in WorldInfluenceContext context)
        {
            if (context.World is not EnvironmentWorldHost host || !source)
                throw new InvalidOperationException("Heat transfer requires a thermal host and source profile.");
            return ThermalWorldInfluence.Open(host, context, source.Snapshot(), impactExposureSeconds);
        }
    }
}
