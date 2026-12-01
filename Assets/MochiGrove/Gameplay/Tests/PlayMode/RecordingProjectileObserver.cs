using System;
using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Abilities;
using UnityEngine;

namespace MochiGrove.Gameplay.Tests.PlayMode
{
    public sealed class RecordingProjectileObserver : IProjectileObserver
    {
        public readonly List<Vector3> Starts = new List<Vector3>();
        public readonly List<Vector3> Ends = new List<Vector3>();
        public Action OnTraversal;
        public Action OnEnding;
        public bool IsActive { get; private set; }
        public int EndCount { get; private set; }
        public float Distance { get; private set; }
        public ProjectileEndReason Reason { get; private set; }
        public bool Activate() { IsActive = true; return true; }
        public void Traversed(Vector3 from, Vector3 to, float metres)
        { Starts.Add(from); Ends.Add(to); Distance += metres; OnTraversal?.Invoke(); }
        public void End(ProjectileEndReason reason) { if (EndCount > 0) return; ++EndCount; Reason = reason; IsActive = false; OnEnding?.Invoke(); }
        public void Dispose() => End(ProjectileEndReason.Cancelled);
    }
}
