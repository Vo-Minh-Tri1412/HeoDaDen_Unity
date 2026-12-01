using System;
using System.Collections.Generic;

namespace MochiGrove.Gameplay.Runtime.Damage
{
    public sealed class HitResolver
    {
        private readonly HashSet<IDamageReceiver> visited = new HashSet<IDamageReceiver>();
        private int actor;
        private long execution;
        private long generation;
        public event Action<HitRequest, DamageResult> Accepted;

        public void Begin(int actorId, long executionId)
        {
            if (actorId == 0 || executionId <= 0) throw new ArgumentException("A live execution identity is required.");
            ++generation; actor = actorId; execution = executionId; visited.Clear();
        }

        public bool TryApply(IDamageReceiver receiver, HitRequest request)
        {
            if (receiver == null || !receiver.CanReceiveHits || !request.IsValid || request.ActorId != actor ||
                request.ExecutionId != execution || !visited.Add(receiver)) return false;
            long operation = generation;
            var result = receiver.ReceiveHit(request);
            // Damage callbacks may end/reset the scope or begin another execution synchronously.
            // Already applied health stays with its receiver; the old scope cannot publish afterward.
            if (operation != generation) return false;
            // An evasion resolves the contact for this execution just like a landed hit.
            if (result.Evaded) return false;
            if (!result.Applied) { visited.Remove(receiver); return false; }
            Accepted?.Invoke(request, result);
            return true;
        }

        public void Cancel() { ++generation; actor = 0; execution = 0; visited.Clear(); }
    }
}
