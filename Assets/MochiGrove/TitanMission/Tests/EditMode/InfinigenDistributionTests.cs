using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using MochiGrove.TitanMission.Editor;
using MochiGrove.TitanMission.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.TitanMission.Tests.EditMode
{
    public sealed class InfinigenDistributionTests
    {
        [Test]
        public void PlacementMaskIsDeterministicFiltersSlopeAndTapersSmoothly()
        {
            var mask = new InfinigenMaskParams(scale: 0.08f, selectThresh: 0.48f, normalThresh: 0.65f, normalThreshHigh: 0.95f, seedOffset: 42);
            var sample = new Vector3(1144.63f, 615f, 3924.31f);

            bool r1 = InfinigenPlacementMask.Evaluate(sample, 0.85f, mask, out float t1);
            bool r2 = InfinigenPlacementMask.Evaluate(sample, 0.85f, mask, out float t2);
            Assert.That(r1, Is.EqualTo(r2));
            Assert.That(t1, Is.EqualTo(t2));

            Assert.That(InfinigenPlacementMask.Evaluate(sample, 0.50f, mask, out _), Is.False, "Slope below NormalThresh must fail.");
            Assert.That(InfinigenPlacementMask.Evaluate(sample, 0.99f, mask, out _), Is.False, "Slope above NormalThreshHigh must fail.");

            int passed = 0;
            float prevN = -1f, prevT = -1f;
            var samples = new List<(float n, float t)>();
            for (int x = 0; x < 120; x++)
            {
                var p = new Vector3(1000f + x * 4.5f, 0f, 3850f + x * 2.1f);
                float n = InfinigenPlacementMask.Noise01(p.x, p.z, mask.Scale, mask.SeedOffset);
                if (InfinigenPlacementMask.Evaluate(p, 0.85f, mask, out float taper))
                {
                    passed++;
                    Assert.That(taper, Is.GreaterThanOrEqualTo(0f).And.LessThanOrEqualTo(1f));
                    Assert.That(n, Is.GreaterThan(mask.SelectThresh));
                    samples.Add((n, taper));
                }
            }
            Assert.That(passed, Is.GreaterThan(10), "Expected realistic fraction of samples passing mask.");
            samples.Sort((a, b) => a.n.CompareTo(b.n));
            foreach (var (n, t) in samples)
            {
                if (prevN >= 0f && n > prevN)
                    Assert.That(t, Is.GreaterThanOrEqualTo(prevT - 1e-5f), "Taper scalar must increase monotonically with noise.");
                prevN = n; prevT = t;
            }
        }

        [Test]
        public void BiomeDistributorPlacesGeometricProxiesHonorsSnowPrereqTrailAndReservedZones()
        {
            var zones = new[]
            {
                new WorldDressingZone
                {
                    label = "TestEcosystem",
                    minX = 1000f, maxX = 1240f,
                    minZ = 3800f, maxZ = 4040f,
                    treeCount = 48, rockCount = 28, cliffCount = 14, floraCount = 96
                }
            };
            string[] header = { "id,prefab,x,z,yaw,scale" };
            var reserved = new[] { new Vector2(1050f, 3860f) };

            Vector3 Ground(Vector2 xz)
            {
                // Add gentle undulations so slope band [0.56..0.90] exists for CliffLedge while staying flat enough elsewhere.
                float y = 600f + Mathf.Sin((xz.x - 1000f) * 0.08f) * 6.5f + Mathf.Cos((xz.y - 3800f) * 0.07f) * 5.0f;
                return new Vector3(xz.x, y, xz.y);
            }
            bool InWorld(Vector3 p) => true;
            bool InChannel(Vector3 p) => p.z >= 4032f;
            bool OnTrail(Vector3 p) => p.x >= 1100f && p.x <= 1110f;
            WorldBiomeWeights Biome(Vector2 xz) => xz.y >= 3950f
                ? new WorldBiomeWeights(0.05f, 0.05f, 0.80f, 0.10f, 0f)
                : new WorldBiomeWeights(0.35f, 0.45f, 0.00f, 0.20f, 0f);

            var run1 = InfinigenBiomeDistributor.BuildPlacementCsv(header, zones, reserved, Ground, InWorld, InChannel, OnTrail, Biome, seed: 123456);
            var run2 = InfinigenBiomeDistributor.BuildPlacementCsv(header, zones, reserved, Ground, InWorld, InChannel, OnTrail, Biome, seed: 123456);

            Assert.That(run1, Is.EqualTo(run2), "Infinigen distributor must be deterministic.");
            Assert.That(run1.Count, Is.GreaterThan(80));

            var counts = new Dictionary<string, int>(StringComparer.Ordinal);
            var trees = new List<Vector2>();
            var conifers = new List<Vector2>();
            var mushrooms = new List<Vector2>();
            var pinecones = new List<Vector2>();

            foreach (string row in run1.Skip(1))
            {
                string[] cols = row.Split(',');
                string prefab = cols[1];
                float x = float.Parse(cols[2], CultureInfo.InvariantCulture);
                float z = float.Parse(cols[3], CultureInfo.InvariantCulture);

                counts[prefab] = counts.TryGetValue(prefab, out int c) ? c + 1 : 1;

                Assert.That(Vector2.Distance(new Vector2(x, z), reserved[0]), Is.GreaterThanOrEqualTo(6.49f));
                Assert.That(z, Is.LessThan(4032f));
                if (prefab != "ExposedRoots")
                    Assert.That(x >= 1100f && x <= 1110f, Is.False, $"{prefab} should not spawn on trail.");

                if (prefab is "OakTree" or "BirchTree" or "Tree" or "TwistedTree" or "WoodlandFern" or "InfinigenProxy_Monocot" or "InfinigenProxy_BroadleafHerb")
                    Assert.That(z, Is.LessThan(3950f), $"{prefab} must not spawn inside snow biome.");

                var p2 = new Vector2(x, z);
                if (prefab is "OakTree" or "BirchTree" or "Tree" or "TwistedTree" or "Sapling")
                    trees.Add(p2);
                else if (prefab is "TallSpruce" or "PineSpruce" or "Spruce")
                {
                    trees.Add(p2);
                    conifers.Add(p2);
                }
                else if (prefab == "MushroomCluster") mushrooms.Add(p2);
                else if (prefab == "InfinigenProxy_Pinecone") pinecones.Add(p2);
            }

            Assert.That(counts.ContainsKey("InfinigenProxy_CliffLedge"), Is.True, "Missing InfinigenProxy_CliffLedge.");
            Assert.That(counts.ContainsKey("InfinigenProxy_Monocot"), Is.True, "Missing InfinigenProxy_Monocot.");
            Assert.That(counts.ContainsKey("InfinigenProxy_BroadleafHerb"), Is.True, "Missing InfinigenProxy_BroadleafHerb.");
            Assert.That(counts.ContainsKey("InfinigenProxy_Pinecone"), Is.True, "Missing InfinigenProxy_Pinecone.");

            foreach (var m in mushrooms)
                Assert.That(trees.Exists(t => Vector2.Distance(m, t) <= 7.6f), Is.True, "MushroomCluster must honor prereq=trees.");
            foreach (var pc in pinecones)
                Assert.That(conifers.Exists(c => Vector2.Distance(pc, c) <= 7.6f), Is.True, "Pinecone proxy must spawn beneath conifers.");
        }
    }
}
