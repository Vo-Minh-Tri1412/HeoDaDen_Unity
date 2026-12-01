using MochiGrove.World.Runtime;
using NUnit.Framework;

namespace MochiGrove.World.Tests.EditMode
{
    public sealed class WorldConditionsTests
    {
        [Test]
        public void WeatherAndDaylightSampleFromSessionTime()
        {
            var weather = new WorldConditions();
            weather.Sample(0);
            Assert.That(weather.Hour, Is.EqualTo(8));
            Assert.That(weather.Visibility, Is.EqualTo(1));
            weather.Sample(270);
            Assert.That(weather.Fog, Is.EqualTo(1));
            Assert.That(weather.Visibility, Is.EqualTo(.58f).Within(.001f));
            weather.Sample(610);
            Assert.That(weather.Daylight, Is.EqualTo(0));
            Assert.That(weather.Visibility, Is.LessThan(.7f));
        }
    }
}
