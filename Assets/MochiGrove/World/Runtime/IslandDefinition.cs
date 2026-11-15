using System;
using UnityEngine;

namespace MochiGrove.World.Runtime
{
    [CreateAssetMenu(menuName = "MochiGrove/World/Island Definition")]
    public sealed class IslandDefinition : ScriptableObject
    {
        [SerializeField] private string islandId = "island-v004";
        [SerializeField] private int cellsPerAxis = 8;
        [SerializeField] private int cellResolution = 513;
        [SerializeField] private double sampleSpacing = 16000.0 / 4032.0;
        [SerializeField] private float heightBase = -180;
        [SerializeField] private float heightRange = 3200;
        [SerializeField] private Vector2 spawnXZ = new Vector2(300, 500);
        [SerializeField, Min(0)] private int loadRadius = 1;
        [SerializeField, Min(0)] private int retainRadius = 2;
        [SerializeField, Range(1, 8)] private int maximumConcurrentOperations = 2;

        public string IslandId => islandId;
        public int CellsPerAxis => cellsPerAxis;
        public int CellResolution => cellResolution;
        public double SampleSpacing => sampleSpacing;
        public double CellSize => (cellResolution - 1) * sampleSpacing;
        public double WorldSize => cellsPerAxis * CellSize;
        public float HeightBase => heightBase;
        public float HeightRange => heightRange;
        public Vector2 SpawnXZ => spawnXZ;
        public int LoadRadius => loadRadius;
        public int RetainRadius => retainRadius;
        public int MaximumConcurrentOperations => maximumConcurrentOperations;
        public int MaximumResidentCells => (retainRadius * 2 + 1) * (retainRadius * 2 + 1);

        public void Configure(string id, int count, int resolution, double spacing, float floor, float range)
        {
            islandId = id;
            cellsPerAxis = count;
            cellResolution = resolution;
            sampleSpacing = spacing;
            heightBase = floor;
            heightRange = range;
            Validate();
        }

        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(islandId) || cellsPerAxis < 1 || cellResolution < 33 ||
                ((cellResolution - 1) & (cellResolution - 2)) != 0 ||
                double.IsNaN(sampleSpacing) || double.IsInfinity(sampleSpacing) || sampleSpacing <= 0 ||
                !float.IsFinite(heightBase) || !float.IsFinite(heightRange) || heightRange <= 0 ||
                loadRadius < 0 || retainRadius < loadRadius || maximumConcurrentOperations < 1 ||
                MaximumResidentCells < 2 * (loadRadius * 2 + 1) * (loadRadius * 2 + 1))
                throw new InvalidOperationException("Invalid island grid or streaming configuration.");
        }

        public bool TryGetCell(Vector3 world, out Vector2Int coordinate)
        {
            double x = (world.x + WorldSize * 0.5) / CellSize;
            double z = (world.z + WorldSize * 0.5) / CellSize;
            if (!double.IsFinite(x) || !double.IsFinite(z) || x < 0 || z < 0 ||
                x >= cellsPerAxis || z >= cellsPerAxis)
            {
                coordinate = default;
                return false;
            }
            coordinate = new Vector2Int((int)Math.Floor(x), (int)Math.Floor(z));
            return true;
        }

        public Vector3 CellOrigin(Vector2Int coordinate)
        {
            if (coordinate.x < 0 || coordinate.y < 0 || coordinate.x >= cellsPerAxis || coordinate.y >= cellsPerAxis)
                throw new ArgumentOutOfRangeException(nameof(coordinate));
            return new Vector3((float)(coordinate.x * CellSize - WorldSize * 0.5), heightBase,
                (float)(coordinate.y * CellSize - WorldSize * 0.5));
        }

        public Bounds CellBounds(Vector2Int coordinate)
        {
            var size = new Vector3((float)CellSize, heightRange, (float)CellSize);
            return new Bounds(CellOrigin(coordinate) + size * 0.5f, size);
        }

        public static int CellDistance(Vector2Int a, Vector2Int b) =>
            Math.Max(Math.Abs(a.x - b.x), Math.Abs(a.y - b.y));
    }
}
