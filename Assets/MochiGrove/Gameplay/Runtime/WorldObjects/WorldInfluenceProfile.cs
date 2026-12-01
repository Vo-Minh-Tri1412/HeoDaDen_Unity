using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.WorldObjects
{
    public abstract class WorldInfluenceProfile : ScriptableObject
    {
        // Prepare per-source state without applying gameplay effects.
        public abstract IWorldInfluence Open(in WorldInfluenceContext context);
    }
}
