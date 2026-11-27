using System.IO;
using MochiGrove.TitanMission.Integration;
using MochiGrove.TitanMission.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MochiGrove.TitanMission.Tests.EditMode
{
    public sealed class SandboxSaveTests
    {
        private MissionTuning legacy;
        private MissionTuning sandbox;

        [SetUp]
        public void SetUp()
        {
            legacy = AssetDatabase.LoadAssetAtPath<MissionTuning>("Assets/MochiGrove/TitanMission/Content/MissionTuning.asset");
            sandbox = Object.Instantiate(legacy);
            sandbox.sandbox = true;
            sandbox.eggSlots = System.Array.Empty<Vector3>();
        }

        [TearDown] public void Cleanup() => Object.DestroyImmediate(sandbox);

        [Test]
        public void SandboxPreservesSpatialBaitAndMemoryAndOldProfilesRejectIt()
        {
            var mission = new MissionSession(sandbox, default, default);
            mission.StartRouteSlice();
            var state = mission.Data.sandbox;
            state.eggOwner = SandboxEggOwner.Ground;
            state.eggPosition = new Vector3(3, 9, 5);
            state.titanHasScent = true;
            state.titanLastScent = state.eggPosition;
            state.titanSearchUntil = 4;
            state.foodPlaced = true;
            state.foodCooked = true;
            state.fireSequence = 1;
            state.fireUntil = 8;
            var saved = mission.Capture();
            var restored = new MissionSession(sandbox, default, default, saved);
            Assert.That(restored.TryEggPosition(out var position), Is.True);
            Assert.That(position, Is.EqualTo(new Vector3(3, 9, 5)));
            Assert.That(restored.Capture().sandbox.fireUntil, Is.EqualTo(8));
            Assert.That(restored.Capture().sandbox.titanSearchUntil, Is.EqualTo(4));
            Assert.That(restored.Capture().sandbox.foodCooked, Is.True);
            Assert.Throws<InvalidDataException>(() => new MissionSession(legacy, default, default, saved));
            Assert.That(new MissionSession(legacy, default, default).Capture().sandbox, Is.Null);
            Assert.That(restored.EatEgg(true), Is.False);
            Assert.That(restored.EatEgg(false), Is.False);
            Assert.That(mission.TryEggPosition(out _), Is.True);
        }

        [Test]
        public void LegacySandboxKeepsSightAndMigratesAnExistingWorldEgg()
        {
            var mission = new MissionSession(sandbox, default, default);
            mission.StartRouteSlice();
            mission.Advance(6);
            var old = mission.Capture();
            old.schemaVersion = MissionSnapshot.PreviousSandboxVersion;
            old.sandbox.eggPlaced = true;
            old.sandbox.eggPosition = Vector3.one;
            old.sandbox.scoutGuardPosition = Vector3.right * 2;
            old.sandbox.scoutGuardAt = 3;
            old.lastObservedAt = 4;
            old.lastObserved = Vector3.one * 2;
            var restored = new MissionSession(sandbox, default, default, old);
            Assert.That(restored.Data.schemaVersion, Is.EqualTo(MissionSnapshot.SandboxVersion));
            Assert.That(restored.Data.sandbox.eggOwner, Is.EqualTo(SandboxEggOwner.Ground));
            Assert.That(restored.Data.sandbox.Last("guard-route").observedAt, Is.EqualTo(3));
            Assert.That(restored.Data.sandbox.Last("the-blue").position, Is.EqualTo(Vector3.one * 2));
        }

        [Test]
        public void SandboxHitStartsPursuitAndDropsCarriedEggAtZeroWithoutQuestEnding()
        {
            var mission = new MissionSession(sandbox, new Vector3(8, 9, 10), default);
            mission.StartRouteSlice();
            mission.Data.sandbox.eggOwner = SandboxEggOwner.TheBlue;
            mission.DamageTitan(5);
            Assert.That(mission.Data.sandbox.titanPursuing, Is.True);
            Assert.That(mission.Data.sandbox.eggOwner, Is.EqualTo(SandboxEggOwner.TheBlue));
            mission.DamageTitan(sandbox.titanHp);
            Assert.That(mission.Data.titanHp, Is.Zero);
            Assert.That(mission.Data.sandbox.titanPursuing, Is.False);
            Assert.That(mission.Data.sandbox.eggOwner, Is.EqualTo(SandboxEggOwner.Ground));
            Assert.That(mission.Data.sandbox.eggPosition, Is.EqualTo(mission.Data.titan));
            Assert.That(mission.Data.stage, Is.EqualTo(MissionStage.Campaign));
            Assert.That(mission.Data.hasSummoning, Is.False);
            Assert.DoesNotThrow(() => new MissionSession(sandbox, default, default, mission.Capture()));
        }

        [Test]
        public void SaveRejectsLegacyFlagsInCurrentSchema()
        {
            var mission = new MissionSession(sandbox, default, default);
            var saved = mission.Capture();
            saved.sandbox.eggPlaced = saved.sandbox.retainedEggState = true;
            Assert.Throws<InvalidDataException>(() => new MissionSession(sandbox, default, default, saved));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ForestCheckpointRollsBackMissionAndFallenTreesTogether(bool damagedVersion)
        {
            string directory = Path.Combine(Path.GetTempPath(), "MochiGrove-forest-" + System.Guid.NewGuid().ToString("N"));
            string primary = Path.Combine(directory, "mission.json");
            var fall = new ForestPilotFall { id = ForestPilotTree.PilotStableId, yaw = 30, tilt = 90 };
            try
            {
                using (var store = new MissionStore(directory, forestPilot: true))
                {
                    var mission = new MissionSession(sandbox, default, default);
                    store.Save(mission, System.Array.Empty<ForestPilotFall>());
                    mission.CollectSchedules();
                    using (var blocked = File.Open(primary + ".tmp", FileMode.Create, FileAccess.Write, FileShare.None))
                        Assert.Throws<IOException>(() => store.Save(mission, new[] { fall }));
                    Assert.That(store.Load(sandbox, default, default).Capture().knowsSchedules, Is.False);
                    Assert.That(store.ForestFalls, Is.Empty);
                    store.Save(mission, new[] { fall });
                    Assert.That(store.Load(sandbox, default, default).Capture().knowsSchedules, Is.True);
                    Assert.That(store.ForestFalls[0].yaw, Is.EqualTo(30));
                }
                var corrupt = JsonUtility.FromJson<ForestPilotSave>(File.ReadAllText(primary));
                if (damagedVersion) corrupt.version = 0;
                else corrupt.fallen[0].tilt = 20;
                File.WriteAllText(primary, JsonUtility.ToJson(corrupt));
                using var reopened = new MissionStore(directory, forestPilot: true);
                Assert.That(reopened.Load(sandbox, default, default).Capture().knowsSchedules, Is.False);
                Assert.That(reopened.ForestFalls, Is.Empty);
            }
            finally { if (Directory.Exists(directory)) Directory.Delete(directory, true); }
        }

        [Test]
        public void ForestCheckpointMigratesLegacyMissionWithRecoveredForestSidecar()
        {
            string directory = Path.Combine(Path.GetTempPath(), "MochiGrove-forest-legacy-" + System.Guid.NewGuid().ToString("N"));
            string legacy = Path.Combine(directory, "forest.json");
            try
            {
                using (var oldSlot = new MissionStore(directory))
                    oldSlot.Save(new MissionSession(sandbox, default, default));
                File.WriteAllText(legacy, "{ invalid JSON");
                File.WriteAllText(legacy + ".bak", "{\"version\":1,\"fallen\":[{\"id\":\"v004/04_06/B-small-01\",\"yaw\":30,\"tilt\":90}]}");
                using (var store = new MissionStore(directory, forestPilot: true))
                {
                    var loaded = store.Load(sandbox, default, default);
                    Assert.That(store.ForestFalls[0].id, Is.EqualTo(ForestPilotTree.PilotStableId));
                    store.Save(loaded, store.ForestFalls);
                }
                File.WriteAllText(legacy + ".bak", "{ invalid JSON");
                using var reopened = new MissionStore(directory, forestPilot: true);
                reopened.Load(sandbox, default, default);
                Assert.That(reopened.ForestFalls[0].tilt, Is.EqualTo(90));
            }
            finally { if (Directory.Exists(directory)) Directory.Delete(directory, true); }
        }
    }
}
