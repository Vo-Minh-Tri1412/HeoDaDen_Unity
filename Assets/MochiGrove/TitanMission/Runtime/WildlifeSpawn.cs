using System;
using UnityEngine;
namespace MochiGrove.TitanMission.Runtime
{
    [Serializable]
    public sealed class WildlifeSpawn
    {
        public string id;
        public Vector3 origin;
        public WildlifeDefinition species;
    }
}
