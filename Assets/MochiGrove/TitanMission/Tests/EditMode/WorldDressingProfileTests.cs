using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using MochiGrove.TitanMission.Editor;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MochiGrove.TitanMission.Tests.EditMode
{
    public sealed class WorldDressingProfileTests
    {
        private readonly List<Object> created = new();

        [TearDown]
        public void TearDown()
        {
            for (int i = created.Count - 1; i >= 0; i--)
            {
                if (created[i]) Object.DestroyImmediate(created[i]);
            }
            created.Clear();
        }

        [Test]
        public void PlacementCsvIsDeterministicRespectsExclusionsAndVariesHeightsWithRoots()
        {
            var profile = ScriptableObject.CreateInstance<WorldDressingProfile>();
            created.Add(profile);
            profile.seed = 20261130;
            profile.minClearanceFromSpawn = 16f;
            profile.reservedZoneRadius = 6f;
            profile.maxSlopeCosine = 0.78f;

            profile.treeCategories = new[]
            {
                new WorldDressingCategory
                {
                    label = "Tall Trees",
                    prefabNames = new[] { "Tree", "TallSpruce", "TwistedTree" },
                    minScale = 0.65f,
                    maxScale = 1.75f,
                    clearance = 4.0f,
                    occupiedRadius = 3.5f,
                    weight = 1f,
                    rootPrefabName = "ExposedRoots",
                    rootChance = 1f,
                    minScaleForRoots = 1.0f
                }
            };
            profile.rockCategories = new[]
            {
                new WorldDressingCategory
                {
                    label = "Boulders",
                    prefabNames = new[] { "Boulder", "CrackedBoulder" },
                    minScale = 0.8f,
                    maxScale = 1.6f,
                    clearance = 2.0f,
                    occupiedRadius = 1.5f,
                    weight = 1f
                }
            };
            profile.floraCategories = new[]
            {
                new WorldDressingCategory
                {
                    label = "Grass",
                    prefabNames = new[] { "Dry Grass" },
                    minScale = 0.9f,
                    maxScale = 1.3f,
                    clearance = 1.4f,
                    occupiedRadius = 1.2f,
                    weight = 1f
                }
            };
            profile.zones = new[]
            {
                new WorldDressingZone { label = "ZoneA", minX = 1950f, maxX = 2050f, minZ = 4700f, maxZ = 4800f, treeCount = 14, rockCount = 10, floraCount = 16 }
            };

            string[] header = { "id,prefab,x,z,yaw,scale" };
            var reserved = new[] { new Vector2(2000f, 4750f) };
            Vector3 FlatOrSlopedGround(Vector2 xz) => xz.x < 1960f ? new Vector3(xz.x, (xz.x - 1950f) * 3f, xz.y) : new Vector3(xz.x, 780f, xz.y);
            bool InWorld(Vector3 p) => true;
            bool InChannel(Vector3 p) => p.z >= 4785f;

            var firstRun = profile.BuildPlacementCsv(header, reserved, FlatOrSlopedGround, InWorld, InChannel);
            var secondRun = profile.BuildPlacementCsv(header, reserved, FlatOrSlopedGround, InWorld, InChannel);

            Assert.That(firstRun, Is.EqualTo(secondRun));
            Assert.That(firstRun.Count, Is.GreaterThan(20));

            var treeScales = new List<float>();
            bool hasRoots = false;
            foreach (string row in firstRun.Skip(1))
            {
                string[] cols = row.Split(',');
                string prefab = cols[1];
                float x = float.Parse(cols[2], CultureInfo.InvariantCulture);
                float z = float.Parse(cols[3], CultureInfo.InvariantCulture);
                float scale = float.Parse(cols[5], CultureInfo.InvariantCulture);

                Assert.That(Vector2.Distance(new Vector2(x, z), reserved[0]), Is.GreaterThanOrEqualTo(profile.reservedZoneRadius - 1e-3f));
                Assert.That(z, Is.LessThan(4785f));
                Assert.That(x, Is.GreaterThanOrEqualTo(1960f), "Steep slope below x=1960 should be rejected.");

                if (prefab == "ExposedRoots") hasRoots = true;
                else if (prefab is "Tree" or "TallSpruce" or "TwistedTree") treeScales.Add(scale);
            }

            Assert.That(hasRoots, Is.True, "Qualifying large trees must place ExposedRoots.");
            Assert.That(treeScales.Max() - treeScales.Min(), Is.GreaterThan(0.35f), "Trees must vary in scale/height.");
        }

        [Test]
        public void BiomeRulesExcludeBroadleafFromSnowAndClusterWoodlandCompanions()
        {
            var profile = ScriptableObject.CreateInstance<WorldDressingProfile>();
            created.Add(profile);
            profile.seed = 987654;
            profile.treeCategories = new[]
            {
                new WorldDressingCategory
                {
                    label = "Meadow Broadleaf",
                    prefabNames = new[] { "Tree" },
                    minScale = 1f, maxScale = 1.2f,
                    clearance = 3.5f, occupiedRadius = 3f, weight = 1f,
                    allowInSnow = false, allowInBarren = false,
                    companionPrefabs = new[] { "WoodlandFern", "BerryBush" },
                    minCompanions = 1, maxCompanions = 2
                },
                new WorldDressingCategory
                {
                    label = "Snow Spruce",
                    prefabNames = new[] { "Spruce" },
                    minScale = 1f, maxScale = 1.2f,
                    clearance = 3.5f, occupiedRadius = 3f, weight = 1f,
                    allowInSnow = true, allowInBarren = false
                }
            };
            profile.floraCategories = new[]
            {
                new WorldDressingCategory
                {
                    label = "Lush Flora",
                    prefabNames = new[] { "WoodlandFern" },
                    clearance = 1.4f, occupiedRadius = 1.2f, weight = 1f,
                    allowInSnow = false, allowInBarren = false
                }
            };
            profile.zones = new[]
            {
                new WorldDressingZone { label = "SplitZone", minX = 1960f, maxX = 2040f, minZ = 4700f, maxZ = 4760f, treeCount = 14, floraCount = 12 }
            };

            string[] header = { "id,prefab,x,z,yaw,scale" };
            WorldBiomeWeights SampleBiome(Vector2 xz) =>
                xz.x < 2000f
                    ? new WorldBiomeWeights(meadow: 0f, forest: 0f, snow: 0.9f, rock: 0.1f, sand: 0f)
                    : new WorldBiomeWeights(meadow: 0.3f, forest: 0.7f, snow: 0f, rock: 0f, sand: 0f);

            var rows = profile.BuildPlacementCsv(header, Array.Empty<Vector2>(),
                xz => new Vector3(xz.x, 780f, xz.y), _ => true, _ => false, SampleBiome);

            bool sawCompanions = false;
            bool sawSnowSpruce = false;
            foreach (string row in rows.Skip(1))
            {
                string[] cols = row.Split(',');
                string prefab = cols[1];
                float x = float.Parse(cols[2], CultureInfo.InvariantCulture);
                if (x < 2000f)
                {
                    Assert.That(prefab, Is.EqualTo("Spruce"), "Snow half must never spawn broadleaf trees or lush flora.");
                    sawSnowSpruce = true;
                }
                else if (prefab is "WoodlandFern" or "BerryBush")
                {
                    sawCompanions = true;
                }
            }
            Assert.That(sawSnowSpruce, Is.True);
            Assert.That(sawCompanions, Is.True);
        }
    }
}
