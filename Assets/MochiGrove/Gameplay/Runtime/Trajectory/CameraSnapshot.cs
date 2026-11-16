using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Trajectory
{
    public readonly struct CameraSnapshot
    {
        public Vector3 Position { get; }
        public Quaternion Rotation { get; }
        public float VerticalFov { get; }
        public float Aspect { get; }
        public Vector3 Forward => Rotation * Vector3.forward;
        public Vector3 Right => Rotation * Vector3.right;
        public Vector3 Up => Rotation * Vector3.up;

        public CameraSnapshot(Vector3 position, Quaternion rotation, float verticalFov, float aspect)
        { Position = position; Rotation = rotation; VerticalFov = verticalFov; Aspect = aspect; }

        public Ray ViewportRay(Vector2 point)
        {
            float halfHeight = Mathf.Tan(VerticalFov * Mathf.Deg2Rad * 0.5f);
            Vector3 local = new Vector3((point.x * 2 - 1) * halfHeight * Aspect,
                (point.y * 2 - 1) * halfHeight, 1);
            return new Ray(Position, Rotation * local.normalized);
        }
    }
}
