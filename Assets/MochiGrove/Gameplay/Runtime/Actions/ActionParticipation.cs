using System;
using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;

namespace MochiGrove.Gameplay.Runtime.Actions
{
    /// <summary>Reserves solo or paired executions on the existing actor coordinators during a session step.</summary>
    public sealed class ActionParticipation : IActionParticipation
    {
        private readonly Func<SubjectRef, ActionCoordinator> resolve;
        private readonly Dictionary<ActionExecutionId, (SubjectRef First, ActionCoordinator FirstOwner,
            ActionToken FirstToken, SubjectRef? Second, ActionCoordinator SecondOwner, ActionToken SecondToken)> leases = new();

        // The session returns only the coordinator of the current incarnation of an Agent.
        public ActionParticipation(Func<SubjectRef, ActionCoordinator> resolve) =>
            this.resolve = resolve ?? throw new ArgumentNullException(nameof(resolve));

        public bool TryAcquire(in ActionExecutionId execution, ActionKind kind, SubjectRef? partner)
        {
            var first = execution.Driver;
            var second = partner;
            if (execution.Number < 0 || !Valid(first) || kind is < ActionKind.Melee or > ActionKind.Dialogue ||
                leases.ContainsKey(execution))
                return false;
            if (second is SubjectRef other)
            {
                if (!Valid(other) || StringComparer.Ordinal.Equals(first.InstanceId, other.InstanceId)) return false;
                if (StringComparer.Ordinal.Compare(first.InstanceId, other.InstanceId) > 0)
                    (first, second) = (other, first);
            }

            var firstOwner = resolve(first);
            var secondOwner = second.HasValue ? resolve(second.Value) : null;
            if (firstOwner == null || second.HasValue && (secondOwner == null || ReferenceEquals(firstOwner, secondOwner)) ||
                !firstOwner.TryAcquire(kind, out var firstToken))
                return false;

            ActionToken secondToken = default;
            if (secondOwner != null && !secondOwner.TryAcquire(kind, out secondToken))
            {
                firstOwner.Release(firstToken);
                return false;
            }

            leases.Add(execution, (first, firstOwner, firstToken, second, secondOwner, secondToken));
            return true;
        }

        public bool Owns(in ActionExecutionId execution) =>
            leases.TryGetValue(execution, out var lease) && ReferenceEquals(lease.FirstOwner, resolve(lease.First)) &&
            lease.FirstOwner.Owns(lease.FirstToken) && (!lease.Second.HasValue ||
                ReferenceEquals(lease.SecondOwner, resolve(lease.Second.Value)) && lease.SecondOwner.Owns(lease.SecondToken));

        public bool Release(in ActionExecutionId execution)
        {
            if (!leases.Remove(execution, out var lease)) return false;
            lease.SecondOwner?.Release(lease.SecondToken);
            lease.FirstOwner.Release(lease.FirstToken);
            return true;
        }

        private static bool Valid(in SubjectRef subject) => subject.Kind == SubjectKind.Agent &&
            subject.Generation >= 0 && !string.IsNullOrWhiteSpace(subject.InstanceId);
    }
}
