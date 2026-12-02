using System;
using MochiGrove.Agents.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.Agents.Tests.EditMode
{
    public sealed class AgentBodyPlanTests
    {
        [Test]
        public void SparsePlanResolvesAuthoredPartAndFallsBackForUnknownContact()
        {
            var plan = CreatePlan("torso", "eye");
            try
            {
                Assert.DoesNotThrow(plan.Validate);
                Assert.That(plan.TryResolvePart("eye", out var eye), Is.True);
                Assert.That(eye.Tags, Is.EqualTo(BodyPartTags.Sight));
                Assert.That(plan.TryResolvePart("unknown-collider", out var fallback), Is.True);
                Assert.That(fallback.Id, Is.EqualTo("torso"));
                Assert.That(plan.Sockets[0].PartId, Is.EqualTo("eye"));
            }
            finally { UnityEngine.Object.DestroyImmediate(plan); }
        }

        [TestCase("eye", "eye")]
        [TestCase("spine", "eye")]
        [TestCase("torso", "ear")]
        public void InvalidAncestryOrSocketFailsValidation(string eyeParent, string socketParent)
        {
            var plan = CreatePlan(eyeParent, socketParent);
            try { Assert.Throws<InvalidOperationException>(plan.Validate); }
            finally { UnityEngine.Object.DestroyImmediate(plan); }
        }

        private static AgentBodyPlan CreatePlan(string eyeParent, string socketParent)
        {
            var plan = ScriptableObject.CreateInstance<AgentBodyPlan>();
            JsonUtility.FromJsonOverwrite(
                "{\"wholeBodyPartId\":\"torso\",\"parts\":[{\"id\":\"torso\",\"hitMultiplier\":1},"
                + $"{{\"id\":\"eye\",\"parentId\":\"{eyeParent}\",\"tags\":8,\"hitMultiplier\":2}}],"
                + $"\"sockets\":[{{\"id\":\"visor\",\"partId\":\"{socketParent}\",\"compatibleItemTags\":[\"gear.visor\"]}}]}}", plan);
            return plan;
        }
    }
}
