using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.WorldObjects
{
    public interface IWorldImpulseReceiver
    {
        bool TryReceiveImpulse(Vector3 impulse);
    }
}
