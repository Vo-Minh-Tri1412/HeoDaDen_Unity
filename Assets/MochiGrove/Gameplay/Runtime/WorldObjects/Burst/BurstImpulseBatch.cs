using System;
using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Abilities;
using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.WorldObjects.Burst
{
    /// <summary>Prepared point impulses. The motor still resolves mass, support and collisions.</summary>
    public sealed class BurstImpulseBatch
    {
        private readonly List<(IWorldImpulseReceiver Receiver, Vector3 Impulse)> impulses;
        private bool committed;

        private BurstImpulseBatch(List<(IWorldImpulseReceiver Receiver, Vector3 Impulse)> impulses) =>
            this.impulses = impulses;

        public static AbilityFailure TryPrepare(IReadOnlyList<BurstHit> hits, float maximumImpulse,
            Func<string, IWorldImpulseReceiver> resolve, out BurstImpulseBatch batch)
        {
            batch = null;
            if (!float.IsFinite(maximumImpulse) || maximumImpulse <= 0) return AbilityFailure.InvalidRequest;
            var pending = new List<(IWorldImpulseReceiver Receiver, Vector3 Impulse)>(hits.Count);
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var hit in hits)
            {
                if (!seen.Add(hit.TargetId)) return AbilityFailure.InvalidRequest;
                if (hit.Direction == Vector3.zero) continue;
                var receiver = resolve(hit.TargetId);
                if (receiver == null) return AbilityFailure.InvalidTrajectory;
                pending.Add((receiver, hit.Direction * (maximumImpulse * hit.Weight)));
            }
            batch = new BurstImpulseBatch(pending);
            return AbilityFailure.None;
        }

        public void Commit()
        {
            if (committed) return;
            committed = true;
            foreach (var (receiver, impulse) in impulses) receiver.TryReceiveImpulse(impulse);
        }
    }
}
