using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using MochiGrove.World.Runtime;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using UnityEngine.Splines;

namespace MochiGrove.TitanMission.Editor
{
    internal sealed class ForestPilotTerrain
    {
        private const string TerrainPath = "Assets/MochiGrove/World/Generated/v004/Terrain/";
        private readonly IslandDefinition island;
        private readonly TerrainData west, east;
        private readonly Transform channel;
        private readonly float[][,,] coverage;
        private readonly int[] snowLayer, rockLayer;
        internal readonly float Seam;
        internal const int Seed = 271104;

        internal ForestPilotTerrain(IslandDefinition definition, Transform water, TerrainData[] variants = null)
        {
            island = definition;
            channel = water ? water : throw new ArgumentNullException(nameof(water));
            west = variants == null ? Load(4) : variants[0];
            east = variants == null ? Load(5) : variants[1];
            Seam = island.CellOrigin(new Vector2Int(5, 6)).x;
            var tiles = new[] { west, east };
            coverage = tiles.Select(data => data.GetAlphamaps(0, 0, data.alphamapWidth, data.alphamapHeight)).ToArray();
            snowLayer = tiles.Select(data => Layer(data, "Snow")).ToArray();
            rockLayer = tiles.Select(data => Layer(data, "Rock")).ToArray();
        }

        private static TerrainData Load(int x)
        {
            var data = AssetDatabase.LoadAssetAtPath<TerrainData>(TerrainPath + $"Cell_{x:00}_06.asset");
            return data ? data : throw new InvalidOperationException("Missing pilot TerrainData.");
        }

        internal int Tile(float x) => x < Seam ? 0 : 1;
        internal TerrainData Data(int tile) => tile == 0 ? west : east;

        internal Vector3 Ground(float x, float z, out Vector3 normal)
        {
            var coordinate = new Vector2Int(Tile(x) + 4, 6);
            var terrain = coordinate.x == 4 ? west : east;
            Vector3 origin = island.CellOrigin(coordinate);
            float u = (x - origin.x) / terrain.size.x;
            float v = (z - origin.z) / terrain.size.z;
            if (u < -0.0001f || u > 1.0001f || v < 0 || v > 1)
                throw new InvalidOperationException($"Pilot point outside the two terrain tiles: {x}, {z}");
            normal = terrain.GetInterpolatedNormal(u, v);
            return new Vector3(x, origin.y + terrain.GetInterpolatedHeight(u, v), z);
        }

        internal Vector3 Ground(Vector2 xz) => Ground(xz.x, xz.y, out _);

        private static int Layer(TerrainData terrain, string name) =>
            Array.FindIndex(terrain.terrainLayers, layer => Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(layer)) == name);

        internal void Surfaces(Vector2 point, out float snow, out float rock)
        {
            int tile = Tile(point.x);
            var origin = island.CellOrigin(new Vector2Int(tile + 4, 6));
            var matrix = coverage[tile];
            int x = Mathf.Clamp((int)((point.x - origin.x) / island.CellSize * matrix.GetLength(1)), 0, matrix.GetLength(1) - 1);
            int z = Mathf.Clamp((int)((point.y - origin.z) / island.CellSize * matrix.GetLength(0)), 0, matrix.GetLength(0) - 1);
            snow = snowLayer[tile] < 0 ? 0 : matrix[z,x,snowLayer[tile]];
            rock = rockLayer[tile] < 0 ? 0 : matrix[z,x,rockLayer[tile]];
        }

        internal float WaterDistance(Vector2 point)
        {
            var local = channel.InverseTransformPoint(new Vector3(point.x, channel.position.y, point.y));
            Vector3 scale = channel.lossyScale;
            Vector2 extent = new Vector2((Mathf.Abs(local.x) - .5f) * scale.x, (Mathf.Abs(local.z) - .5f) * scale.z);
            return new Vector2(Mathf.Max(0, extent.x), Mathf.Max(0, extent.y)).magnitude +
                Mathf.Min(0, Mathf.Max(extent.x, extent.y));
        }

        internal Vector2 ChannelCenter => new(channel.position.x,channel.position.z);
        internal float WaterHeight => channel.position.y;

        internal float ShoreDistance(Vector2 point)
        {
            var local = channel.InverseTransformPoint(new Vector3(point.x,WaterHeight,point.y));
            var scale = channel.lossyScale;
            const float corner = 4.35f;
            var delta = new Vector2((Mathf.Abs(local.x)-.5f)*scale.x+corner,(Mathf.Abs(local.z)-.5f)*scale.z+corner);
            float rounded = new Vector2(Mathf.Max(0,delta.x),Mathf.Max(0,delta.y)).magnitude +
                Mathf.Min(0,Mathf.Max(delta.x,delta.y)) - corner;
            float variation = (Noise(point,7,710)-.5f)*1.96f + (Noise(point,3,711)-.5f)*.39f;
            return Mathf.Max(WaterDistance(point)+.34f, rounded+variation);
        }

        internal static float Hash(int x, int z, int salt)
        {
            unchecked
            {
                uint n = (uint)(x * 374761393 + z * 668265263 + (Seed + salt) * 1442695041);
                n = (n ^ (n >> 13)) * 1274126177u;
                n = (n ^ (n >> 16)) & 0x00ffffff;
                return n / 16777216f;
            }
        }

        internal static float Noise(Vector2 point, float period, int salt)
        {
            Vector2 p = point / period;
            int x = Mathf.FloorToInt(p.x), z = Mathf.FloorToInt(p.y);
            float ax = Mathf.SmoothStep(0, 1, p.x - x), az = Mathf.SmoothStep(0, 1, p.y - z);
            return Mathf.Lerp(Mathf.Lerp(Hash(x, z, salt), Hash(x + 1, z, salt), ax),
                Mathf.Lerp(Hash(x, z + 1, salt), Hash(x + 1, z + 1, salt), ax), az);
        }

        internal static float Distance(Vector2 point, IReadOnlyList<Vector2> path)
        {
            float result = float.PositiveInfinity;
            for (int i = 1; i < path.Count; i++)
            {
                Vector2 a = path[i - 1], line = path[i] - a;
                float t = Mathf.Clamp01(Vector2.Dot(point - a, line) / Mathf.Max(1e-6f, line.sqrMagnitude));
                result = Mathf.Min(result, (point - a - line * t).sqrMagnitude);
            }
            return Mathf.Sqrt(result);
        }

        internal static Vector2[][] Sample(SplineContainer[] paths)
        {
            return paths.Select(path =>
            {
                int count = Mathf.Clamp(Mathf.CeilToInt(path.CalculateLength() / .65f), 2, 800);
                var points = new Vector2[count + 1];
                for (int i = 0; i <= count; i++)
                {
                    float3 p = path.EvaluatePosition((float)i / count);
                    points[i] = new Vector2(p.x, p.z);
                }
                return points;
            }).ToArray();
        }
    }
}
