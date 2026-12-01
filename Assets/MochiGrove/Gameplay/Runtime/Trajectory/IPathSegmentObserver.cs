using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Trajectory
{
    public interface IPathSegmentObserver
    {
        bool IsActive { get; }
        void Traversed(Vector3 from, Vector3 to, float metres);
    }
}
