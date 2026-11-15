using System;
using MochiGrove.World.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.World.Tests.EditMode
{
    public sealed class IslandGridTests
    {
        private IslandDefinition island;

        [SetUp]
        public void SetUp() => island = ScriptableObject.CreateInstance<IslandDefinition>();

        [TearDown]
        public void TearDown() => UnityEngine.Object.DestroyImmediate(island);

        [Test]
        public void GridKeepsOriginalMetreSpacingAndCentredOceanPadding()
        {
            Assert.That(island.WorldSize, Is.EqualTo(16253.968253968254).Within(1e-8));
            var southWest = island.CellOrigin(Vector2Int.zero);
            Assert.That(southWest.x + 32 * island.SampleSpacing, Is.EqualTo(-8000).Within(0.001));
            Assert.That(southWest.z + 32 * island.SampleSpacing, Is.EqualTo(-8000).Within(0.001));
        }

        [Test]
        public void EveryCellCentreMapsBackToItsOwnCoordinate()
        {
            for (int z = 0; z < 8; z++)
                for (int x = 0; x < 8; x++)
                {
                    var expected = new Vector2Int(x, z);
                    Assert.That(island.TryGetCell(island.CellBounds(expected).center, out var result), Is.True);
                    Assert.That(result, Is.EqualTo(expected));
                }
        }

        [Test]
        public void OutsideAndNonFiniteCoordinatesAreRejected()
        {
            Assert.That(island.TryGetCell(new Vector3(9000, 0, 0), out _), Is.False);
            Assert.That(island.TryGetCell(new Vector3(-9000, 0, 0), out _), Is.False);
            Assert.That(island.TryGetCell(new Vector3(float.NaN, 0, 0), out _), Is.False);
        }

        [Test]
        public void UnsupportedHeightResolutionCannotEnterCatalog()
        {
            Assert.Throws<InvalidOperationException>(() => island.Configure("invalid", 8, 505, 4, -180, 3200));
        }
    }
}
