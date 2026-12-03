using System;
using System.Collections.Generic;

namespace MochiGrove.Gameplay.Runtime.Melee
{
    public sealed class MeleeCoverageProfile
    {
        private readonly HashSet<string> parts;
        private readonly (float blunt, float cut, float pierce, float impact) transmission;
        private readonly (float start, float width, bool axial) sector;

        public string Id { get; }
        public string SurfaceId { get; }

        // Empty part list declares a whole-body row. Axial directions use explicitly authored rows.
        public MeleeCoverageProfile(string id, string surfaceId, IEnumerable<string> exactParts,
            (float start, float width, bool axial) sector,
            (float blunt, float cut, float pierce, float impact) transmission)
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(surfaceId) || exactParts == null ||
                !(sector.start >= -180 && sector.start < 180 && sector.width >= 0 && sector.width <= 360) ||
                (sector.width == 0 && !sector.axial) ||
                !MeleeRules.Unit(transmission.blunt) || !MeleeRules.Unit(transmission.cut) ||
                !MeleeRules.Unit(transmission.pierce) || !MeleeRules.Unit(transmission.impact))
                throw new ArgumentException("Invalid Melee coverage definition.");

            parts = new HashSet<string>(StringComparer.Ordinal);
            foreach (string part in exactParts)
                if (string.IsNullOrWhiteSpace(part) || !parts.Add(part))
                    throw new ArgumentException("Invalid or repeated coverage part.");

            (Id, SurfaceId, this.sector, this.transmission) = (id, surfaceId, sector, transmission);
        }

        public bool Covers(string part, bool exact, float? azimuth)
        {
            if (exact ? !parts.Contains(part) : parts.Count != 0) return false;
            if (!azimuth.HasValue) return sector.axial;
            if (!float.IsFinite(azimuth.Value)) return false;
            float offset = (azimuth.Value - sector.start) % 360;
            if (offset < 0) offset += 360;
            return offset < sector.width;
        }

        internal (float damage, float impact) Transmission(MeleeChannel channel) =>
            (channel == MeleeChannel.Blunt ? transmission.blunt :
                channel == MeleeChannel.Cut ? transmission.cut : transmission.pierce, transmission.impact);
    }
}
