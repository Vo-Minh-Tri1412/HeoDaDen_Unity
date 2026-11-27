namespace MochiGrove.Environment.Runtime
{
    internal readonly struct ThermalContact
    {
        internal ThermalContactKey Key { get; }
        internal ThermalNode A { get; }
        internal ThermalNode B { get; }
        internal double Conductance { get; }
        internal ThermalContact(ThermalContactKey key, ThermalNode a, ThermalNode b, double conductance)
        { Key = key; A = a; B = b; Conductance = conductance; }
        internal bool Active => A.Active && B.Active && !A.Destroyed && !B.Destroyed;
    }
}
