using System;
using MochiGrove.Environment.Runtime;
using NUnit.Framework;

namespace MochiGrove.Environment.Tests.EditMode
{
    public sealed class ThermalCurveTests
    {
        [TestCase(-100)] [TestCase(0)] [TestCase(30)] [TestCase(100)]
        public void SensibleHeatInvertsTheIndependentCapacityFormula(double temperature)
        {
            var curve = new ThermalMixture(new ThermalMaterial("metal", 1, 3000, 4));
            Assert.That(curve.EnergyDensity(temperature), Is.EqualTo(3000 * temperature));
            Assert.That(curve.Temperature(3000 * temperature, out _), Is.EqualTo(temperature).Within(1e-9));
        }
        [TestCase(0, 0)] [TestCase(2500, 0.25)] [TestCase(10000, 1)]
        public void LatentEnergyChangesPhaseWithoutInventingTemperature(double energy, double fraction)
        {
            var curve = new ThermalMixture(new ThermalMaterial("water-test", 1, 2000, 0.5, true, 0, 10000, 4000));
            Assert.That(curve.Temperature(energy, out double actual), Is.Zero.Within(1e-10));
            Assert.That(actual, Is.EqualTo(fraction).Within(1e-10));
            Assert.That(curve.Temperature(18000, out _), Is.EqualTo(2));
            Assert.That(curve.Temperature(-4000, out _), Is.EqualTo(-2));
        }
        [Test]
        public void EveryMaterialFractionContributesIncludingASmallPaintLayer()
        {
            var curve = new ThermalMixture(new[] { new ThermalMaterial("a", 1, 100, 2), new ThermalMaterial("b", 1, 10000, 1) }, new[] { 0.99, 0.01 });
            Assert.That(curve.EnergyDensity(10), Is.EqualTo((0.99 * 100 + 0.01 * 10000) * 10).Within(1e-9));
            Assert.That(curve.Temperature(curve.EnergyDensity(10), out _), Is.EqualTo(10).Within(1e-9));
        }
        [Test]
        public void MixtureWithDifferentTransitionTemperaturesHasTwoIndependentPlateaus()
        {
            var curve = new ThermalMixture(new[] { new ThermalMaterial("a", 1, 100, 1, true, 0, 1000, 100), new ThermalMaterial("b", 1, 100, 1, true, 10, 2000, 100) }, new[] { 0.5, 0.5 });
            foreach (double temperature in new[] { -50.0, -1.0, 1.0, 5.0, 11.0, 30.0 })
                Assert.That(curve.Temperature(curve.EnergyDensity(temperature), out _), Is.EqualTo(temperature).Within(1e-8));
            Assert.That(curve.Temperature(curve.EnergyDensity(10, 0.5), out _), Is.EqualTo(10).Within(1e-8));
        }
        [Test]
        public void MissingAndNonFiniteMaterialDataIsRejected()
        {
            Assert.Throws<ArgumentException>(() => new ThermalMaterial("", 1, 100, 1));
            Assert.Throws<ArgumentException>(() => new ThermalMaterial("a", 1, double.NaN, 1));
            Assert.Throws<ArgumentException>(() => new ThermalMaterial("a", 1, 100, -1));
            Assert.Throws<ArgumentException>(() => new ThermalMixture(new[] { new ThermalMaterial("a", 1, 100, 1) }, new[] { 0.0 }));
        }
        [Test]
        public void ContentSignatureDetectsChangedCoefficientsEvenWithoutAnAuthorRevisionBump()
        {
            var a = new ThermalMixture(new ThermalMaterial("a", 1, 100, 1));
            var b = new ThermalMixture(new ThermalMaterial("a", 1, 200, 1));
            Assert.That(a.Signature, Is.Not.EqualTo(b.Signature));
        }
    }
}
