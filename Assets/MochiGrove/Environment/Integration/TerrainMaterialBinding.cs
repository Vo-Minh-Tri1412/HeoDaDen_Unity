using System;
using System.Collections.Generic;
using MochiGrove.Environment.Runtime;
using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    [CreateAssetMenu(menuName = "MochiGrove/Environment/Terrain Physical Mapping")]
    public sealed class TerrainMaterialBinding : ScriptableObject
    {
        [SerializeField] private TerrainMaterialEntry[] surfaces;
        [SerializeField] private EnvironmentalMaterialDefinition air;
        [SerializeField] private bool calibrationDataOnly = true;
        [SerializeField] private TerrainMaterialOverride[] localOverrides = Array.Empty<TerrainMaterialOverride>();
        public bool CalibrationDataOnly => calibrationDataOnly;
        public ThermalMixture AirSnapshot() { Validate(); return new ThermalMixture(air.Snapshot()); }
        public Dictionary<string, ThermalMaterial> Snapshot()
        {
            Validate(); var result = new Dictionary<string, ThermalMaterial>(StringComparer.Ordinal);
            foreach (var entry in surfaces) result.Add(entry.SurfaceId, entry.Material.Snapshot());
            return result;
        }
        public Dictionary<string, ReactiveMaterialProfile> SurfaceProfileSnapshot()
        {
            Validate(); var result = new Dictionary<string, ReactiveMaterialProfile>(StringComparer.Ordinal);
            foreach (var entry in surfaces)
                if (entry.SurfaceProfile) result.Add(entry.SurfaceId, entry.SurfaceProfile);
            return result;
        }
        public TerrainMaterialRegion[] OverrideSnapshot()
        {
            var result = new TerrainMaterialRegion[localOverrides?.Length ?? 0];
            for (int i = 0; i < result.Length; ++i)
            {
                if (localOverrides[i] == null) throw new InvalidOperationException("Null physical terrain override.");
                result[i] = localOverrides[i].Snapshot();
                for (int j = 0; j < i; ++j) if (result[j].WorldXZ.Overlaps(result[i].WorldXZ))
                    throw new InvalidOperationException("Physical terrain overrides overlap; author an unambiguous half-open partition.");
            }
            return result;
        }
        public void Validate()
        {
            if (air == null || surfaces == null || surfaces.Length == 0) throw new InvalidOperationException("Explicit air and terrain physical mappings required.");
            air.Snapshot(); var ids = new HashSet<string>(StringComparer.Ordinal);
            OverrideSnapshot();
            foreach (var entry in surfaces)
            {
                if (entry == null || string.IsNullOrWhiteSpace(entry.SurfaceId) || entry.Material == null || !ids.Add(entry.SurfaceId))
                    throw new InvalidOperationException("Missing/duplicate physical SurfaceId mapping.");
                entry.Material.Snapshot();
            }
        }
    }
}
