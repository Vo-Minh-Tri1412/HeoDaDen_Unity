using System;
using MochiGrove.Gameplay.Runtime.Movement;
using MochiGrove.World.Runtime;
using UnityEngine;
namespace MochiGrove.Training.Runtime
{
    // A focus borrower, never an Addressables handle owner. The host retains its return target.
    public sealed class TrainingWorldBridge : IMovementGate
    {
        private readonly WorldStreamer world;
        private readonly Transform previous;
        private bool returned;
        public TrainingWorldBridge(WorldStreamer owner, Transform loadingFocus)
        {
            if (owner == null || !owner.enabled || owner.IsTransitioning || owner.Focus == null || loadingFocus == null)
                throw new InvalidOperationException("World must be running, non-teleporting and have a retained focus.");
            world = owner; previous = owner.Focus;
            world.SetFocus(loadingFocus);
        }
        public bool CanEnter(Vector3 point) => world != null && world.enabled && !world.IsTransitioning && world.LastError == null && world.IsReadyAt(point);
        public bool TryGround(Vector3 point, out RaycastHit hit)
        { hit = default; return world != null && world.LastError == null && world.TryGetGround(point, out hit); }
        public bool Focus(Transform target)
        {
            if (returned || world == null || world.IsTransitioning || target == null) return false;
            world.SetFocus(target); return true;
        }
        public bool ReturnFocus()
        {
            if (returned) return true;
            if (world == null || !world.enabled) { returned = true; return true; }
            if (world.IsTransitioning || previous == null) return false;
            world.SetFocus(previous); returned = true; return true;
        }
    }
}
