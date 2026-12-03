using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.Gameplay.Runtime.Contracts.Movement;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.Gameplay.Tests.EditMode
{
    public sealed class MovementContractTests
    {
        [Test]
        public void ContactIdentitySurvivesProjectionAsAValue()
        {
            var subject = new SubjectRef(SubjectKind.Agent, "horse", 2);
            var execution = new ActionExecutionId(subject, 1);
            var key = new ActionEffectKey(execution, "hoof", 3, null);
            var point = new Vector3(4f, 1f, 7f);
            var contact = new GroundContact(key, "bank", "left-fore", "gravel", point, 24);

            Assert.That(contact, Is.EqualTo(new GroundContact(key, "bank", "left-fore", "gravel", point, 24)));
            Assert.That(contact, Is.Not.EqualTo(new GroundContact(key, "other-bank", "left-fore", "gravel", point, 24)));
        }
    }
}
