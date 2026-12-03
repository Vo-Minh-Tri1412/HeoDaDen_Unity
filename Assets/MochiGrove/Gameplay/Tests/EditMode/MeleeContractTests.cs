using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.Gameplay.Runtime.Contracts.Melee;
using NUnit.Framework;

namespace MochiGrove.Gameplay.Tests.EditMode
{
    public sealed class MeleeContractTests
    {
        [Test]
        public void ImpactRetryDeduplicationIncludesWindowRecipientAndWorldFeature()
        {
            var driver = new SubjectRef(SubjectKind.Agent, "driver", 1);
            var recipient = new SubjectRef(SubjectKind.Agent, "target", 1);
            var execution = new ActionExecutionId(driver, 40);
            var impacts = new HashSet<ImpactKey> { new ImpactKey(execution, "first", recipient, null) };

            Assert.That(impacts.Add(new ImpactKey(execution, "first", recipient, null)), Is.False);
            Assert.That(impacts.Add(new ImpactKey(execution, "follow-up", recipient, null)), Is.True);
            Assert.That(impacts.Add(new ImpactKey(execution, "first", null, "wall")), Is.True);
            Assert.That(impacts.Add(new ImpactKey(execution, "first", null, "floor")), Is.True);
            var replacedRecipient = new SubjectRef(SubjectKind.Agent, "target", 2);
            Assert.That(impacts.Add(new ImpactKey(execution, "first", replacedRecipient, null)), Is.True);
        }
    }
}
