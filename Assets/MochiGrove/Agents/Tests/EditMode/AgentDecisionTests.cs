using System;
using MochiGrove.Agents.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.Agents.Tests.EditMode
{
    public sealed class AgentDecisionTests
    {
        [Test]
        public void NeedsAdvanceByElapsedTimeAndClampIndependently()
        {
            var needs = new AgentNeeds { hunger = .2f, thirst = .9f, fatigue = .45f, fear = .5f };
            var rates = new AgentNeeds { hunger = .1f, thirst = .2f, fatigue = -.3f, fear = -.1f };
            var split = needs;
            needs.Integrate(rates, 2);
            split.Integrate(rates, 1);
            split.Integrate(rates, 1);
            Assert.That(needs.hunger, Is.EqualTo(.4f).Within(1e-6));
            Assert.That(needs.thirst, Is.EqualTo(1));
            Assert.That(needs.fatigue, Is.Zero);
            Assert.That(needs.fear, Is.EqualTo(.3f).Within(1e-6));
            Assert.That(split.hunger, Is.EqualTo(needs.hunger).Within(1e-6));
            Assert.That(split.thirst, Is.EqualTo(needs.thirst));
            Assert.That(split.fatigue, Is.EqualTo(needs.fatigue));
            Assert.That(split.fear, Is.EqualTo(needs.fear).Within(1e-6));
            Assert.Throws<ArgumentOutOfRangeException>(() => needs.Integrate(rates, -1));
            Assert.Throws<InvalidOperationException>(() => needs.Integrate(new AgentNeeds { fear = float.NaN }, 1));
        }

        [Test]
        public void RestUsesAuthoredFatigueRecoveryWhileHungerContinues()
        {
            var archetype = ScriptableObject.CreateInstance<AgentArchetype>();
            try
            {
                JsonUtility.FromJsonOverwrite(
                    "{\"needsPerSecond\":{\"hunger\":0.1,\"fatigue\":0.2},\"restRecoveryPerSecond\":0.3}", archetype);
                var waking = new AgentNeeds { fatigue = .5f };
                var resting = waking;
                waking.Integrate(archetype, false, 1);
                resting.Integrate(archetype, true, 1);
                Assert.That(waking.fatigue, Is.EqualTo(.7f).Within(1e-6));
                Assert.That(resting.fatigue, Is.EqualTo(.2f).Within(1e-6));
                Assert.That(resting.hunger, Is.EqualTo(waking.hunger).Within(1e-6));
            }
            finally { UnityEngine.Object.DestroyImmediate(archetype); }
        }

        [Test]
        public void UtilityUsesStableTiesAndOnlySwitchesBeyondMargin()
        {
            var candidates = new[]
            {
                new AgentUtilityCandidate("track", .75f),
                new AgentUtilityCandidate("rest", .5f),
                new AgentUtilityCandidate("eat", .75f),
                new AgentUtilityCandidate("report", 1, isLegal: false)
            };
            Assert.That(AgentUtility.Select(candidates, null, .25f), Is.EqualTo("eat"));
            Array.Reverse(candidates);
            Assert.That(AgentUtility.Select(candidates, null, .25f), Is.EqualTo("eat"));
            Assert.That(AgentUtility.Select(candidates, "rest", .25f), Is.EqualTo("rest"));
            Assert.That(AgentUtility.Select(candidates, "rest", .125f), Is.EqualTo("eat"));
            Assert.That(AgentUtility.Select(candidates, "report", 1), Is.EqualTo("eat"));
            Assert.That(AgentUtility.Select(Array.Empty<AgentUtilityCandidate>(), "rest", 0), Is.Null);
        }

        [Test]
        public void ActionCommitsOnceAndCanInterruptBeforeCommit()
        {
            var action = new AgentAction();
            int commits = 0;
            Assert.That(action.TryCommit(() => throw new AssertionException("Action has not entered.")), Is.False);
            Assert.That(action.TryEnter("report"), Is.True);
            Assert.That(action.TryEnter("eat"), Is.False);
            Assert.That(action.TryExecute(), Is.True);
            Assert.That(action.TryExecute(), Is.False);
            Assert.That(action.TryInterrupt(), Is.True);
            Assert.That(action.TryCommit(() => throw new AssertionException("Interrupted.")), Is.False);
            Assert.That(action.TryEnter("report"), Is.True);
            Assert.That(action.Execution, Is.EqualTo(2));
            Assert.That(action.TryExecute(), Is.True);
            Assert.That(action.TryCommit(() => false), Is.False);
            Assert.That(action.Phase, Is.EqualTo(AgentActionPhase.Execute));
            Assert.That(action.TryCommit(() =>
            {
                commits++;
                Assert.That(action.TryEnter("eat"), Is.False);
                Assert.That(action.TryCommit(() => throw new AssertionException("Reentrant commit.")), Is.False);
                return true;
            }), Is.True);
            Assert.That(action.TryCommit(() => throw new AssertionException("Already committed.")), Is.False);
            Assert.That(action.TryInterrupt(), Is.False);
            Assert.That(commits, Is.EqualTo(1));
        }

        [Test]
        public void SnapshotKeepsStableIdentitySocketsAndCommittedAction()
        {
            var agent = new AgentRecord(new AgentId("scout-017"), "scout")
            {
                regionId = "north",
                position = new Vector3(5, 2, 7),
                detail = AgentDetail.Far,
                nextScanTick = 17,
                needs = new AgentNeeds { hunger = .42f },
                parts = new[] { new PartCondition { partId = "left-eye", condition = .33f } },
                attachments = new[] { new SocketAttachment { socketId = "back", itemInstanceId = "bag-143" } }
            };
            agent.action.TryEnter("report");
            agent.action.TryExecute();
            agent.action.TryCommit(() => true);

            var restored = JsonUtility.FromJson<AgentRecord>(JsonUtility.ToJson(agent));
            Assert.That(restored.Id, Is.EqualTo(new AgentId("scout-017")));
            Assert.That(restored.Id.Equals(new AgentId("Scout-017")), Is.False);
            Assert.That(restored.ArchetypeId, Is.EqualTo("scout"));
            Assert.That(restored.regionId, Is.EqualTo("north"));
            Assert.That(restored.position, Is.EqualTo(agent.position));
            Assert.That(restored.detail, Is.EqualTo(AgentDetail.Far));
            Assert.That(restored.nextScanTick, Is.EqualTo(17));
            Assert.That(restored.needs.hunger, Is.EqualTo(.42f));
            Assert.That(restored.parts[0].partId, Is.EqualTo("left-eye"));
            Assert.That(restored.parts[0].condition, Is.EqualTo(.33f));
            Assert.That(restored.attachments[0].socketId, Is.EqualTo("back"));
            Assert.That(restored.attachments[0].itemInstanceId, Is.EqualTo("bag-143"));
            Assert.That(restored.action.IntentId, Is.EqualTo("report"));
            Assert.That(restored.action.Execution, Is.EqualTo(1));
            Assert.That(restored.action.Phase, Is.EqualTo(AgentActionPhase.Commit));
            Assert.That(restored.action.TryCommit(() => throw new AssertionException("Restored commit repeated.")), Is.False);
            Assert.Throws<ArgumentException>(() => new AgentId(" "));
            Assert.Throws<ArgumentException>(() => new AgentRecord(default, "scout"));
        }
    }
}
