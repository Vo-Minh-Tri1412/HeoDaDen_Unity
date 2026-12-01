using MochiGrove.TitanMission.Integration;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.TitanMission.Tests.EditMode
{
    public sealed class ElementalActorStateTests
    {
        [Test]
        public void TransitionsAcrossFireWaterIceAndWind()
        {
            var go = new GameObject("Actor");
            try
            {
                var state = go.AddComponent<ElementalActorState>();
                state.Configure(1f);

                state.ApplyThermal(25f, Vector3.back);
                Assert.That(state.IsBurning, Is.True);
                Assert.That(state.SpeedMultiplier, Is.GreaterThan(1f));

                state.ApplyWet(6f, Vector3.back);
                Assert.That(state.IsBurning, Is.False);
                Assert.That(state.IsWet, Is.True);

                state.ApplyThermal(-20f, Vector3.back);
                Assert.That(state.IsChilled, Is.True);
                Assert.That(state.IsFrozen, Is.True);
                Assert.That(state.SpeedMultiplier, Is.LessThan(.3f));

                state.ApplyWindPush(new Vector3(12f, 4f, 0f));
                Vector3 moved = state.ConsumeDisplacement(.1f);
                Assert.That(moved.x, Is.GreaterThan(0f));
                Assert.That(moved.y, Is.Zero);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
