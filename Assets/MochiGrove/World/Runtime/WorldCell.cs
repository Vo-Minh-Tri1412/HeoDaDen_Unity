using UnityEngine;

namespace MochiGrove.World.Runtime
{
    [DisallowMultipleComponent]
    public sealed class WorldCell : MonoBehaviour
    {
        [SerializeField] private Vector2Int coordinate;
        [SerializeField] private Terrain terrain;
        [SerializeField] private TerrainCollider terrainCollider;
        [SerializeField] private string[] surfaceIds;

        public Vector2Int Coordinate => coordinate;
        public Terrain Terrain => terrain;
        public TerrainCollider Collider => terrainCollider;
        public string[] SurfaceIds => surfaceIds;
        public bool CollisionReady => terrain != null && terrainCollider != null && terrainCollider.enabled &&
            terrainCollider.gameObject.activeInHierarchy && terrain.terrainData != null &&
            terrainCollider.terrainData == terrain.terrainData;

        public void Configure(Vector2Int cell, Terrain ground, TerrainCollider collision, string[] surfaces)
        {
            coordinate = cell;
            terrain = ground;
            terrainCollider = collision;
            surfaceIds = (string[])surfaces.Clone();
        }
    }
}
