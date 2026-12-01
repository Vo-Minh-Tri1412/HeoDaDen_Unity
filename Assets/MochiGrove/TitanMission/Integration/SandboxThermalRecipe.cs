using MochiGrove.Environment.Integration;
using MochiGrove.PlayerFoundation.Runtime;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    [CreateAssetMenu(menuName = "MochiGrove/The Blue/Thermal Recipe")]
    public sealed class SandboxThermalRecipe : ScriptableObject
    {
        [SerializeField] internal string id;
        [SerializeField] internal FoundationItem ingredient, product;
        [SerializeField] internal EnvironmentBody prefab;
        [SerializeField] internal string rawName, readyName;
        [SerializeField, Min(.01f)] internal float placementHeight = .11f;
        [SerializeField] internal float minimumCelsius;
        [SerializeField, Min(.01f)] internal float seconds = 2.5f;
        [SerializeField, Min(0)] internal float scentRange;
        [SerializeField] internal Color readyColor = Color.white;
    }
}
