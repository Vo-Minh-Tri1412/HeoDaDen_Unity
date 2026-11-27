namespace MochiGrove.Environment.Runtime
{
    internal sealed class ThermalSourceSlot
    {
        internal SourceIdentity Identity;
        internal long Generation;
        internal long LastCommand;
        internal bool Active, Closing;
    }
}
