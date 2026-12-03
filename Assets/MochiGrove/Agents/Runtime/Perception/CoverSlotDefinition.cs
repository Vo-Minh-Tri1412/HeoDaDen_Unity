using System;
using UnityEngine;

namespace MochiGrove.Agents.Runtime
{
    public readonly struct CoverSlotDefinition
    {
        public string Id { get; }
        public Vector2 OpeningMeters { get; }
        public float VolumeCubicMeters { get; }
        public float MaxMassKg { get; }

        public CoverSlotDefinition(string id, Vector2 openingMeters, float volumeCubicMeters, float maxMassKg)
        {
            if (!AppraisalReadings.IsId(id) || !Positive(openingMeters.x) || !Positive(openingMeters.y) ||
                !Positive(volumeCubicMeters) || !Positive(maxMassKg))
                throw new ArgumentException("Invalid container slot definition.");
            (Id, OpeningMeters, VolumeCubicMeters, MaxMassKg) = (id, openingMeters, volumeCubicMeters, maxMassKg);
        }

        internal bool Fits(Vector2 crossSection, float volume, float mass) =>
            Positive(crossSection.x) && Positive(crossSection.y) && Positive(volume) && Positive(mass) &&
            crossSection.x <= OpeningMeters.x && crossSection.y <= OpeningMeters.y &&
            volume <= VolumeCubicMeters && mass <= MaxMassKg;

        private static bool Positive(float value) => float.IsFinite(value) && value > 0;
    }
}
