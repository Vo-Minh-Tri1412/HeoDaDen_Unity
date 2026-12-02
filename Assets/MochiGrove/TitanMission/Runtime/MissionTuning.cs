using UnityEngine;
using UnityEngine.Serialization;
namespace MochiGrove.TitanMission.Runtime
{
    [CreateAssetMenu(menuName = "MochiGrove/The Blue/Mission Tuning")]
    public sealed class MissionTuning : ScriptableObject
    {
        [Min(1)] public int requiredGroups = 4;
        [Min(1)] public int minimumGroupSize = 25;
        [Min(1)] public int maximumGroupSize = 50;
        [Min(1)] public float groupWindow = 180;
        [Min(0)] public int toleratedGuardDeaths = 2;
        [Tooltip("Discovered bodies (any creature killed by the player) before a kingdom-wide search starts.")]
        [Min(1)] public int bodiesForSearch = 2;
        [Min(.1f)] public float titanSpeed = 2.5f;
        [Min(.1f)] public float lureRange = 42f;
        [Min(.1f)] public float safeDistance = 9f;
        [Min(.1f)] public float interactRadius = 4f;
        [Min(.1f)] public float scoutRange = 44f;
        [Min(0)] public float scoutMana = 12f;
        [Min(0)] public float coverMana = 14f;
        [Min(0)] public float freezeMana = 16f;
        [Min(.1f)] public float clueLifetime = 25f;
        [Min(.1f)] public float flameLifetime = 28f;
        [Min(.1f)] public float duelHp = 65f;
        [Min(.1f)] public float titanHp = 160f;
        [Min(.1f)] public float meleeThreat = 14f;
        [Min(.1f)] public float attackInterval = 1.35f;
        [Min(.1f)] public float restDuration = 6f;
        [Min(0)] public float kingdomSupportDamage = 8;
        [Min(.1f)] public float kingdomSupportInterval = 2.2f;
        [Min(1)] public float searchSightMultiplier = 1.35f;
        public Vector3[] eggSlots;
        public bool sandbox;
        public MissionFlow flow;
        [SerializeField] private MissionLayout layout;
        [SerializeField, FormerlySerializedAs("sandboxNest")] private Vector3 legacySandboxNest;
        [Min(.1f)] public float sandboxNestGuardRadius = 9;
        [Min(.1f)] public float sandboxNestGuardSeconds = 12;
        [Min(.1f)] public float sandboxNestRestSeconds = 8;
        [Min(1)] public float sandboxSearchSeconds = 11;
        [Min(1)] public float sandboxPursuitRange = 32;
        [Min(1)] public float sandboxStrikeRange = 4.35f;
        [Min(.1f)] public float sandboxStrikeWindup = .55f;
        [SerializeField, FormerlySerializedAs("witnesses")] private WitnessSchedule[] legacyWitnesses;
        public ExpeditionTuning expedition;

        public MissionLayout Layout => layout;

        // Preserve the serialized tuning used by older scenes and the authoring API.
        public Vector3 sandboxNest
        {
            get => layout ? layout.Nest : legacySandboxNest;
            set => legacySandboxNest = value;
        }

        public WitnessSchedule[] witnesses
        {
            get => layout ? layout.WitnessRoutes : legacyWitnesses;
            set => legacyWitnesses = value;
        }
    }
}
