namespace MochiGrove.Environment.Runtime
{
    internal readonly struct ThermalQuadrature
    {
        internal readonly double Value;
        internal readonly int GeometricHits;
        internal ThermalQuadrature(double value, int hits) { Value = value; GeometricHits = hits; }
    }
}
