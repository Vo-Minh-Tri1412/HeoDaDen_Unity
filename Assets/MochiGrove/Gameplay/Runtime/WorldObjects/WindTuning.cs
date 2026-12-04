using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.WorldObjects
{
    [CreateAssetMenu(menuName = "MochiGrove/Gameplay/World Wind")]
    public sealed class WindTuning : ScriptableObject
    {
        [SerializeField] private int seed = 13917;
        [SerializeField, Min(1)] private float maximumSpeed = 28;
        [SerializeField, Min(1)] private float bodyRange = 32;
        [SerializeField, Min(1)] private float shelterDistance = 9;
        [SerializeField, Range(0, 1)] private float blockedExposure = .22f;
        [SerializeField, Range(0, 1)] private float forestExposure = .65f;
        [SerializeField, Min(0)] private float drag = .9f;
        [SerializeField, Range(0, 1)] private float crouchExposure = .45f;
        [SerializeField, Range(0, 1)] private float defaultGrip = .60f;
        [SerializeField, Range(0, 1)] private float iceGrip = .12f;
        [SerializeField] private Vector2 playerBody = new(70, .8f);
        [SerializeField] private Vector2 personBody = new(65, .85f);
        [SerializeField] private Vector2 horseBody = new(360, 1.9f);
        [SerializeField] private Vector2 titanBody = new(36000, 95);
        [SerializeField, Range(0, .9f)] private float spreadBias = .65f;
        [SerializeField, Min(0)] private float smokeDriftSeconds = .26f;
        [SerializeField, Min(0)] private float smokeReachSeconds = .08f;
        [SerializeField, Min(.05f)] private float gustSeconds = .48f;
        [SerializeField, Min(1)] private float gustSpeed = 46;

        public int Seed => seed;
        public float MaximumSpeed => maximumSpeed;
        public float BodyRange => bodyRange;
        public float ShelterDistance => shelterDistance;
        public float BlockedExposure => blockedExposure;
        public float ForestExposure => forestExposure;
        public float Drag => drag;
        public float CrouchExposure => crouchExposure;
        public float DefaultGrip => defaultGrip;
        public float IceGrip => iceGrip;
        public Vector2 PlayerBody => playerBody;
        public Vector2 PersonBody => personBody;
        public Vector2 HorseBody => horseBody;
        public Vector2 TitanBody => titanBody;
        public float GustSeconds => gustSeconds;
        public float GustSpeed => gustSpeed;

        public float SpreadFactor(Vector3 wind, Vector3 toward)
        {
            toward.y = 0;
            return 1 + spreadBias * Mathf.Clamp(Vector3.Dot(wind, toward.normalized) / maximumSpeed, -1, 1);
        }

        public Vector3 SmokeOffset(Vector3 wind) => wind * smokeDriftSeconds;
        public float SmokeReach(float speed) => speed * smokeReachSeconds;
    }
}
