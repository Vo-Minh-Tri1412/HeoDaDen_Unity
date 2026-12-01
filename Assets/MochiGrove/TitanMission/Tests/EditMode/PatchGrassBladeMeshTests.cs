using MochiGrove.TitanMission.Integration;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MochiGrove.TitanMission.Tests.EditMode
{
    public sealed class PatchGrassBladeMeshTests
    {
        [Test]
        public void BladeMeshHasValidGeometryAndMonotonicQualityBudgets()
        {
            var mesh = PatchMeadowGrassRenderer.BuildBladeMesh(5);
            try
            {
                Assert.That(mesh.vertexCount, Is.EqualTo(12));
                Assert.That(mesh.GetIndexCount(0), Is.EqualTo(30));
                Assert.That(mesh.bounds.size.y, Is.GreaterThan(0.5f));
                foreach (var v in mesh.vertices)
                    Assert.That(v.y, Is.GreaterThanOrEqualTo(0f).And.LessThanOrEqualTo(1f));
            }
            finally
            {
                Object.DestroyImmediate(mesh);
            }

            int low = PatchMeadowGrassRenderer.BudgetForQuality(GraphicsQualityPreset.Low);
            int med = PatchMeadowGrassRenderer.BudgetForQuality(GraphicsQualityPreset.Medium);
            int high = PatchMeadowGrassRenderer.BudgetForQuality(GraphicsQualityPreset.High);
            Assert.That(low, Is.GreaterThan(0).And.LessThan(med));
            Assert.That(med, Is.LessThan(high));
        }

        [Test]
        public void ClumpMeshPacksMultipleFannedBladesWithNormalizedDirections()
        {
            var clump = PatchMeadowGrassRenderer.BuildClumpMesh(3, 4);
            try
            {
                Assert.That(clump.vertexCount, Is.EqualTo(30));
                Assert.That(clump.GetIndexCount(0), Is.EqualTo(72));
                var normals = clump.normals;
                Assert.That(normals.Length, Is.EqualTo(30));
                Assert.That(new Vector2(normals[0].x, normals[0].y).magnitude, Is.EqualTo(1f).Within(0.01f));
                Assert.That(Vector2.Distance(
                    new Vector2(normals[0].x, normals[0].y),
                    new Vector2(normals[10].x, normals[10].y)), Is.GreaterThan(0.5f));
            }
            finally
            {
                Object.DestroyImmediate(clump);
            }
        }

        [Test]
        public void HashFloatDecorrelatesJitterOffsetsAcrossAllQuadrants()
        {
            int q1 = 0, q2 = 0, q3 = 0, q4 = 0;
            double absDiffSum = 0;
            const int n = 512;
            for (int i = 0; i < n; i++)
            {
                uint h = PatchMeadowGrassRenderer.HashCell(i * 73856093, (i * 19349663) ^ 0x5555);
                float jx = PatchMeadowGrassRenderer.HashFloat(h ^ 0xA24BAED5u) - 0.5f;
                float jz = PatchMeadowGrassRenderer.HashFloat(h ^ 0x61C88647u) - 0.5f;
                absDiffSum += System.Math.Abs(jx - jz);
                if (jx >= 0f && jz >= 0f) q1++;
                else if (jx < 0f && jz >= 0f) q2++;
                else if (jx < 0f && jz < 0f) q3++;
                else q4++;
            }

            Assert.That(absDiffSum / n, Is.GreaterThan(0.25), "X and Z jitter must be decorrelated.");
            Assert.That(q1, Is.GreaterThan(80));
            Assert.That(q2, Is.GreaterThan(80));
            Assert.That(q3, Is.GreaterThan(80));
            Assert.That(q4, Is.GreaterThan(80));
        }
    }
}
