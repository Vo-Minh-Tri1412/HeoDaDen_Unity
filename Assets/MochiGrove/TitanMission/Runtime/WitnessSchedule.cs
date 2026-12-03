using System;
using MochiGrove.Agents.Runtime;
using UnityEngine;
namespace MochiGrove.TitanMission.Runtime
{
    [Serializable]
    public sealed class WitnessSchedule
    {
        public string id;
        public string label;
        public WitnessRole role;
        public int people = 1;
        [Min(0)] public float departure;
        [Min(1)] public float fieldDuration = 65;
        [Min(1)] public float recurrence = 90;
        [Min(0.1f)] public float transit = 5;
        [Min(0)] public float reactionDelay = 8;
        [Min(.1f)] public float health = 10;
        public Vector3 post;
        public Vector3 home;
        public bool useReturnWaypoint;
        public Vector3 returnWaypoint;
        [Tooltip("Optional routine for this route. Empty uses the sandbox routine assigned to its role.")]
        public AgentRoutineDefinition routine;

        public bool Military => role == WitnessRole.Guard || role == WitnessRole.SeniorGuard;
    }
}
