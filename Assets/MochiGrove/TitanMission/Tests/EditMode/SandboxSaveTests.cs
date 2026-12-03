using System.IO;
using MochiGrove.Environment.Integration;
using MochiGrove.Gameplay.Runtime.WorldObjects;
using MochiGrove.TitanMission.Integration;
using MochiGrove.TitanMission.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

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
        public void CandidateWithIncompatibleWorldCapabilityFallsBackBeforeBinding()
        {
            string directory = Path.Combine(Application.temporaryCachePath, System.Guid.NewGuid().ToString("N"));
            var root = new GameObject("Checkpoint world");
            try
            {
                var cells = root.AddComponent<ReactiveWorldObjects>();
                var anchored = new GameObject("Anchored object");
                anchored.transform.SetParent(root.transform);
                var identity = new SerializedObject(anchored.AddComponent<WorldObjectIdentity>());
                string id = System.Guid.NewGuid().ToString("N");
                identity.FindProperty("instanceGuid").stringValue = id;
                identity.ApplyModifiedPropertiesWithoutUndo();
                var world = new SerializedObject(cells);
                var cellList = world.FindProperty("cells");
                cellList.arraySize = 1;
                cellList.GetArrayElementAtIndex(0).FindPropertyRelative("contents").objectReferenceValue = anchored.transform;
                world.ApplyModifiedPropertiesWithoutUndo();

                using var store = new MissionStore(directory, includesWorldObjects: true);
                var session = new MissionSession(sandbox, default, default);
                var noChanges = System.Array.Empty<WorldObjectChange>();
                store.Save(session, noChanges);
                store.Save(session, new[] { new WorldObjectChange { id = id, toppled = true, fallRotation = Quaternion.identity } });
                MissionSession recovered = store.Load(sandbox, default, default, (_, changes) => cells.ValidateCheckpoint(changes));

                Assert.That(recovered, Is.Not.Null);
                Assert.That(store.WorldObjects, Is.Empty);
                Assert.That(anchored.activeSelf, Is.True);
                Assert.Throws<InvalidDataException>(() => store.Save(recovered,
                    new[] { new WorldObjectChange { id = id, spent = true } }, (_, changes) => cells.ValidateCheckpoint(changes)));
                Assert.That(store.Load(sandbox, default, default, (_, changes) => cells.ValidateCheckpoint(changes)), Is.Not.Null);
            }
            finally
            {
                Object.DestroyImmediate(root);
                if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
            }
        }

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
            var meal = PlacedFoodState.At(Vector3.one);
            meal.cooked = true;
            state.portions.Add(meal);
            state.fireSequence = 1;
            state.fireUntil = 8;
            var saved = mission.Capture();
            var restored = new MissionSession(sandbox, default, default, saved);
            Assert.That(restored.TryEggPosition(out var position), Is.True);
            Assert.That(position, Is.EqualTo(new Vector3(3, 9, 5)));
            Assert.That(restored.Capture().sandbox.fireUntil, Is.EqualTo(8));
            Assert.That(restored.Capture().sandbox.titanSearchUntil, Is.EqualTo(4));
            Assert.That(restored.Capture().sandbox.portions[0].cooked, Is.True);
            Assert.Throws<InvalidDataException>(() => new MissionSession(legacy, default, default, saved));
            Assert.That(new MissionSession(legacy, default, default).Capture().sandbox, Is.Null);
            Assert.That(mission.TryEggPosition(out _), Is.True);
        }

        [Test]
        public void LegacySandboxKeepsSightAndMigratesAnExistingWorldEgg()
        {
            var mission = new MissionSession(sandbox, default, default);
            mission.StartRouteSlice();
            mission.Advance(6);
            var old = mission.Capture();
            old.schemaVersion = MissionSnapshot.LegacyEggVersion;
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

        [Test]
        public void ReactiveWorldRollsBackMissionAndObjectChangesTogether()
        {
            string directory = Path.Combine(Path.GetTempPath(), "HeoDaDen-unified-" + System.Guid.NewGuid().ToString("N"));
            try
            {
                var session = new MissionSession(sandbox, default, default);
                session.StartRouteSlice();
                string id = System.Guid.NewGuid().ToString("N");
                var down = Quaternion.Euler(86, 0, 0);
                using var store = new MissionStore(directory, includesWorldObjects: true);
                session.Advance(1);
                store.Save(session, new[] { new WorldObjectChange { id = id, toppled = true, fallRotation = down, burnSecondsRemaining = 2 } });
                session.Advance(4);
                store.Save(session, new[] { new WorldObjectChange { id = id, toppled = true, fallRotation = down, spent = true } });
                Assert.That(store.Load(sandbox, default, default).Data.clock, Is.EqualTo(5));
                Assert.That(store.WorldObjects[0].spent, Is.True);
                File.WriteAllText(Path.Combine(directory, "mission.json"), "{\"version\":1,\"mission\":null}");
                Assert.That(store.Load(sandbox, default, default).Data.clock, Is.EqualTo(1));
                Assert.That(store.WorldObjects[0].id, Is.EqualTo(id));
                Assert.That(store.WorldObjects[0].burnSecondsRemaining, Is.EqualTo(2));
                Assert.That(Quaternion.Angle(store.WorldObjects[0].fallRotation, down), Is.LessThan(.01f));
            }
            finally
            {
                if (Directory.Exists(directory))
                {
                    foreach (string file in new[] { "mission.json", "mission.json.bak", "mission.json.lock", "mission.json.tmp" })
                        File.Delete(Path.Combine(directory, file));
                    Directory.Delete(directory);
                }
            }
        }

        [TestCase(3)]
        [TestCase(4)]
        public void FirstV5WriteKeepsLegacyBytesAcrossFurtherAutosaves(int version)
        {
            string directory = Path.Combine(Path.GetTempPath(), "HeoDaDen-food-" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                var old = new MissionSession(sandbox, default, default).Capture();
                old.schemaVersion = version;
                old.sandbox.foodPlaced = true;
                old.sandbox.foodPosition = Vector3.right;
                old.sandbox.foodHeatSeconds = 1.5f;
                string primary = Path.Combine(directory, "mission.json");
                File.WriteAllText(primary, JsonUtility.ToJson(old));
                byte[] original = File.ReadAllBytes(primary);
                using var store = new MochiGrove.TitanMission.Integration.MissionStore(directory);
                var restored = store.Load(sandbox, default, default);
                var meal = restored.Data.sandbox.portions[0];
                Assert.That(meal.position, Is.EqualTo(Vector3.right));
                Assert.That(meal.heatSeconds, Is.EqualTo(1.5f));
                Assert.That(meal.hasThermalSample, Is.False);
                meal.hasThermalSample = true;
                meal.celsius = 57.5;
                store.Save(restored);
                store.Save(restored);
                var persisted = store.Load(sandbox, default, default).Data.sandbox.portions[0];
                Assert.That(persisted.instanceId, Is.EqualTo(meal.instanceId));
                Assert.That(persisted.celsius, Is.EqualTo(57.5));
                var backups = Directory.GetFiles(directory, "mission.json.pre-v5-*");
                Assert.That(backups, Has.Length.EqualTo(1));
                Assert.That(File.ReadAllBytes(backups[0]), Is.EqualTo(original));
            }
            finally { Directory.Delete(directory, true); }
        }

        [Test]
        public void FlowStartsFreshFromV5AndArchivesThePreviousCheckpoint()
        {
            var liveTuning = AssetDatabase.LoadAssetAtPath<MissionTuning>(
                "Assets/MochiGrove/TitanMission/Content/Sandbox/Tuning.asset");
            string directory = Path.Combine(Path.GetTempPath(), "HeoDaDen-flow-save-" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                var old = new MissionSession(sandbox, default, default).Capture();
                old.schemaVersion = MissionSnapshot.ThermalSandboxVersion;
                var checkpoint = new MissionCheckpoint
                {
                    version = MissionCheckpoint.CurrentVersion,
                    mission = old,
                    worldObjects = System.Array.Empty<WorldObjectChange>()
                };
                string primary = Path.Combine(directory, "mission.json");
                string oldJson = JsonUtility.ToJson(checkpoint);
                File.WriteAllText(primary, oldJson);
                using var store = new MissionStore(directory, includesWorldObjects: true);
                LogAssert.Expect(LogType.Warning, "[Titan save] Sandbox v5 predates the authored mission flow. Starting a fresh mission.");
                var fresh = store.Load(liveTuning, liveTuning.sandboxNest, liveTuning.sandboxNest);
                fresh.StartRouteSlice();
                Assert.That(fresh.Data.stage, Is.EqualTo(MissionStage.Campaign));
                Assert.That(fresh.Data.sandbox.eggOwner, Is.EqualTo(SandboxEggOwner.Nest));
                Assert.That(fresh.Data.schemaVersion, Is.EqualTo(MissionSnapshot.SandboxVersion));
                store.Save(fresh, System.Array.Empty<WorldObjectChange>());
                var restored = store.Load(liveTuning, liveTuning.sandboxNest, liveTuning.sandboxNest);
                Assert.That(restored.Data.stage, Is.EqualTo(MissionStage.Campaign));
                Assert.That(File.ReadAllText(Directory.GetFiles(directory, "mission.json.pre-v6-*")[0]), Is.EqualTo(oldJson));
            }
            finally { Directory.Delete(directory, true); }
        }

        [Test]
        public void FlowV6CheckpointKeepsWitnessHistoryAndArchivesOriginalBeforeV7Save()
        {
            var liveTuning = AssetDatabase.LoadAssetAtPath<MissionTuning>(
                "Assets/MochiGrove/TitanMission/Content/Sandbox/Tuning.asset");
            string directory = Path.Combine(Path.GetTempPath(), "HeoDaDen-flow-v7-" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                var mission = new MissionSession(liveTuning, liveTuning.sandboxNest, liveTuning.Layout.OpeningCamp);
                mission.StartRouteSlice();
                mission.Advance(36);
                Assert.That(mission.Witness("guard-route"), Is.True);
                var old = mission.Capture();
                old.schemaVersion = MissionSnapshot.FlowSandboxVersion;
                string original = JsonUtility.ToJson(new MissionCheckpoint
                {
                    version = MissionCheckpoint.CurrentVersion,
                    mission = old,
                    worldObjects = System.Array.Empty<WorldObjectChange>()
                });
                File.WriteAllText(Path.Combine(directory, "mission.json"), original);

                using var store = new MissionStore(directory, includesWorldObjects: true);
                var upgraded = store.Load(liveTuning, default, default);
                Assert.That(upgraded.Data.clock, Is.EqualTo(36));
                Assert.That(upgraded.Fact("guard-route").seenAt, Is.EqualTo(36));
                Assert.That(upgraded.Fact("guard-route").hasConfirmedPosition, Is.False);
                Assert.That(upgraded.Data.schemaVersion, Is.EqualTo(MissionSnapshot.SandboxVersion));
                store.Save(upgraded, System.Array.Empty<WorldObjectChange>());
                Assert.That(File.ReadAllText(Directory.GetFiles(directory, "mission.json.pre-v7-*")[0]), Is.EqualTo(original));
            }
            finally { Directory.Delete(directory, true); }
        }

        [Test]
        public void RefusesDuplicateInstanceIdsInV5()
        {
            var saved = new MissionSession(sandbox, default, default).Capture();
            var portion = PlacedFoodState.At(Vector3.zero);
            saved.sandbox.portions.Add(portion);
            saved.sandbox.portions.Add(portion);
            Assert.Throws<InvalidDataException>(() => new MissionSession(sandbox, default, default, saved));
        }

        [Test]
        public void VersionSevenArchiveRetainsTheExactSourceBytesAfterUpgrade()
        {
            string directory = Path.Combine(Path.GetTempPath(), "HeoDaDen-v7-" + System.Guid.NewGuid().ToString("N"));
            using var store = new MissionStore(directory);
            try
            {
                var checkpoint = new MissionSession(sandbox, default, default).Capture();
                checkpoint.schemaVersion = MissionSnapshot.AgentSandboxVersion;
                checkpoint.agentData = "{\"encounters\":[],\"trades\":[]}";
                string original = JsonUtility.ToJson(checkpoint, true) + "\n";
                string primary = Path.Combine(directory, "mission.json");
                File.WriteAllText(primary, original);
                var upgraded = store.Load(sandbox, default, default);
                Assert.That(upgraded.Data.schemaVersion, Is.EqualTo(MissionSnapshot.SandboxVersion));
                Assert.That(File.ReadAllText(primary), Is.EqualTo(original));
                store.Save(upgraded);
                Assert.That(File.ReadAllText(Directory.GetFiles(directory, "mission.json.pre-v8-*")[0]), Is.EqualTo(original));
            }
            finally
            {
                store.Dispose();
                Directory.Delete(directory, true);
            }
        }

        [Test]
        public void InvalidInnerVersionRecoversAndBothInvalidCandidatesLeaveFilesIntact()
        {
            string directory = Path.Combine(Path.GetTempPath(), "HeoDaDen-invalid-checkpoint-" + System.Guid.NewGuid().ToString("N"));
            try
            {
                using var store = new MissionStore(directory, includesWorldObjects: true);
                string primary = Path.Combine(directory, "mission.json");
                string backup = primary + ".bak";
                var session = new MissionSession(sandbox, default, default);
                session.Advance(1);
                store.Save(session, System.Array.Empty<WorldObjectChange>());
                File.Copy(primary, backup);
                byte[] valid = File.ReadAllBytes(backup);
                var invalid = new MissionCheckpoint
                {
                    version = MissionCheckpoint.CurrentVersion,
                    mission = session.Capture(),
                    worldObjects = System.Array.Empty<WorldObjectChange>()
                };
                invalid.mission.schemaVersion = 0;
                File.WriteAllText(primary, JsonUtility.ToJson(invalid));
                byte[] rejected = File.ReadAllBytes(primary);

                Assert.That(store.Load(sandbox, default, default, requireCheckpoint: true).Data.clock, Is.EqualTo(1));
                Assert.That(File.ReadAllBytes(primary), Is.EqualTo(rejected));
                Assert.That(File.ReadAllBytes(backup), Is.EqualTo(valid));

                File.WriteAllText(backup, "{}");
                byte[] rejectedBackup = File.ReadAllBytes(backup);
                Assert.Throws<InvalidDataException>(() => store.Load(sandbox, default, default, requireCheckpoint: true));
                Assert.That(File.ReadAllBytes(primary), Is.EqualTo(rejected));
                Assert.That(File.ReadAllBytes(backup), Is.EqualTo(rejectedBackup));
            }
            finally { Directory.Delete(directory, true); }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void NewerPrimaryRemainsSelectedForCompatibilityErrorEvenWithValidBackup(bool newerAgentData)
        {
            string directory = Path.Combine(Path.GetTempPath(), "HeoDaDen-future-" + System.Guid.NewGuid().ToString("N"));
            try
            {
                using var store = new MissionStore(directory, includesWorldObjects: true);
                string primary = Path.Combine(directory, "mission.json");
                var mission = new MissionSession(sandbox, default, default);
                store.Save(mission, System.Array.Empty<WorldObjectChange>());
                File.Copy(primary, primary + ".bak");
                var newer = new MissionCheckpoint
                {
                    version = MissionCheckpoint.CurrentVersion,
                    mission = mission.Capture(),
                    worldObjects = System.Array.Empty<WorldObjectChange>()
                };
                if (newerAgentData)
                    newer.mission.agentData = "{\"version\":" + (AgentMissionCheckpoint.CurrentVersion + 1) + "}";
                else
                    newer.mission.schemaVersion = MissionSnapshot.SandboxVersion + 1;
                File.WriteAllText(primary, JsonUtility.ToJson(newer));
                byte[] original = File.ReadAllBytes(primary);
                byte[] backup = File.ReadAllBytes(primary + ".bak");
                Assert.Throws<System.NotSupportedException>(() => store.Load(sandbox, default, default));
                Assert.That(File.ReadAllBytes(primary), Is.EqualTo(original));
                Assert.That(File.ReadAllBytes(primary + ".bak"), Is.EqualTo(backup));
            }
            finally { Directory.Delete(directory, true); }
        }
    }
}
