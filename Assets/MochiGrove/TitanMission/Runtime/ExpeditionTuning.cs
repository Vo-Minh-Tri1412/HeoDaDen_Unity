using System;
using UnityEngine;
namespace MochiGrove.TitanMission.Runtime
{
    [CreateAssetMenu(menuName = "MochiGrove/The Blue/Expedition Tuning")]
    public sealed class ExpeditionTuning : ScriptableObject
    {
        public WildlifeSpawn[] wildlife = Array.Empty<WildlifeSpawn>();
        public Vector3 mountOrigin = new Vector3(-10, 0, 13);
        [Min(1)] public int mountUnits = 8;
        [Min(.1f)] public float mountSpeed = 1.65f;
        [Min(.1f)] public float mountAlarmRange = 16;
        [Min(.1f)] public float mountAlarmSeconds = 2;
        [Min(.1f)] public float staminaDrain = 15;
        [Min(.1f)] public float staminaRecovery = 10;
        public float ambientEggC = 18;
        public float coldEggC = -4;
        [Min(.1f)] public float eggTemperatureRate = .3f;
        [Min(.1f)] public float warmSpoilSeconds = 150;
        [Range(.05f,1f)] public float chilledScent = .36f;
        [Range(.01f,1f)] public float chilledSpoil = .25f;
        [Min(.1f)] public float titanRestSeconds = 4;
        [Min(.1f)] public float titanMealSatiety = 22;
        [Min(.1f)] public float titanHungerRate = 1.25f;
        [Min(.1f)] public float titanMoveFatigue = 2.2f;
        [Range(0,100)] public float titanRestThreshold = 75;
        [Min(.1f)] public float darkSeconds = 14;
        [Range(.05f, 1)] public float darkVisionRangeFactor = .55f;
    }
}
