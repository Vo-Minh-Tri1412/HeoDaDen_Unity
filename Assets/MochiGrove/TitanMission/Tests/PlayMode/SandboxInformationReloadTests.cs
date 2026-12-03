using System;
using System.Collections;
using System.IO;
using System.Reflection;
using System.Text;
using MochiGrove.Agents.Runtime;
using MochiGrove.Gameplay.Runtime.Timing;
using MochiGrove.TitanMission.Integration;
using MochiGrove.TitanMission.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace MochiGrove.TitanMission.Tests.PlayMode
{
    public sealed class SandboxInformationReloadTests
    {
        private readonly SandboxScenarioWorld world = new();
        private SearchPolicy policy;
        private ReportChannel handoff;
        private const string Guard = "guard-route";
        private const string Delivery = "sighting:guard-route:handoff";
        private const int HandoffTicks = 8;
        private const int DeployTicks = 12;

        [UnityTearDown]
        public IEnumerator Unload()
        {
            yield return world.Unload();
            if (policy) Object.Destroy(policy);
            if (handoff) Object.Destroy(handoff);
        }

        [UnityTest]
        public IEnumerator PendingSightingKeepsReceiptAndDeploymentTicksThroughThreeReloads()
        {
            world.ConfigureHost = BindDelayedReports;
            yield return world.Load(manual: true);
            var point = QueueSighting();
            long started = world.Host.AgentTick;
            StepInformation(HandoffTicks - 2);
            yield return world.Reload();

            StepInformation(1);
            Assert.That(world.Host.AgentInformation.Capture().acceptedReceipts, Is.Empty);
            StepInformation(1);
            var accepted = world.Host.AgentInformation.Capture().acceptedReceipts;
            Assert.That(accepted, Has.Length.EqualTo(1));
            Assert.That(accepted[0].delivery.id, Is.EqualTo(Delivery));
            Assert.That(accepted[0].received, Is.EqualTo(started + HandoffTicks));
            Assert.That(world.Mission.SearchActive, Is.False);
            yield return world.Reload();

            var beforeDeploy = world.Host.AgentInformation.Capture();
            Assert.That(beforeDeploy.acceptedReceipts, Has.Length.EqualTo(1));
            Assert.That(beforeDeploy.orders, Has.Length.EqualTo(1));
            Assert.That(beforeDeploy.orders[0].position, Is.EqualTo(point));
            Assert.That(beforeDeploy.orders[0].deployed, Is.EqualTo(started + HandoffTicks + DeployTicks));
            StepInformation(DeployTicks - 1);
            Assert.That(world.Mission.SearchActive, Is.False);
            StepInformation(1);
            Assert.That(world.Mission.Data.searchSource, Is.EqualTo(Guard));
            double deployed = world.Mission.Data.searchAt;
            yield return world.Reload();

            StepInformation(1);
            Assert.That(world.Mission.Data.searchAt, Is.EqualTo(deployed));
            Assert.That(world.Host.AgentInformation.Capture().acceptedReceipts, Has.Length.EqualTo(1));
            Assert.That(world.Host.AgentInformation.Capture().searchEvents, Is.Empty);
        }

        [UnityTest]
        public IEnumerator LosingTheCourierAfterReloadCancelsThePendingReport()
        {
            world.ConfigureHost = BindDelayedReports;
            yield return world.Load(manual: true);
            string courier = "guard-companion";
            long tick = world.Host.AgentTick;
            var info = world.Host.AgentInformation;
            var other = world.Witness(courier);
            other.transform.position = other.Route.post;
            info.QueueCheckIn(new RoutineCheckIn("courier-test", new AgentId(courier), SandboxInformation.Unit,
                SandboxInformation.CommandSite, "patrol", "report", info.Point(other.Route.post), tick + 25, -1));
            yield return world.Reload();
            Assert.That(world.Mission.Kill(courier, world.Witness(courier).transform.position), Is.True);
            world.Host.AgentInformation.ScanDeaths();
            StepInformation(HandoffTicks + 1);
            var saved = world.Host.AgentInformation.Capture();
            Assert.That(Array.Exists(saved.inTransit, row => row.delivery.sender == courier), Is.False);
            Assert.That(Array.Exists(saved.delivered, row => row.delivery.sender == courier), Is.False);
            Assert.That(Array.Exists(saved.usedDeliveryIds, id => id == "courier-test:handoff"), Is.True);
        }

        [UnityTest]
        public IEnumerator IncompatibleRoutineRecoversBackupAndArchivesPrimaryOnNextSave()
        {
            yield return world.Load(manual: true);
            Assert.That(world.Host.SaveFromShell(), Is.True);
            byte[] original = File.ReadAllBytes(world.CheckpointPath);
            var outer = JsonUtility.FromJson<MissionCheckpoint>(File.ReadAllText(world.CheckpointPath));
            var agents = AgentMissionCheckpoint.Read(outer.mission.agentData, world.Host.AgentTick);
            agents.routines.progress[0].routine = "missing-routine";
            outer.mission.agentData = JsonUtility.ToJson(agents);
            File.WriteAllBytes(world.CheckpointPath + ".bak", original);
            File.WriteAllText(world.CheckpointPath, JsonUtility.ToJson(outer) + "\r\n", new UTF8Encoding(true));
            byte[] incompatible = File.ReadAllBytes(world.CheckpointPath);
            yield return world.ReloadCheckpoint();

            Assert.That(File.ReadAllBytes(world.CheckpointPath), Is.EqualTo(incompatible));
            Assert.That(world.Host.SaveFromShell(), Is.True);
            var archives = Directory.GetFiles(Path.GetDirectoryName(world.CheckpointPath), "mission.json.corrupt-*");
            Assert.That(archives, Has.Length.EqualTo(1));
            Assert.That(File.ReadAllBytes(archives[0]), Is.EqualTo(incompatible));
            Assert.That(File.ReadAllBytes(world.CheckpointPath + ".bak"), Is.EqualTo(original));
            yield return world.ReloadCheckpoint();
        }

        private Vector3 QueueSighting()
        {
            var witness = world.Witness(Guard);
            witness.transform.position = witness.Route.home;
            var info = world.Host.AgentInformation;
            info.ObserveTitan(Guard);
            Assert.That(info.DeliverAtHome(Guard, titan: true), Is.True);
            info.Step();
            Assert.That(info.Capture().inTransit, Has.Length.EqualTo(1));
            return world.Mission.Data.titan;
        }

        private void StepInformation(int ticks)
        {
            world.Mission.Advance(ticks * SimulationClock.StepSeconds);
            world.Host.AgentInformation.Step();
        }

        private void BindDelayedReports(TitanMissionHost host)
        {
            var searchField = Field(typeof(TitanMissionHost), "searchPolicy");
            var handoffField = Field(typeof(TitanMissionHost), "reportHandoff");
            if (!policy)
            {
                policy = Object.Instantiate((SearchPolicy)searchField.GetValue(host));
                Field(typeof(SearchPolicy), "deploymentDelayTicks").SetValue(policy, DeployTicks);
                handoff = Object.Instantiate((ReportChannel)handoffField.GetValue(host));
                Field(typeof(ReportChannel), "delayTicks").SetValue(handoff, HandoffTicks);
            }
            searchField.SetValue(host, policy);
            handoffField.SetValue(host, handoff);
        }

        private static FieldInfo Field(Type type, string name) => type.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
    }
}
