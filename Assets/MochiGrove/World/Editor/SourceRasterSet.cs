using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace MochiGrove.World.Editor
{
    public sealed class SourceRasterSet
    {
        private readonly ushort[] heights;
        private readonly List<byte[]> masks = new List<byte[]>();

        public JObject Metadata { get; }
        public string Digest => (string)Metadata["sourceDigest"];
        public int Resolution => (int)Metadata["resolution"];
        public int CellResolution => (int)Metadata["cellResolution"];
        public int CellsPerAxis => (int)Metadata["cellsPerAxis"];
        public double Spacing => (double)Metadata["sampleSpacing"];
        public float HeightBase => (float)Metadata["heightBase"];
        public float HeightRange => (float)Metadata["heightRange"];
        public string[] Surfaces { get; }

        public SourceRasterSet(string directory)
        {
            Metadata = JObject.Parse(File.ReadAllText(Path.Combine(directory, "derived.json")));
            if ((string)Metadata["schema"] != "mochigrove.heightfield.v1" ||
                (string)Metadata["byteOrder"] != "little-endian" || (string)Metadata["rowZero"] != "south" ||
                (int)Metadata["converterVersion"] != 1)
                throw new InvalidDataException("Unsupported derived raster format.");
            foreach (var output in (JArray)Metadata["outputs"])
            {
                string path = Path.Combine(directory, (string)output["name"]);
                if (GeneratedAssetLedger.Hash(path) != (string)output["sha256"])
                    throw new InvalidDataException("Raster checksum failed: " + path);
            }
            int count = checked(Resolution * Resolution);
            byte[] raw = File.ReadAllBytes(Path.Combine(directory, "height.u16"));
            if (raw.Length != count * 2)
                throw new InvalidDataException("Truncated height raster.");
            heights = new ushort[count];
            for (int i = 0; i < count; i++)
                heights[i] = (ushort)(raw[i * 2] | (raw[i * 2 + 1] << 8));
            Surfaces = Metadata["surfaces"].ToObject<string[]>();
            foreach (string id in Surfaces)
            {
                byte[] data = File.ReadAllBytes(Path.Combine(directory, id + ".u8"));
                if (data.Length != count)
                    throw new InvalidDataException("Truncated surface raster: " + id);
                masks.Add(data);
            }
        }

        public float Height01(int x, int z) => heights[z * Resolution + x] / 65535f;
        public float Elevation(int x, int z) => HeightBase + Height01(x, z) * HeightRange;

        public float[,] CellHeights(Vector2Int coordinate)
        {
            var result = new float[CellResolution, CellResolution];
            int startX = coordinate.x * (CellResolution - 1);
            int startZ = coordinate.y * (CellResolution - 1);
            for (int z = 0; z < CellResolution; z++)
                for (int x = 0; x < CellResolution; x++)
                    result[z, x] = Height01(startX + x, startZ + z);
            return result;
        }

        public float SampleMask(int layer, double x, double z)
        {
            int x0 = Math.Clamp((int)Math.Floor(x), 0, Resolution - 1);
            int z0 = Math.Clamp((int)Math.Floor(z), 0, Resolution - 1);
            int x1 = Math.Min(x0 + 1, Resolution - 1);
            int z1 = Math.Min(z0 + 1, Resolution - 1);
            float tx = (float)(x - x0), tz = (float)(z - z0);
            var data = masks[layer];
            return Mathf.Lerp(Mathf.Lerp(data[z0 * Resolution + x0], data[z0 * Resolution + x1], tx),
                Mathf.Lerp(data[z1 * Resolution + x0], data[z1 * Resolution + x1], tx), tz);
        }

        public List<int> UsedSurfaces(Vector2Int coordinate)
        {
            var result = new List<int>();
            int stride = CellResolution - 1;
            for (int layer = 0; layer < masks.Count; layer++)
            {
                bool used = false;
                for (int z = 0; z <= stride && !used; z++)
                    for (int x = 0; x <= stride; x++)
                        if (masks[layer][(coordinate.y * stride + z) * Resolution + coordinate.x * stride + x] != 0)
                        { used = true; break; }
                if (used) result.Add(layer);
            }
            if (result.Count == 0) throw new InvalidDataException("Cell contains no classified surfaces.");
            return result;
        }

        public float[,,] CellAlphamaps(Vector2Int coordinate, int resolution, IReadOnlyList<int> layers)
        {
            var values = new float[resolution, resolution, layers.Count];
            double stride = CellResolution - 1;
            for (int z = 0; z < resolution; z++)
                for (int x = 0; x < resolution; x++)
                {
                    double sx = coordinate.x * stride + x * stride / (resolution - 1);
                    double sz = coordinate.y * stride + z * stride / (resolution - 1);
                    float total = 0;
                    for (int i = 0; i < layers.Count; i++)
                        total += values[z, x, i] = SampleMask(layers[i], sx, sz);
                    if (total <= 0) throw new InvalidDataException("Unclassified alphamap texel.");
                    for (int i = 0; i < layers.Count; i++) values[z, x, i] /= total;
                }
            return values;
        }
    }
}
