using System;
using UnityEngine;
namespace MochiGrove.TitanMission.Runtime
{
    [Serializable]
    public sealed class MissionSignal
    {
        public MissionClue kind;
        public string traceId;
        public Vector3 position;
        public double created;
        public double expires;
        public long refreshedTick;
        public float range;
        public bool covered;
    }
}
