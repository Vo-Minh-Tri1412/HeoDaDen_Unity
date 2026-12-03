using System.Collections;
using System.IO;
using System.Linq;
using MochiGrove.Agents.Runtime;
using MochiGrove.Gameplay.Runtime.Timing;
using MochiGrove.TitanMission.Integration;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace MochiGrove.TitanMission.Tests.PlayMode
{
    public sealed class SandboxPhysicalReloadTests
    {
        private readonly SandboxScenarioWorld world = new();
        private const string Guard = "guard-route";

        [UnityTearDown]
        public IEnumerator Unload() => world.Unload();

        [UnityTest]
        public IEnumerator HeldContactIsInterruptedOnLoadAndCommittedUnconsciousnessWakesOnce()
        {
            yield return world.Load(manual: true);
            var target = StartGrapple();
            world.Advance(1.55);
            long wakeAt = target.Physical.wakeAt;
            Assert.That(wakeAt, Is.GreaterThan(world.Host.AgentTick));
            yield return world.Reload();

            Assert.That(world.Witness(Guard).Physical.wakeAt, Is.EqualTo(wakeAt));
            Assert.That(world.Host.SaveFromShell(), Is.True);
            var checkpoint = ReadAgentCheckpoint();
            Assert.That(checkpoint.heldPhysicalExecution, Is.Zero);
            var execution = checkpoint.physicalActions.executions.Single(row => row.verbId == "chokehold");
            Assert.That(execution.nextStage, Is.EqualTo(1));
            Assert.That(execution.phase, Is.EqualTo(AgentActionPhase.Interrupt));
            world.Advance((wakeAt - world.Host.AgentTick - 1) * SimulationClock.StepSeconds);
            Assert.That(world.Witness(Guard).Physical.wakeAt, Is.EqualTo(wakeAt));
            world.Advance(2 * SimulationClock.StepSeconds);
            Assert.That(world.Witness(Guard).Physical.wakeAt, Is.EqualTo(-1));
            Assert.That(world.Mission.Fact(Guard).diedAt, Is.LessThan(0));
            Assert.That(world.Host.SaveFromShell(), Is.True);
            Assert.That(ReadAgentCheckpoint().physicalActions.wakes, Is.Empty);
        }

        [UnityTest]
        public IEnumerator UncommittedHeldContactReloadsWithoutKnockingOutTheTarget()
        {
            yield return world.Load(manual: true);
            StartGrapple();
            world.Advance(.5);
            yield return world.Reload();
            world.Advance(2);
            Assert.That(world.Witness(Guard).Physical.wakeAt, Is.EqualTo(-1));
            Assert.That(world.Mission.Fact(Guard).diedAt, Is.LessThan(0));
            Assert.That(world.Host.SaveFromShell(), Is.True);
            var execution = ReadAgentCheckpoint().physicalActions.executions.Single(row => row.verbId == "chokehold");
            Assert.That(execution.nextStage, Is.Zero);
            Assert.That(execution.phase, Is.EqualTo(AgentActionPhase.Interrupt));
        }

        [UnityTest]
        public IEnumerator CarriedWitnessKeepsCustodyAndDeathTransfersItToTheSameBody()
        {
            yield return world.Load(manual: true);
            var target = StartGrapple();
            world.Advance(1.55);
            world.Host.ReleaseSandboxVerb();
            Assert.That(world.Host.TryStartSandboxVerb("carry", target), Is.True);
            world.Advance(.05);
            Assert.That(world.Host.CarriesAgent, Is.True);
            yield return world.Reload();

            target = world.Witness(Guard);
            Assert.That(world.Host.CarriesAgent, Is.True);
            Assert.That(target.Physical.carrier, Is.EqualTo(TitanMissionHost.PlayerAgentId.Value));
            Assert.That(world.Mission.Kill(Guard, target.transform.position), Is.True);
            world.Advance(.05);
            Assert.That(string.IsNullOrEmpty(target.Physical.carrier), Is.True);
            var before = CarriedBody();
            yield return world.Reload();

            target = world.Witness(Guard);
            var after = CarriedBody();
            Assert.That(after.BodyId, Is.EqualTo(before.BodyId));
            Assert.That(after.LootContainerId, Is.EqualTo(before.LootContainerId));
            Assert.That(after.Revision, Is.EqualTo(before.Revision));
            Assert.That(Vector3.Distance(target.transform.position, after.Location.Position), Is.LessThan(.01f));
            Assert.That(world.Host.TryStartSandboxVerb("put-down", target), Is.True);
            world.Advance(.05);
            Assert.That(world.Host.CarriesAgent, Is.False);
            Assert.That(world.Host.AgentInformation.Bodies.TryGetBody(after.BodyId, out var dropped), Is.True);
            Assert.That(dropped.Disposition, Is.EqualTo(BodyDisposition.AtRest));
            Assert.That(dropped.Revision, Is.GreaterThan(after.Revision));
        }

        [UnityTest]
        public IEnumerator TwoLivingCarryTargetsInPrimaryRecoverTheSingleTargetFromBackup()
        {
            yield return world.Load(manual: true);
            var target = StartGrapple();
            world.Advance(1.55);
            world.Host.ReleaseSandboxVerb();
            Assert.That(world.Host.TryStartSandboxVerb("carry", target), Is.True);
            world.Advance(.05);
            Assert.That(world.Host.SaveFromShell(), Is.True);
            File.Copy(world.CheckpointPath, world.CheckpointPath + ".bak", overwrite: true);
            var primary = JsonUtility.FromJson<MissionCheckpoint>(File.ReadAllText(world.CheckpointPath));
            var agents = AgentMissionCheckpoint.Read(primary.mission.agentData, world.Host.AgentTick);
            var second = agents.physicalActors.Single(row => row.id == "guard-companion");
            second.carrier = TitanMissionHost.PlayerAgentId.Value;
            primary.mission.agentData = JsonUtility.ToJson(agents);
            File.WriteAllText(world.CheckpointPath, JsonUtility.ToJson(primary));

            yield return world.ReloadCheckpoint();

            Assert.That(world.Host.CarriesAgent, Is.True);
            Assert.That(world.Witness(Guard).Physical.carrier, Is.EqualTo(TitanMissionHost.PlayerAgentId.Value));
            Assert.That(world.Witness(second.id).Physical.carrier, Is.Null.Or.Empty);
        }

        private MissionWitnessView StartGrapple()
        {
            var target = world.ApproachWitness(Guard);
            Assert.That(world.Host.TryStartSandboxVerb("sneak", null), Is.True);
            world.PlacePlayer(target.transform.position - target.PostFacing.normalized * 1.8f);
            world.Advance(.5);
            Assert.That(world.Host.TryStartSandboxVerb("chokehold", target), Is.True);
            return target;
        }

        private BodyEvidence CarriedBody()
        {
            Assert.That(world.Host.AgentInformation.Bodies.TryGetBody(SandboxInformation.BodyId(Guard), out var body), Is.True);
            Assert.That(body.Disposition, Is.EqualTo(BodyDisposition.Carried));
            Assert.That(body.Carrier, Is.EqualTo(TitanMissionHost.PlayerAgentId));
            return body;
        }

        private AgentMissionCheckpoint ReadAgentCheckpoint()
        {
            var saved = JsonUtility.FromJson<MissionCheckpoint>(File.ReadAllText(world.CheckpointPath));
            return AgentMissionCheckpoint.Read(saved.mission.agentData, world.Host.AgentTick);
        }
    }
}
