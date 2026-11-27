using System.IO;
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
    }
}
