using System;
using UnityEngine;

namespace MochiGrove.TitanMission.Runtime
{
    [Serializable]
    public struct MissionCampSite
    {
        [SerializeField] private string id;
        [SerializeField] private Vector3 position;

        public string Id => id;
        public Vector3 Position => position;
    }
}
