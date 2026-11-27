using System;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    [Serializable]
    internal struct ForestPilotPortraitCamera
    {
        [SerializeField] internal string file;
        [SerializeField] internal Vector3 position;
        [SerializeField] internal Quaternion rotation;
        [SerializeField] internal float fieldOfView;
    }
}
