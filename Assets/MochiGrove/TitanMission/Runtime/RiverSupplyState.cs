using System;
using UnityEngine;

namespace MochiGrove.TitanMission.Runtime
{
    [Serializable]
    public sealed class RiverSupplyState
    {
        public bool carrying, delivered, dropped;
        public Vector3 cargoPosition;
    }
}
