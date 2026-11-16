using System;
namespace MochiGrove.Gameplay.Runtime.Movement
{
    public readonly struct MovementSettings
    {
        public float Walk { get; }
        public float Run { get; }
        public float Acceleration { get; }
        public float Gravity { get; }
        public float Jump { get; }
        public float TurnSpeed { get; }
        public MovementSettings(float walk, float run, float acceleration, float gravity, float jump, float turnSpeed)
        {
            if (!Positive(walk) || !Positive(run) || run < walk || !Positive(acceleration) || !Positive(gravity) ||
                !Positive(jump) || !Positive(turnSpeed)) throw new ArgumentException("Invalid movement profile.");
            Walk = walk; Run = run; Acceleration = acceleration; Gravity = gravity; Jump = jump; TurnSpeed = turnSpeed;
        }
        private static bool Positive(float value) => float.IsFinite(value) && value > 0;
    }
}
