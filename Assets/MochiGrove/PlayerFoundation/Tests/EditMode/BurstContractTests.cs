using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.PlayerFoundation.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.PlayerFoundation.Tests.EditMode
{
    public sealed class BurstContractTests
    {
        [Test]
        public void ReleasedBurstPreservesThePlanAndItsExactManaCost()
        {
            var execution = new ActionExecutionId(new SubjectRef(SubjectKind.Agent, "caster", 1), 12);
            var plan = new BurstPlan(execution, "light", "burst", "flare-profile", "river",
                new Vector3(1f, 2f, 3f), 30, 60, 4f, 23.5f);

            var release = new BurstRelease(plan);
            plan = default;

            Assert.That(release.Plan.Execution, Is.EqualTo(execution));
            Assert.That(release.Plan.RegionId, Is.EqualTo("river"));
            Assert.That(release.Plan.EndTick, Is.EqualTo(60));
            Assert.That(release.PaidMana, Is.EqualTo(23.5f));
            Assert.That(release.Plan, Is.Not.EqualTo(plan));
        }
    }
}
