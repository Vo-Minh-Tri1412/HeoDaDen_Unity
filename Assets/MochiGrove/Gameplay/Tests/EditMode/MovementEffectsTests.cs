using MochiGrove.Gameplay.Runtime.Status;
using NUnit.Framework;

namespace MochiGrove.Gameplay.Tests.EditMode
{
    public sealed class MovementEffectsTests
    {
        [Test]
        public void StrongerSlowExpiresAndRefreshingOneSourceDoesNotStackIt()
        {
            var effects = new MovementEffects();
            effects.Apply("cold", .8f, 30);
            effects.Apply("cold", .8f, 50);
            effects.Apply("stagger", .5f, 40);
            Assert.That(effects.ReadMultiplier(39), Is.EqualTo(.5f));
            Assert.That(effects.ReadMultiplier(40), Is.EqualTo(.8f));
            Assert.That(effects.ReadMultiplier(50), Is.EqualTo(1));
        }
    }
}
