using System;
using UnityEngine;
namespace MochiGrove.TitanMission.Runtime
{
    [Serializable]
    public sealed class ExpeditionState
    {
        public WildlifeRecord[] wildlife;
        public BackpackLocation backpack;
        public SupplyStack[] cargo = Array.Empty<SupplyStack>();
        public Vector3 mount;
        public bool mounted;
        public float mountStamina = 100;
        public double mountAlarmUntil;
        public float eggC = 18;
        public float eggFreshness = 1;
        public float titanHunger = 88;
        public float titanFatigue;
        public double titanRestUntil;
        public double darkUntil;
        public Vector3 darkPosition;
        public int eggsEatenByWildlife, eggsEatenByTitan;
    }
}
