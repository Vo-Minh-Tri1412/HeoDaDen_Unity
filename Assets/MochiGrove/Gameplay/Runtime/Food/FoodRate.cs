using System;

namespace MochiGrove.Gameplay.Runtime.Food
{
    /// <summary>Piecewise linear rate with an optional hard lower threshold. Endpoints clamp.</summary>
    public sealed class FoodRate
    {
        private readonly FoodRatePoint[] points;
        private readonly double minimumCelsius;

        public FoodRate(params FoodRatePoint[] points) : this(double.NegativeInfinity, points) { }

        public FoodRate(double minimumCelsius, params FoodRatePoint[] points)
        {
            if (points == null || points.Length == 0 ||
                !(double.IsNegativeInfinity(minimumCelsius) || FoodMath.Celsius(minimumCelsius)))
                throw new ArgumentException("Invalid temperature curve.", nameof(points));
            this.points = (FoodRatePoint[])points.Clone();
            this.minimumCelsius = minimumCelsius;
            for (int i = 0; i < this.points.Length; i++)
            {
                var point = this.points[i];
                if (!FoodMath.Celsius(point.Celsius) || !double.IsFinite(point.Rate) || point.Rate < 0 ||
                    i > 0 && this.points[i - 1].Celsius >= point.Celsius)
                    throw new ArgumentException("Temperature points must be finite and strictly ordered.", nameof(points));
            }
        }

        public double At(double celsius)
        {
            if (celsius < minimumCelsius) return 0;
            if (celsius <= points[0].Celsius) return points[0].Rate;
            for (int i = 1; i < points.Length; i++)
            {
                var right = points[i];
                if (celsius > right.Celsius) continue;
                var left = points[i - 1];
                double fraction = (celsius - left.Celsius) / (right.Celsius - left.Celsius);
                return left.Rate + (right.Rate - left.Rate) * fraction;
            }
            return points[points.Length - 1].Rate;
        }
    }
}
