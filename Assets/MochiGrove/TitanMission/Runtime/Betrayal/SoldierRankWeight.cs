using System;
using UnityEngine;

namespace MochiGrove.TitanMission.Runtime.Betrayal
{
    [Serializable]
    public struct SoldierRankWeight
    {
        [SerializeField] private string rankId;
        [SerializeField, Min(0)] private float warPressure;

        public string RankId => rankId;
        public float WarPressure => warPressure;
    }
}
