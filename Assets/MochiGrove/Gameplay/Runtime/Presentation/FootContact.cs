using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Presentation
{
    public readonly struct FootContact
    {
        public FootSide Side { get; }
        public Vector3 Position { get; }
        public Vector3 Normal { get; }
        public Collider Collider { get; }
        public Vector3 Sole { get; }
        public double SimulationSeconds { get; }
        public float MovementBlend { get; }
        public long StrideIndex { get; }

        internal FootContact(FootSide side, RaycastHit hit, Vector3 sole, double seconds, float blend, long strideIndex)
        {
            Side = side;
            Position = hit.point;
            Normal = hit.normal;
            Collider = hit.collider;
            Sole = sole;
            SimulationSeconds = seconds;
            MovementBlend = blend;
            StrideIndex = strideIndex;
        }
    }
}
