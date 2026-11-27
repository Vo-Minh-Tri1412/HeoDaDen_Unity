using System;
namespace MochiGrove.TitanMission.Runtime
{
    [Serializable]
    public sealed class WitnessFact
    {
        public string id;
        public WitnessRole role;
        public double seenAt = -1;
        public double escapedAt = -1;
        public double arrivedAt = -1;
        public double reportedAt = -1;
        public double diedAt = -1;
        public bool questioned;
        public bool hostile;
        public float health;
    }
}
