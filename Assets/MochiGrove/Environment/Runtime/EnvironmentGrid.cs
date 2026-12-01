using System;
using UnityEngine;

namespace MochiGrove.Environment.Runtime
{
    public readonly struct EnvironmentGrid
    {
        public double Spacing { get; }
        public double OriginX { get; }
        public double OriginZ { get; }
        public int SamplesPerRegion { get; }
        public EnvironmentGrid(double spacing, double originX, double originZ, int samplesPerRegion)
        {
            if (!ThermalMaterial.Positive(spacing) || !ThermalMaterial.Finite(originX) || !ThermalMaterial.Finite(originZ) || samplesPerRegion < 1)
                throw new ArgumentException("Invalid environment grid.");
            Spacing = spacing; OriginX = originX; OriginZ = originZ; SamplesPerRegion = samplesPerRegion;
        }
        public int X(double world) => checked((int)Math.Floor((world - OriginX) / Spacing));
        public int Z(double world) => checked((int)Math.Floor((world - OriginZ) / Spacing));
        public int Y(double world) => checked((int)Math.Floor(world / Spacing));
        public Vector3 AirCentre(int x, int y, int z) => new Vector3((float)(OriginX + (x + 0.5) * Spacing), (float)((y + 0.5) * Spacing), (float)(OriginZ + (z + 0.5) * Spacing));
        public Vector3 SurfaceCentre(int x, float height, int z) => new Vector3((float)(OriginX + (x + 0.5) * Spacing), height, (float)(OriginZ + (z + 0.5) * Spacing));
        public EnvironmentRegion Region(int x, int z) => new EnvironmentRegion(FloorDivide(x, SamplesPerRegion), FloorDivide(z, SamplesPerRegion));
        public static int FloorDivide(int value, int divisor) { int result = value / divisor; return value % divisor < 0 ? result - 1 : result; }
    }
}
