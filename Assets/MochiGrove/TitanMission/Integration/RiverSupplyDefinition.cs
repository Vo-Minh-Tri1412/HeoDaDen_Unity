using System;
using MochiGrove.Environment.Runtime;
using MochiGrove.PlayerFoundation.Runtime;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    [CreateAssetMenu(menuName = "MochiGrove/The Blue/River Supply Route")]
    public sealed class RiverSupplyDefinition : ScriptableObject
    {
        [SerializeField] internal Transform cargoPrefab;
        [SerializeField] internal Transform stationPrefab;
        [SerializeField] internal FoundationItem meal, water;
        [SerializeField] internal ThermalSourceProfile coldStroke;
        [SerializeField, Min(.1f)] internal float mana = 20, strokeSpeed = 9;
        [SerializeField] internal Vector3 depot, station;
        [SerializeField] internal Vector3[] detour = Array.Empty<Vector3>();
        internal bool Enabled => cargoPrefab;
    }
}
