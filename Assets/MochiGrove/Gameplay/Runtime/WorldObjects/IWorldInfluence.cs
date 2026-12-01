using System;
using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.WorldObjects
{
    /// <summary>An owned effect. Apply receives only the segment actually reached by its source.</summary>
    public interface IWorldInfluence : IDisposable
    {
        bool IsActive { get; }
        bool Apply(Vector3 from, Vector3 to, double elapsedSeconds);
        bool Contact(Collider surface, Vector3 point, Vector3 normal, Vector3 sourcePosition) => true;
    }
}
