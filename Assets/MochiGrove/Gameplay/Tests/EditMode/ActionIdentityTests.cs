using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Actions;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using NUnit.Framework;

namespace MochiGrove.Gameplay.Tests.EditMode
{
    public sealed class ActionIdentityTests
    {
        [Test]
        public void SubjectIdentityIncludesKindAndIncarnation()
        {
            var subject = new SubjectRef(SubjectKind.Agent, "soldier", 2);

            Assert.That(subject, Is.EqualTo(new SubjectRef(SubjectKind.Agent, "soldier", 2)));
            Assert.That(subject, Is.Not.EqualTo(new SubjectRef(SubjectKind.Agent, "Soldier", 2)));
            Assert.That(subject, Is.Not.EqualTo(new SubjectRef(SubjectKind.Agent, "soldier", 3)));
            Assert.That(subject, Is.Not.EqualTo(new SubjectRef(SubjectKind.Body, "soldier", 2)));
        }

        [Test]
        public void EffectRetriesShareAKeyButDistinctConsequencesDoNot()
        {
            var driver = new SubjectRef(SubjectKind.Agent, "driver", 1);
            var execution = new ActionExecutionId(driver, 42);
            var target = new SubjectRef(SubjectKind.Agent, "target", 1);
            var keys = new HashSet<ActionEffectKey> { new ActionEffectKey(execution, "release", 0, target) };

            Assert.That(keys.Add(new ActionEffectKey(new ActionExecutionId(driver, 42), "release", 0, target)), Is.False);
            Assert.That(keys.Add(new ActionEffectKey(new ActionExecutionId(driver, 43), "release", 0, target)), Is.True);
            Assert.That(keys.Add(new ActionEffectKey(execution, "release", 1, target)), Is.True);
            Assert.That(keys.Add(new ActionEffectKey(execution, "release", 0, null)), Is.True);
            Assert.That(keys.Add(new ActionEffectKey(execution, "landing", 0, target)), Is.True);
        }

        [Test]
        public void NewActionKindsPreserveExistingOrdinals()
        {
            Assert.That((int)ActionKind.None, Is.Zero);
            Assert.That((int)ActionKind.Melee, Is.EqualTo(1));
            Assert.That((int)ActionKind.Ability, Is.EqualTo(2));
            Assert.That((int)ActionKind.Dodge, Is.EqualTo(3));
            Assert.That((int)ActionKind.Physical, Is.EqualTo(4));
            Assert.That((int)ActionKind.Mount, Is.EqualTo(5));
        }

        [Test]
        public void PairedParticipationRollsBackWhenTheLegacyCoordinatorIsBusy()
        {
            var driver = new SubjectRef(SubjectKind.Agent, "rider", 1);
            var partner = new SubjectRef(SubjectKind.Agent, "horse", 2);
            var driverActions = new ActionCoordinator();
            var partnerActions = new ActionCoordinator();
            var actors = new Dictionary<SubjectRef, ActionCoordinator> { [driver] = driverActions, [partner] = partnerActions };
            IActionParticipation actions = new ActionParticipation(subject => actors.GetValueOrDefault(subject));
            var execution = new ActionExecutionId(driver, 0);

            Assert.That(driverActions.TryAcquire(ActionKind.Ability, out var legacy), Is.True);
            Assert.That(actions.TryAcquire(execution, ActionKind.Mount, partner), Is.False);
            Assert.That(partnerActions.IsBusy, Is.False);
            Assert.That(driverActions.Release(legacy), Is.True);

            Assert.That(actions.TryAcquire(execution, ActionKind.Mount, partner), Is.True);
            Assert.That(actions.Owns(execution), Is.True);
            Assert.That(driverActions.Kind, Is.EqualTo(ActionKind.Mount));
            Assert.That(partnerActions.Kind, Is.EqualTo(ActionKind.Mount));

            actors.Remove(partner);
            partnerActions.CancelAll();
            Assert.That(partnerActions.TryAcquire(ActionKind.Melee, out var newAction), Is.True);
            Assert.That(actions.Owns(execution), Is.False);
            Assert.That(actions.Release(execution), Is.True);
            Assert.That(driverActions.IsBusy, Is.False);
            Assert.That(partnerActions.Owns(newAction), Is.True);
        }
    }
}
