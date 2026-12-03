using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace MochiGrove.TitanMission.Runtime.Attempts
{
    public static class LegacyEggMigration
    {
        // The preparation adapter supplies independently verified provenance against the selected layout,
        // ledger, thermal section and holder chain. Missing and contradictory records cannot create eggs.
        public static bool TryConvert(string attemptId, SandboxEggOwner savedOwner, Guid expectedPhysicalId,
            IReadOnlyList<LegacyEggPlacement> proven, out LegacyEggPlacement placement)
        {
            placement = default;
            if (string.IsNullOrWhiteSpace(attemptId) || expectedPhysicalId == Guid.Empty ||
                !Enum.IsDefined(typeof(SandboxEggOwner), savedOwner) || proven == null || proven.Count != 1)
                return false;

            var row = proven[0];
            if (row.Owner != savedOwner || row.PhysicalId != expectedPhysicalId ||
                (savedOwner == SandboxEggOwner.Player && row.EntryId == Guid.Empty) ||
                string.IsNullOrWhiteSpace(row.ContainerId) || string.IsNullOrWhiteSpace(row.Position.RegionId) ||
                !float.IsFinite(row.Position.Position.x) || !float.IsFinite(row.Position.Position.y) ||
                !float.IsFinite(row.Position.Position.z) || !double.IsFinite(row.Celsius) || row.Celsius < -273.15 ||
                !(row.Freshness > 0 && row.Freshness <= 1) || !(row.Integrity > 0 && row.Integrity <= 1))
                return false;

            var entry = row.EntryId == Guid.Empty ? StableEntry(attemptId, row.PhysicalId) : row.EntryId;
            placement = new LegacyEggPlacement(savedOwner, row.PhysicalId, entry, row.ContainerId, row.Position,
                row.Celsius, row.Freshness, row.Integrity);
            return true;
        }

        private static Guid StableEntry(string attemptId, Guid physical)
        {
            using var sha = SHA256.Create();
            var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes("egg-entry\0" + attemptId + "\0" + physical.ToString("N")));
            return new Guid(new ReadOnlySpan<byte>(bytes, 0, 16));
        }
    }
}
