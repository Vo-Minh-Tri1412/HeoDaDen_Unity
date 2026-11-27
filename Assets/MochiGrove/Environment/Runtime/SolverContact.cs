namespace MochiGrove.Environment.Runtime
{
    internal readonly struct SolverContact
    {
        internal int A { get; }
        internal int B { get; }
        internal double Conductance { get; }
        internal SolverContact(int a, int b, double conductance) { A = a; B = b; Conductance = conductance; }
    }
}
