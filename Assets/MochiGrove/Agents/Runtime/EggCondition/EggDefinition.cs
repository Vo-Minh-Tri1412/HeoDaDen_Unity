using System;
using UnityEngine;

namespace MochiGrove.Agents.Runtime.EggCondition
{
    public sealed class EggDefinition
    {
        private readonly Vector2[] decay, emission, damage;

        public string Id { get; }

        public EggDefinition(string id, Vector2[] decay, Vector2[] emission, Vector2[] damage)
        {
            if (string.IsNullOrWhiteSpace(id) || id != id.Trim())
                throw new ArgumentException("Expected a stable egg definition ID.", nameof(id));
            Id = id;
            this.decay = CopyCurve(decay, -273.15f, float.MaxValue, false);
            this.emission = CopyCurve(emission, -273.15f, float.MaxValue, false);
            this.damage = CopyCurve(damage, 0, 1, true);
        }

        public double DecayPerSecond(double celsius) => Sample(decay, celsius);
        public float Emission(double celsius) => (float)Sample(emission, celsius);
        public double Damage(float joules) => Sample(damage, joules);

        private static Vector2[] CopyCurve(Vector2[] keys, float minimumX, float maximumY, bool damage)
        {
            if (keys == null || keys.Length < 2 || damage && !keys[0].Equals(Vector2.zero))
                throw new ArgumentException("Expected at least two curve points and zero damage at zero energy.");
            for (int i = 0; i < keys.Length; i++)
            {
                var key = keys[i];
                if (!float.IsFinite(key.x) || !float.IsFinite(key.y) || key.x < minimumX || key.y < 0 ||
                    key.y > maximumY || i > 0 && (key.x <= keys[i - 1].x || damage && key.y < keys[i - 1].y))
                    throw new ArgumentException("Egg curve points are outside the supported domain or order.");
            }
            return (Vector2[])keys.Clone();
        }

        private static double Sample(Vector2[] keys, double input)
        {
            if (input <= keys[0].x) return keys[0].y;
            for (int i = 1; i < keys.Length; i++)
            {
                if (input > keys[i].x) continue;
                Vector2 left = keys[i - 1], right = keys[i];
                return left.y + (input - left.x) / ((double)right.x - left.x) * ((double)right.y - left.y);
            }
            return keys[^1].y;
        }
    }
}
