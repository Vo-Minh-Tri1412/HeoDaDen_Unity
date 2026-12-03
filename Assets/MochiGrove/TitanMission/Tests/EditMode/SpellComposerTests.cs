using MochiGrove.PlayerFoundation.Runtime;
using NUnit.Framework;
using UnityEditor;

namespace MochiGrove.TitanMission.Tests.EditMode
{
    public sealed class SpellComposerTests
    {
        private const string Elements = "Assets/MochiGrove/TitanMission/Content/Sandbox/Elements/";
        private static T Load<T>(string name) where T : UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(Elements + name);

        [Test]
        public void EveryElementWorksWithEveryMethodAndPureManaNeverCollides()
        {
            var draw = Load<CastMethod>("Methods/Draw.asset");
            var aim = Load<CastMethod>("Methods/Aim.asset");
            var place = Load<CastMethod>("Methods/Place.asset");
            var channel = Load<CastMethod>("Methods/Channel.asset");
            Assert.That(draw && aim && place && channel, Is.True);
            foreach (var name in new[] { "Fire", "Ice", "Water", "Earth", "Wind", "Light", "Darkness" })
            {
                var element = Load<MagicElement>(name + ".asset");
                Assert.That(element, Is.Not.Null, name);
                var drawn = SpellComposer.Projectile(element, draw);
                var aimed = SpellComposer.Projectile(element, aim);
                Assert.That(drawn.HasValue && aimed.HasValue, Is.True, name);
                Assert.That(drawn.Value.Id, Is.EqualTo(element.Id + ".draw"));
                Assert.That(SpellComposer.Placed(element, place).HasValue, Is.True, name);
                Assert.That(SpellComposer.Placed(element, channel)?.Channelled, Is.True, name);
                Assert.That(drawn.Value.PassesThrough, Is.EqualTo(element.PureMana), name);
                if (element.PureMana) Assert.That(drawn.Value.Damage, Is.Zero, name);
                Assert.That(drawn.Value.CostFor(10), Is.GreaterThan(drawn.Value.CostFor(1)), "longer strokes cost more");
            }
            Assert.That(Load<MagicElement>("Light.asset").PureMana && Load<MagicElement>("Darkness.asset").PureMana, Is.True);
            Assert.That(SpellComposer.TryOverride(Load<MagicElement>("Light.asset"), place, null, out var special), Is.True);
            Assert.That(special.Id, Is.EqualTo("sandbox.scout-orb").Or.Not.Empty);
            Assert.That(SpellComposer.TryOverride(Load<MagicElement>("Fire.asset"), place, null, out var campfire), Is.True);
            Assert.That(campfire.Id, Is.EqualTo("sandbox.ignite"));
        }
    }
}
