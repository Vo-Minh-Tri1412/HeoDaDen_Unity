using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Gameplay.Runtime.Food
{
    /// <summary>Producer intent for Information. The adapter binds site and cover once; observation belongs to Perception.</summary>
    public readonly struct FoodTrace
    {
        public readonly FoodTraceKind Kind;
        public readonly SubjectRef Source;
        public readonly ActionEffectKey? Effect;
        public readonly long Tick;
        public readonly long? SiteRevision;
        public readonly float RangeMetres;
        public readonly int LifetimeTicks;
        public readonly double Intensity;
        public readonly bool Remove;

        internal FoodTrace(FoodTraceKind kind, SubjectRef source, ActionEffectKey? effect, long tick,
            FoodTraceSpec spec, double intensity, bool remove, long? siteRevision) =>
            (Kind, Source, Effect, Tick, RangeMetres, LifetimeTicks, Intensity, Remove, SiteRevision) =
            (kind, source, effect, tick, spec.RangeMetres, spec.LifetimeTicks, intensity, remove, siteRevision);

        internal static int Compare(FoodTrace left, FoodTrace right)
        {
            int order = left.Tick.CompareTo(right.Tick);
            if (order == 0) order = left.Source.Kind.CompareTo(right.Source.Kind);
            if (order == 0) order = System.StringComparer.Ordinal.Compare(left.Source.InstanceId, right.Source.InstanceId);
            if (order == 0) order = left.Source.Generation.CompareTo(right.Source.Generation);
            if (order == 0) order = left.Kind.CompareTo(right.Kind);
            if (order == 0) order = left.Remove.CompareTo(right.Remove);
            if (order == 0 && left.Effect is ActionEffectKey first && right.Effect is ActionEffectKey second)
                order = FoodAction.Compare(first.Execution, second.Execution);
            return order;
        }
    }
}
