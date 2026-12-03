using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Actions;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Gameplay.Tests.EditMode.Melee
{
    internal sealed class MeleeFixtureGate : IActionParticipation
    {
        private readonly Dictionary<SubjectRef, ActionExecutionId> leases = new();

        public bool TryAcquire(in ActionExecutionId execution, ActionKind kind, SubjectRef? partner)
        {
            if (leases.ContainsKey(execution.Driver) || (partner.HasValue &&
                (partner.Value.Equals(execution.Driver) || leases.ContainsKey(partner.Value)))) return false;
            leases.Add(execution.Driver, execution);
            if (partner.HasValue) leases.Add(partner.Value, execution);
            return true;
        }

        public bool Owns(in ActionExecutionId execution) =>
            leases.TryGetValue(execution.Driver, out var active) && active.Equals(execution);

        public bool Release(in ActionExecutionId execution)
        {
            if (!Owns(execution)) return false;
            SubjectRef? partner = null;
            foreach (var item in leases)
                if (!item.Key.Equals(execution.Driver) && item.Value.Equals(execution)) partner = item.Key;
            if (partner.HasValue) leases.Remove(partner.Value);
            return leases.Remove(execution.Driver);
        }
    }
}
