using System;
using UnityEngine;
namespace MochiGrove.TitanMission.Runtime
{
    [CreateAssetMenu(menuName = "MochiGrove/The Blue/Wildlife Species")]
    public sealed class WildlifeDefinition : ScriptableObject
    {
        [Min(1)] public float health = 22;
        [Min(.1f)] public float foodSense = 10;
        [Min(.1f)] public float fearRange = 5;
        [Min(.1f)] public float speed = 1.8f;
        [Min(.1f)] public float forageRadius = 15;
        public SupplyStack[] loot = Array.Empty<SupplyStack>();
    }
}
