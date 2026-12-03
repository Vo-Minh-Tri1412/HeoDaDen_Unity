using System;

namespace MochiGrove.Audio.Runtime
{
    public sealed class ImpactDefinition
    {
        public string ImpactProfileId { get; }
        public string FirstMaterialId { get; }
        public string SecondMaterialId { get; }
        public bool Symmetric { get; }
        public string ProfileId { get; }
        public ImpactSeverityUnit Unit { get; }
        public float MaterialGain { get; }

        public ImpactDefinition(string impactProfileId, string firstMaterialId, string secondMaterialId,
            bool symmetric, string profileId, ImpactSeverityUnit unit, float materialGain)
        {
            if (!AcousticValue.Id(impactProfileId) || !AcousticValue.Id(firstMaterialId) ||
                !AcousticValue.Id(secondMaterialId) || !AcousticValue.Id(profileId) ||
                !Enum.IsDefined(typeof(ImpactSeverityUnit), unit) || !AcousticValue.InRange(materialGain, 2))
                throw new ArgumentException("Invalid impact definition.");

            (ImpactProfileId, FirstMaterialId, SecondMaterialId, Symmetric, ProfileId, Unit, MaterialGain) =
                (impactProfileId, firstMaterialId, secondMaterialId, symmetric, profileId, unit, materialGain);
        }

        public static float KineticEnergyJoules(float massKg, float normalSpeedMetersPerSecond)
        {
            if (!AcousticValue.NonNegative(massKg) || !AcousticValue.NonNegative(normalSpeedMetersPerSecond))
                throw new ArgumentException("Contact mass and normal speed must be finite and nonnegative.");

            double energy = 0.5 * massKg * normalSpeedMetersPerSecond * normalSpeedMetersPerSecond;
            if (energy > float.MaxValue) throw new ArgumentOutOfRangeException(nameof(normalSpeedMetersPerSecond));
            return (float)energy;
        }
    }
}
