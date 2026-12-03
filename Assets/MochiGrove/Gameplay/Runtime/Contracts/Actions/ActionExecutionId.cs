using System;

namespace MochiGrove.Gameplay.Runtime.Contracts.Actions
{
    /// <summary>The session action gate assigns one execution identity for action owners, save, and projection.</summary>
    public readonly struct ActionExecutionId : IEquatable<ActionExecutionId>
    {
        public readonly SubjectRef Driver;
        public readonly long Number;
        public ActionExecutionId(SubjectRef driver, long number) => (Driver, Number) = (driver, number);

        public bool Equals(ActionExecutionId other) =>
            Driver.Equals(other.Driver) && Number == other.Number;

        public override bool Equals(object obj) => obj is ActionExecutionId other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Driver, Number);
    }
}
