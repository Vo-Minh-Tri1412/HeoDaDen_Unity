using UnityEngine;

namespace MochiGrove.World.Runtime.Ecosystem
{
    /// <summary>
    /// The island-wide landform rules. One asset drives both the review slices and the bake of every island cell,
    /// so what a slice shows is exactly what the whole map gets.
    /// </summary>
    [CreateAssetMenu(menuName = "MochiGrove/World/Island Relief", fileName = "IslandRelief")]
    public sealed class IslandReliefSettings : ScriptableObject
    {
        public TerrainRelief relief = new TerrainRelief();
    }
}
