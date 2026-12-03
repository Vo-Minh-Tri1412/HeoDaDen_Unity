using System;

namespace MochiGrove.Gameplay.Runtime.Melee
{
    /// <summary>Piecewise linear definition, with inputs sampled in [0,1].</summary>
    public sealed class MeleeCurve
    {
        private readonly (float x, float y)[] points;

        public MeleeCurve(params (float x, float y)[] points)
        {
            if (points == null || points.Length == 0) throw new ArgumentException("Curve has no points.");
            this.points = ((float x, float y)[])points.Clone();
            for (int i = 0; i < points.Length; i++)
                if (!MeleeRules.Unit(points[i].x) || !float.IsFinite(points[i].y) ||
                    (i > 0 && points[i - 1].x >= points[i].x))
                    throw new ArgumentException("Invalid or unordered curve point.");
        }

        public float Sample(float x)
        {
            if (x <= points[0].x) return points[0].y;
            for (int i = 1; i < points.Length; i++)
            {
                var a = points[i - 1];
                var b = points[i];
                if (x <= b.x) return (float)(a.y + ((double)b.y - a.y) * ((x - a.x) / (b.x - a.x)));
            }
            return points[points.Length - 1].y;
        }
    }
}
