using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Actions;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.PlayerFoundation.Tests.EditMode.Burst
{
    internal sealed class BurstTestGate : IActionParticipation
    {
        private readonly Dictionary<SubjectRef, ActionExecutionId> active = new();
        public bool TryAcquire(in ActionExecutionId execution, ActionKind kind, SubjectRef? partner) =>
            active.TryAdd(execution.Driver, execution);
        public bool Owns(in ActionExecutionId execution) =>
            active.TryGetValue(execution.Driver, out var current) && current.Equals(execution);
        public bool Release(in ActionExecutionId execution) => Owns(execution) && active.Remove(execution.Driver);
    }
}
