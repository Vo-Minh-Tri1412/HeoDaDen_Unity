using System.Collections;
using System.IO;
using System.Linq;
using MochiGrove.Agents.Runtime;
using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.Gameplay.Runtime.Input;
using MochiGrove.PlayerFoundation.Contracts;
using MochiGrove.TitanMission.Integration;
using MochiGrove.TitanMission.Runtime;
using NUnit.Framework;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.TestTools;

namespace MochiGrove.TitanMission.Tests.PlayMode
{
    public sealed class SandboxWaveTwoTests
    {
        private SandboxScenarioWorld world;

        [UnitySetUp]
        public IEnumerator Load()
        {
            world = new SandboxScenarioWorld();
            yield return world.Load(manual: true);
        }

        [UnityTearDown]
        public IEnumerator Close() => world.Unload();

        [Test]
        public void PunchSpendsEffortAndOnlyDamagesTheSoldierOnce()
        {
            var target = world.ApproachWitness("guard-route");
            world.PlacePlayer(target.transform.position - target.PostFacing * 1.45f);
            world.Host.Actor.transform.rotation = Quaternion.LookRotation(target.PostFacing, Vector3.up);
            world.Advance(.06);
            Physics.SyncTransforms();
            var actor = world.Host.Actor;
            float health = world.Mission.Fact(target.Identity).health;
            actor.ProcessInput(new GameplayInputFrame(Vector2.zero, Vector2.zero, true, false, false, false,
                false, false, false), 0);
            world.Advance(.13);
            Assert.That(world.Mission.Fact(target.Identity).health, Is.EqualTo(health));
            world.Advance(.55);
            float damage = health - world.Mission.Fact(target.Identity).health;
            Assert.That(damage, Is.GreaterThan(0).And.LessThanOrEqualTo(actor.BaseMeleeDamage + .001f));
            Assert.That(world.Host.PunchStamina, Is.LessThan(100));
        }

        [Test]
        public void AWallBetweenTuxedoAndASoldierStopsThePunch()
        {
            var target = world.ApproachWitness("guard-route");
            world.PlacePlayer(target.transform.position - target.PostFacing * 1.45f);
            var host = world.Host;
            var actor = host.Actor;
            actor.transform.rotation = Quaternion.LookRotation(target.PostFacing, Vector3.up);
            var wall = new GameObject("Wave two contact blocker");
            try
            {
                wall.transform.SetPositionAndRotation(actor.transform.position + target.PostFacing * .8f + Vector3.up,
                    actor.transform.rotation);
                wall.AddComponent<BoxCollider>().size = new Vector3(2, 2, .12f);
                world.Advance(.06);
                Physics.SyncTransforms();
                float health = world.Mission.Fact(target.Identity).health;
                actor.ProcessInput(new GameplayInputFrame(Vector2.zero, Vector2.zero, true, false, false, false,
                    false, false, false), 0);
                world.Advance(.75);
                Assert.That(host.PunchStamina, Is.LessThan(100));
                Assert.That(world.Mission.Fact(target.Identity).health, Is.EqualTo(health));
            }
            finally { Object.DestroyImmediate(wall); }
        }

        [UnityTest]
        public IEnumerator RiderApproachesBeforeTheHorseTakesTheSeatAndUsesASeparateDismountAnchor()
        {
            var host = world.Host;
            world.PlacePlayer(host.Horse.position + host.Horse.right * 2.1f);
            world.Advance(.12);
            Vector3 start = host.Actor.transform.position;
            Assert.That(host.RequestMountOrder(), Is.True);
            Assert.That(host.SandboxSeatPhase, Is.EqualTo(SeatPhase.Approaching));
            Assert.That(host.Actor.transform.position, Is.EqualTo(start));
            world.Advance(.12);
            Assert.That(host.SandboxSeatPhase, Is.Not.EqualTo(SeatPhase.Seated));
            world.Advance(1.8);
            Assert.That(host.Mounted, Is.True, $"Phase {host.SandboxSeatPhase}, rider {host.Actor.transform.position}, horse {host.Horse.position}");
            Assert.That(host.Actor.Motor.Controller.enabled, Is.False);
            yield return world.Reload();
            host = world.Host;
            Assert.That(host.Mounted, Is.True);
            Assert.That(host.Actor.Motor.Controller.enabled, Is.False);
            Assert.That(host.RequestMountOrder(), Is.True);
            Assert.That(host.SandboxSeatPhase, Is.EqualTo(SeatPhase.Dismounting));
            world.Advance(1.1);
            Assert.That(host.Mounted, Is.False);
            Assert.That(host.Actor.Motor.Controller.enabled, Is.True);
            Assert.That(Vector3.Distance(host.Actor.transform.position, host.Horse.position), Is.GreaterThan(.8f));
        }

        [Test]
        public void WindBurstOnlyChargesManaAtRelease()
        {
            var host = world.Host;
            float before = host.Actor.Mana;
            Assert.That(host.RequestBurst("wind"), Is.EqualTo(AbilityFailure.None));
            world.Advance(.05);
            Assert.That(host.Actor.Mana, Is.GreaterThanOrEqualTo(before));
            world.Advance(.15);
            Assert.That(before - host.Actor.Mana, Is.EqualTo(24).Within(.001f));
        }

        [UnityTest]
        public IEnumerator CloakAndItsCooldownSurviveContinueWithoutChargingAgain()
        {
            var host = world.Host;
            Assert.That(host.RequestBurst("darkness"), Is.EqualTo(AbilityFailure.None));
            world.Advance(.3);
            Assert.That(host.BurstConcealsTraveller, Is.True);
            float mana = host.Actor.Mana;
            yield return world.Reload();
            host = world.Host;
            Assert.That(host.BurstConcealsTraveller, Is.True);
            Assert.That(host.Actor.Mana, Is.EqualTo(mana).Within(.01f));
            Assert.That(host.RequestBurst("darkness"), Is.EqualTo(AbilityFailure.Cooldown));
            world.Advance(5.1);
            Assert.That(host.BurstConcealsTraveller, Is.False);
        }

        [UnityTest]
        public IEnumerator ScoutingPacketReachesTheMapOnlyAfterTheOrbReturns()
        {
            var host = world.Host;
            world.Advance(.25);
            Vector3 from = world.Ground(host.TabbyPosition);
            Vector3 goal = world.Ground(from + Vector3.right * 3);
            world.PlacePlayer(from);
            Assert.That(host.SetWaypoint(host.Map.WorldToUv(goal)), Is.EqualTo(PlayerCommandResult.Ok));
            Assert.That(host.RequestTabbyScout(), Is.True);
            Assert.That(host.TabbyPacket, Is.Null);
            world.Advance(1.4);
            yield return null;
            Assert.That(host.TabbyPacket, Is.Not.Null);
            world.Advance(1.5);
            yield return null;
            Assert.That(host.TabbyReceivedTick, Is.GreaterThan(0));
            var receipt = host.State.Observations.Single(item => item.Id == host.TabbyPacket);
            Assert.That(receipt.ReceivedTick, Is.EqualTo(host.TabbyReceivedTick));
            yield return world.Reload();
            Assert.That(world.Host.TabbyReceivedTick, Is.EqualTo(receipt.ReceivedTick));
        }

        [UnityTest]
        public IEnumerator WaterBurstMovesFiniteWaterToTheBankAndRestoresBothAmounts()
        {
            var host = world.Host;
            world.PlacePlayer(host.Field.RiverBank(1));
            world.Advance(.15);
            Vector2 before = host.BurstWaterAtBanks;
            Assert.That(before.x, Is.GreaterThan(0));
            Assert.That(host.RequestBurst("water"), Is.EqualTo(AbilityFailure.None));
            world.Advance(.3);
            Vector2 after = host.BurstWaterAtBanks;
            Assert.That(after.y, Is.GreaterThan(before.y));
            Assert.That(after.x + after.y, Is.EqualTo(before.x + before.y).Within(.0001f));
            yield return world.Reload();
            world.Advance(.06);
            Assert.That(world.Host.BurstWaterAtBanks, Is.EqualTo(after));
        }

        [UnityTest]
        public IEnumerator TabbyLosesAffinityOnceWhenSheReachesAFalseFlare()
        {
            var host = world.Host;
            world.Advance(.15);
            world.PlacePlayer(host.TabbyPosition + Vector3.right * 3);
            Assert.That(host.TabbyAffinity, Is.EqualTo(50));
            Assert.That(host.RequestBurst("light"), Is.EqualTo(AbilityFailure.None));
            world.Advance(.25);
            Assert.That(host.ActiveBurstFlares, Is.EqualTo(1));
            Assert.That(host.TabbyAffinity, Is.EqualTo(50));
            yield return world.Reload();
            host = world.Host;
            Assert.That(host.ActiveBurstFlares, Is.EqualTo(1));
            world.Advance(1.5);
            Assert.That(host.TabbyAffinity, Is.EqualTo(45));
            world.Advance(1.5);
            Assert.That(host.TabbyAffinity, Is.EqualTo(45));
        }

        [UnityTest]
        public IEnumerator LosingTheLastEggStopsTheClockAndArchivesTheCommittedCheckpoint()
        {
            world.PlaceEgg(world.Host.FieldStart + Vector3.right * 2);
            world.Advance(.08);
            Assert.That(world.Host.SaveFromShell(), Is.True);
            var checkpoint = JsonUtility.FromJson<MissionCheckpoint>(File.ReadAllText(world.CheckpointPath));
            var section = JsonUtility.FromJson<AgentMissionCheckpoint>(checkpoint.mission.agentData);
            section.egg.freshness = .0000001;
            checkpoint.mission.expedition.eggFreshness = (float)section.egg.freshness;
            checkpoint.mission.agentData = JsonUtility.ToJson(section);
            File.WriteAllText(world.CheckpointPath, JsonUtility.ToJson(checkpoint, true));
            yield return world.ReloadCheckpoint();
            world.Advance(.2);
            Assert.That(world.Egg.eggOwner, Is.EqualTo(SandboxEggOwner.Lost));
            var end = world.Mission.Data.clock;
            world.Advance(.2);
            Assert.That(world.Mission.Data.clock, Is.EqualTo(end));
            var archive = world.CheckpointPath + ".terminal-" + section.attemptId + "-0";
            Assert.That(File.ReadAllBytes(archive), Is.EqualTo(File.ReadAllBytes(world.CheckpointPath)));
            yield return world.ReloadCheckpoint();
            Assert.That(world.Egg.eggOwner, Is.EqualTo(SandboxEggOwner.Lost));
            world.Advance(1);
            Assert.That(world.Mission.Data.clock, Is.EqualTo(end));
        }

        [UnityTest]
        public IEnumerator RecordWaveTwoSystemCostsOnTheSameTicks()
        {
            var markers = new[] { TitanMissionHost.MeleeMarker, TitanMissionHost.BurstMarker,
                TitanMissionHost.HorseStepMarker, TitanMissionHost.EggMarker, TitanMissionHost.TabbyMarker };
            var names = new[] { "Melee", "Burst", "Mount", "Egg", "Tabby" };
            const ProfilerRecorderOptions options = ProfilerRecorderOptions.StartImmediately |
                ProfilerRecorderOptions.CollectOnlyOnCurrentThread | ProfilerRecorderOptions.SumAllSamplesInFrame;
            var recorders = markers.Select(marker => new ProfilerRecorder(marker, 2, options)).ToArray();
            try
            {
                yield return null;
                world.PlaceEgg(world.Host.FieldStart + Vector3.forward * 2);
                Assert.That(world.Host.RequestBurst("wind"), Is.EqualTo(AbilityFailure.None));
                world.Advance(1.5);
                yield return null;
                for (int i = 0; i < recorders.Length; i++)
                {
                    var recorder = recorders[i];
                    Assert.That(recorder.Valid && recorder.Count > 0, Is.True, names[i]);
                    var sample = recorder.GetSample(recorder.Count - 1);
                    Assert.That(sample.Count, Is.EqualTo(90));
                    Debug.Log(System.FormattableString.Invariant(
                        $"[I2c profile] {names[i]}: {sample.Value / 90_000_000d:F5} ms/tick"));
                }
            }
            finally
            {
                foreach (var recorder in recorders) recorder.Dispose();
            }
        }
    }
}
