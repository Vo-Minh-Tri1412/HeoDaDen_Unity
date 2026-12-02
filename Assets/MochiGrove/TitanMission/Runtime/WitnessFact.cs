using System;
namespace MochiGrove.TitanMission.Runtime
{
    [Serializable]
    public sealed class WitnessFact
    {
        public string id;
        public WitnessRole role;
        public double seenAt = -1;
        public bool hasConfirmedPosition;
        public UnityEngine.Vector3 confirmedPosition;
        public double escapedAt = -1;
        public double arrivedAt = -1;
        public double reportedAt = -1;
        public double diedAt = -1;
        public bool questioned;
        public bool hostile;
        public float health;
        /// <summary>Where the body lies (any creature can be killed; bodies can be found).</summary>
        public UnityEngine.Vector3 bodyPosition;
        public double bodyFoundAt = -1;
        public string bodyFoundBy;
        public double bodyReportedAt = -1;
        public UnityEngine.Vector3 discoveryPosition;
    }
}
