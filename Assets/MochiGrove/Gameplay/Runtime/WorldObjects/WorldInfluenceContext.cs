using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.WorldObjects
{
    /// <summary>Source lifetime and space available before an influence starts.</summary>
    public readonly struct WorldInfluenceContext
    {
        public Component World { get; }
        public LayerMask Occluders { get; }
        public Bounds Footprint { get; }
        public int ActorId { get; }
        public long ExecutionId { get; }
        public int EffectIndex { get; }
        public double MaximumTravelSeconds { get; }
        public IReadOnlyList<Vector3> Path { get; }

        public WorldWind Wind => (World as IWorldWindSource)?.Wind;

        public WorldInfluenceContext(Component world, LayerMask occluders, Bounds footprint,
            int actorId, long executionId, int effectIndex, double maximumTravelSeconds,
            IReadOnlyList<Vector3> path = null)
        {
            World = world;
            Occluders = occluders;
            Footprint = footprint;
            ActorId = actorId;
            ExecutionId = executionId;
            EffectIndex = effectIndex;
            MaximumTravelSeconds = maximumTravelSeconds;
            Path = path;
        }
    }
}
