using System;
using MochiGrove.Gameplay.Runtime.Timing;
using UnityEngine;

namespace MochiGrove.PlayerFoundation.Runtime.Burst
{
    public readonly struct BurstFlareState
    {
        public readonly BurstPlan Plan;
        public readonly string TraceId, TraceKindId;
        public readonly float Height, Speed, Range, Intensity;

        public BurstFlareState(in BurstPlan plan, string traceId, string traceKindId, float height, float speed,
            float range, float intensity) =>
            (Plan, TraceId, TraceKindId, Height, Speed, Range, Intensity) =
            (plan, traceId, traceKindId, height, speed, range, intensity);

        public bool ActiveAt(long tick) => tick >= Plan.Tick && tick < Plan.EndTick;

        public Vector3 PositionAt(long tick) => Plan.Origin + Vector3.up *
            (float)Math.Min(Height, Speed * SimulationClock.StepSeconds * Math.Max(0, tick - Plan.Tick));
    }
}
