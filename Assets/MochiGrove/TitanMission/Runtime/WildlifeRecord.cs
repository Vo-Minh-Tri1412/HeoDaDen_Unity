using System;
using UnityEngine;
namespace MochiGrove.TitanMission.Runtime
{
    [Serializable]
    public sealed class WildlifeRecord
    {
        public string id;
        public Vector3 position;
        public float health;
        public double diedAt = -1;
        public SupplyStack[] remaining = Array.Empty<SupplyStack>();
    }
}
