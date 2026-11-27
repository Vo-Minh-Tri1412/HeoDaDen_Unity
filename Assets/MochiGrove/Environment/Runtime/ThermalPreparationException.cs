using System;

namespace MochiGrove.Environment.Runtime
{
    public sealed class ThermalPreparationException : InvalidOperationException
    {
        public ThermalFailure Failure { get; }
        public ThermalPreparationException(ThermalFailure failure) : base("Environment preparation rejected: " + failure) { Failure = failure; }
    }
}
