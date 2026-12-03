using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.WorldObjects;
using UnityEngine;

namespace MochiGrove.Gameplay.Tests.EditMode.WorldObjects.Burst
{
    internal sealed class BurstTestReceiver : IWorldImpulseReceiver
    {
        internal readonly List<Vector3> Impulses = new();
        public bool TryReceiveImpulse(Vector3 impulse)
        {
            Impulses.Add(impulse);
            return true;
        }
    }
}
