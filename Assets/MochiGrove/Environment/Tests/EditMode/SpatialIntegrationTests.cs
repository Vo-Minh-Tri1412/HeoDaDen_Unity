using System;
using MochiGrove.Environment.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.Environment.Tests.EditMode
{
    public sealed class SpatialIntegrationTests
    {
        [Test]
        public void UniformFieldIntegratesWholeBoxAndVisibleHalfInCubicMetres()
        {
            var shape = ThermalVolume.Box(Vector3.zero, Vector3.one, Quaternion.identity);
            Assert.That(ThermalVolumeIntegrator.WeightedVolume(shape, Vector3.zero, 10, 0, 3, new OpenExposure(), default), Is.EqualTo(8).Within(1e-5));
            Assert.That(ThermalVolumeIntegrator.WeightedVolume(shape, Vector3.zero, 10, 0, 3, new HalfSpaceExposure(), default), Is.EqualTo(4).Within(1e-5));
        }
        [Test]
        public void SphereVolumeAgreesWithIndependentAnalyticReferenceWithinFivePercent()
        {
            var shape = ThermalVolume.Box(Vector3.zero, Vector3.one * 2, Quaternion.identity);
            double integral = ThermalVolumeIntegrator.WeightedVolume(shape, Vector3.zero, 1, 0, 4, new OpenExposure(), default);
            Assert.That(integral, Is.EqualTo(4 * Math.PI / 3).Within(4 * Math.PI / 3 * 0.05));
        }
        [Test]
        public void RadialLinearFalloffHasTheAnalyticSphereIntegral()
        {
            var shape = ThermalVolume.Box(Vector3.zero, Vector3.one * 2, Quaternion.identity);
            double integral = ThermalVolumeIntegrator.WeightedVolume(shape, Vector3.zero, 1, 1, 4, new OpenExposure(), default);
            // integral(4*pi*r²*(1-r), r=0..1) = pi/3.
            Assert.That(integral, Is.EqualTo(Math.PI / 3).Within(Math.PI / 3 * 0.05));
        }
        [Test]
        public void TinyObjectInsideAuraIsNotDroppedBecauseItsCentreMissesAGlobalVoxel()
        {
            var shape = ThermalVolume.Sphere(new Vector3(0.11f, 0.2f, 0.09f), 0.05f);
            double integral = ThermalVolumeIntegrator.WeightedVolume(shape, Vector3.zero, 1, 0, 4, new OpenExposure(), default);
            Assert.That(integral, Is.EqualTo(shape.CubicMetres).Within(shape.CubicMetres * 0.05));
        }
        [Test]
        public void GridUsesHalfOpenCellsAndMathematicalFloorForNegativeAirPages()
        {
            var grid = new EnvironmentGrid(2, -8, -8, 4);
            Assert.That(grid.X(-8), Is.EqualTo(0)); Assert.That(grid.X(0), Is.EqualTo(4));
            Assert.That(grid.Region(4, 0), Is.EqualTo(new EnvironmentRegion(1, 0)));
            Assert.That(EnvironmentGrid.FloorDivide(-1, 8), Is.EqualTo(-1));
            Assert.That(EnvironmentGrid.FloorDivide(-8, 8), Is.EqualTo(-1));
            Assert.That(EnvironmentGrid.FloorDivide(-9, 8), Is.EqualTo(-2));
        }
    }
}
