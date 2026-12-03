using System.Collections.Generic;
using System.Linq;
using MochiGrove.World.Runtime.Ecosystem;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.World.Tests.EditMode
{
    public sealed class EcosystemScatterTests
    {
        private sealed class FlatField : IEcosystemField
        {
            public float forest = 0.5f;
            public Vector3 normal = Vector3.up;
            public float meadow = 1f;
            public float trailX = float.NaN;
            public EcosystemTopography topography = new EcosystemTopography(0, 0, 0.5f);
            public float Height(float x, float z) => 10f;
            public Vector3 Normal(float x, float z) => normal;
            public float ForestBiome(float x, float z) => forest;
            public float TrailDistance(float x, float z) => float.IsNaN(trailX) ? float.PositiveInfinity : Mathf.Abs(x - trailX);
            public float Moisture(float x, float z) => topography.Moisture;
            public EcosystemTopography Topography(float x, float z) => topography;
            public float Surface(string surfaceId, float x, float z) => surfaceId == "Snow" ? 0f : meadow;
        }

        private GameObject model;

        [SetUp] public void SetUp() => model = new GameObject("model");
        [TearDown] public void TearDown() => Object.DestroyImmediate(model);

        private EcosystemProfile Profile(params EcosystemLayer[] layers)
        {
            var profile = ScriptableObject.CreateInstance<EcosystemProfile>();
            profile.Configure("Forest", "Meadow", new EcosystemStandSettings { forestBias = 0 }, layers);
            return profile;
        }

        private EcosystemLayer Layer(string id, float density, float spacing, float footprint = 0, float slopeMax = 30) => new EcosystemLayer
        {
            id = id, densityPer100m2 = density, minSpacing = spacing, footprintRadius = footprint,
            slopeDegrees = new Vector2(0, slopeMax), trailClearanceMetres = 1.5f,
            species = new List<EcosystemSpecies> { new EcosystemSpecies { model = model } }
        };

        private static readonly Rect Area = new Rect(0, 0, 80, 80);

        [Test]
        public void SameSeedProducesIdenticalPlacements()
        {
            var profile = Profile(Layer("a", 4, 2, 0.5f), Layer("b", 20, 0.6f));
            var first = new EcosystemScatter(profile, new FlatField(), 7).Generate(Area, Area);
            var second = new EcosystemScatter(profile, new FlatField(), 7).Generate(Area, Area);
            Assert.That(first.Count, Is.GreaterThan(50));
            Assert.That(second.Select(p => p.Position), Is.EqualTo(first.Select(p => p.Position)));
        }

        [Test]
        public void EditingLaterLayerDoesNotMoveEarlierLayer()
        {
            var baseline = new EcosystemScatter(Profile(Layer("a", 4, 2, 0.5f), Layer("b", 20, 0.6f)), new FlatField(), 3)
                .Generate(Area, Area).Where(p => p.Layer == 0).Select(p => p.Position).ToList();
            var edited = new EcosystemScatter(Profile(Layer("a", 4, 2, 0.5f), Layer("b", 5, 1.2f)), new FlatField(), 3)
                .Generate(Area, Area).Where(p => p.Layer == 0).Select(p => p.Position).ToList();
            Assert.That(edited, Is.EqualTo(baseline));
        }

        [Test]
        public void RespectsMinimumSpacingAndFootprints()
        {
            var placements = new EcosystemScatter(Profile(Layer("trees", 10, 3, 1f), Layer("grass", 40, 0.5f)), new FlatField(), 11)
                .Generate(Area, Area);
            var trees = placements.Where(p => p.Layer == 0).ToList();
            var grass = placements.Where(p => p.Layer == 1).ToList();
            Assert.That(trees.Count, Is.GreaterThan(10));
            for (int i = 0; i < trees.Count; i++)
                for (int j = i + 1; j < trees.Count; j++)
                    Assert.That(Flat(trees[i].Position - trees[j].Position), Is.GreaterThanOrEqualTo(3f - 1e-3f));
            foreach (var g in grass)
                foreach (var t in trees)
                    Assert.That(Flat(g.Position - t.Position), Is.GreaterThanOrEqualTo(t.Scale * 1f - 1e-3f));
        }

        [Test]
        public void RejectsSteepSlopesAndTrails()
        {
            var steep = new FlatField { normal = Quaternion.Euler(0, 0, 40) * Vector3.up };
            Assert.That(new EcosystemScatter(Profile(Layer("a", 20, 1)), steep, 1).Generate(Area, Area), Is.Empty);

            var trail = new FlatField { trailX = 40 };
            var placements = new EcosystemScatter(Profile(Layer("a", 20, 1)), trail, 1).Generate(Area, Area);
            Assert.That(placements, Is.Not.Empty);
            Assert.That(placements.All(p => Mathf.Abs(p.Position.x - 40) >= 1.5f));
        }

        [Test]
        public void ForestBiomeShiftsBalanceTowardForest()
        {
            var profile = Profile(Layer("a", 1, 1));
            var open = new EcosystemScatter(profile, new FlatField { forest = 0f }, 5);
            var forest = new EcosystemScatter(profile, new FlatField { forest = 1f }, 5);
            float openMean = 0, forestMean = 0;
            for (int x = 0; x < 600; x += 10)
                for (int z = 0; z < 600; z += 10) { openMean += open.Forestness(x, z); forestMean += forest.Forestness(x, z); }
            Assert.That(forestMean, Is.GreaterThan(openMean * 3f));
        }

        [Test]
        public void ShadedMoistHollowsSupportDenserStandsThanExposedRidges()
        {
            var trees = Layer("trees", 3, 4);
            trees.openGround = 0;
            trees.forestEdge = 0.3f;
            var profile = Profile(trees);
            profile.Stands.shadedAspectInfluence = 0.08f;
            profile.Stands.hollowInfluence = 0.12f;
            profile.Stands.moistureInfluence = 0.1f;
            var hollow = new FlatField { topography = new EcosystemTopography(0.55f, 0.6f, 0.8f) };
            var ridge = new FlatField { topography = new EcosystemTopography(-0.55f, -0.6f, 0.2f) };
            var sheltered = new EcosystemScatter(profile, hollow, 8);
            var exposed = new EcosystemScatter(profile, ridge, 8);
            Assert.That(sheltered.Generate(Area, Area).Count, Is.GreaterThan(exposed.Generate(Area, Area).Count));
            Assert.That(sheltered.Forestness(40, 40), Is.GreaterThan(exposed.Forestness(40, 40)));
        }

        [Test]
        public void AssociatedLayerStaysNearItsParentAndFacesAway()
        {
            var trees = Layer("trees", 2, 6, 0.8f);
            var roots = Layer("roots", 30, 0.6f);
            roots.nearLayer = "trees";
            roots.nearDistance = new Vector2(0.5f, 2f);
            roots.nearStrength = 1f;
            roots.ignoreFootprints = true;
            roots.faceAwayFromNear = true;
            var placements = new EcosystemScatter(Profile(trees, roots), new FlatField(), 9).Generate(Area, Area);
            var parents = placements.Where(p => p.Layer == 0).ToList();
            var children = placements.Where(p => p.Layer == 1).ToList();
            Assert.That(children.Count, Is.GreaterThan(5));
            foreach (var child in children)
            {
                var parent = parents.OrderBy(p => Flat(p.Position - child.Position)).First();
                float distance = Flat(parent.Position - child.Position);
                Assert.That(distance, Is.InRange(0.5f - 1e-3f, 2f + 1e-3f));
                var outward = new Vector3(child.Position.x - parent.Position.x, 0, child.Position.z - parent.Position.z).normalized;
                Assert.That(Vector3.Dot(child.Rotation * Vector3.forward, outward), Is.GreaterThan(0.5f));
            }
        }

        [Test]
        public void BiomeGateKeepsEcosystemOnItsSurfaces()
        {
            var meadow = Layer("meadow", 20, 1);
            var snow = Layer("snow", 20, 1);
            snow.requiredSurfaces = "Snow";
            var profile = Profile(meadow, snow);
            profile.SetRequiredSurfaces("Meadow");
            var placements = new EcosystemScatter(profile, new FlatField(), 4).Generate(Area, Area);
            Assert.That(placements.Any(p => p.Layer == 0), Is.True);
            Assert.That(placements.Any(p => p.Layer == 1), Is.False);
        }

        [TestCase(0.12f, 0f)]
        [TestCase(0.50f, 0.5f)]
        [TestCase(0.90f, 1f)]
        public void BiomeBlendRangeFeathersTheEdge(float weight, float expected)
        {
            var layer = Layer("meadow", 5, 1);
            var profile = Profile(layer);
            try
            {
                profile.SetRequiredSurfaces("Meadow");
                profile.SetBiomeBlendRange(new Vector2(0.15f, 0.85f));
                var scatter = new EcosystemScatter(profile, new FlatField { meadow = weight }, 7);
                Assert.That(scatter.Gate(layer, 0, 0), Is.EqualTo(expected).Within(1e-5f));
            }
            finally
            {
                Object.DestroyImmediate(profile);
            }
        }

        [Test]
        public void ReliefIsDeterministicAndScalesWithRuggedness()
        {
            var relief = new TerrainRelief();
            var snow = new ReliefBiomes(1, 0, 0, 0, 0);
            var meadow = new ReliefBiomes(0, 0, 1, 0, 0);
            float snowRange = 0, meadowRange = 0;
            for (int i = 0; i < 400; i++)
            {
                float x = i * 37.3f - 5000f, z = i * 11.9f + 1200f;
                Assert.That(relief.Apply(x, z, 500f, snow), Is.EqualTo(relief.Apply(x, z, 500f, snow)));
                snowRange = Mathf.Max(snowRange, Mathf.Abs(relief.Apply(x, z, 500f, snow) - 500f));
                meadowRange = Mathf.Max(meadowRange, Mathf.Abs(relief.Apply(x, z, 500f, meadow) - 500f));
            }
            Assert.That(meadowRange, Is.LessThan(6f));
            Assert.That(snowRange, Is.GreaterThan(meadowRange * 3f));
        }

        [Test]
        public void SnowAndHighRockLoseTerracingWhileLowRockKeepsIt()
        {
            var relief = new TerrainRelief { terraceCoverage = 1f };
            var withoutTerraces = new TerrainRelief { terraceCoverage = 0f };
            var snow = new ReliefBiomes(1, 0, 0, 0, 0);
            var rock = new ReliefBiomes(0, 0, 0, 1, 0);
            bool lowRockChanged = false;
            for (int i = 0; i < 20; i++)
            {
                float x = i * 30f, z = i * 11.9f;
                Assert.That(relief.Apply(x, z, 500, snow), Is.EqualTo(withoutTerraces.Apply(x, z, 500, snow)));
                Assert.That(relief.Apply(x, z, 1400, rock), Is.EqualTo(withoutTerraces.Apply(x, z, 1400, rock)));
                lowRockChanged |= !Mathf.Approximately(relief.Apply(x, z, 500, rock), withoutTerraces.Apply(x, z, 500, rock));
            }
            Assert.That(lowRockChanged, Is.True);
        }

        [Test]
        public void LeanAndCrownSpreadVaryShapeWithinLimits()
        {
            var layer = Layer("trees", 4, 2);
            layer.leanDegrees = 8;
            layer.crownSpread = 0.25f;
            var placements = new EcosystemScatter(Profile(layer), new FlatField(), 2).Generate(Area, Area);
            Assert.That(placements.Select(p => p.Width).Distinct().Count(), Is.GreaterThan(10));
            Assert.That(placements.All(p => p.Width >= 0.75f - 1e-3f && p.Width <= 1.25f + 1e-3f));
            Assert.That(placements.All(p => Vector3.Angle(Vector3.up, p.Rotation * Vector3.up) <= 8.01f));
            Assert.That(placements.Any(p => Vector3.Angle(Vector3.up, p.Rotation * Vector3.up) > 1f));
        }

        private static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
    }
}
