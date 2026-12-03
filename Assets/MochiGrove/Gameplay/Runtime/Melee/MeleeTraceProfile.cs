using System;

namespace MochiGrove.Gameplay.Runtime.Melee
{
    public sealed class MeleeTraceProfile
    {
        public string Id { get; }
        public float Intensity { get; }
        public float Radius { get; }
        public int Lifetime { get; }

        public MeleeTraceProfile(string id, float intensity, float radius, int lifetime)
        {
            if (string.IsNullOrWhiteSpace(id) || !MeleeRules.Nonnegative(intensity) ||
                !MeleeRules.Nonnegative(radius) || lifetime <= 0) throw new ArgumentException("Invalid Melee trace definition.");
            (Id, Intensity, Radius, Lifetime) = (id, intensity, radius, lifetime);
        }
    }
}
