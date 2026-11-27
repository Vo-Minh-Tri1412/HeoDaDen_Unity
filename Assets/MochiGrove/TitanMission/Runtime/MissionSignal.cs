using System;
using UnityEngine;
namespace MochiGrove.TitanMission.Runtime
{
    [Serializable]
    public sealed class MissionSignal
    {
        public MissionClue kind;
        public Vector3 position;
        public double created;
        public double expires;
        public float range;
        public bool covered;
    }
}
