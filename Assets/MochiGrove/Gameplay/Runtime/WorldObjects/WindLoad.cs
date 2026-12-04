using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.WorldObjects
{
    public readonly struct WindLoad
    {
        public Vector3 Force { get; }
        public Vector3 SlipAcceleration { get; }
        public float Support { get; }
        public Vector3 WalkingBias { get; }

        public static Vector3 DragForce(Vector3 wind, float area, float drag) =>
            wind * (wind.magnitude * area * drag);

        public static Vector3 StepVelocity(Vector3 velocity, Vector3 acceleration, bool grounded, float seconds) =>
            velocity * (grounded ? 1 / (1 + 3 * seconds) : 1) + acceleration * seconds;

        public WindLoad(Vector3 wind, Vector2 massAndArea, float grip, float drag)
        {
            Force = DragForce(wind, massAndArea.y, drag);
            float weight = massAndArea.x * 9.81f;
            Support = weight * grip;
            float magnitude = Force.magnitude;
            Vector3 direction = magnitude > 0 ? Force / magnitude : Vector3.zero;
            SlipAcceleration = direction * (Mathf.Max(0, magnitude - Support) / massAndArea.x);
            WalkingBias = direction * Mathf.Min(.55f, magnitude / (weight + Support) * .65f);
        }
    }
}
