using System;
using System.Collections.Generic;
using System.Reflection;
using MochiGrove.Environment.Integration;
using MochiGrove.Environment.Runtime;
using MochiGrove.Gameplay.Runtime.Timing;
using MochiGrove.Gameplay.Runtime.WorldObjects;
using MochiGrove.World.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MochiGrove.Environment.Tests.EditMode
{
    public sealed class ReactiveMatterActivatorTests
    {
        private readonly List<Object> created = new();

        [TearDown]
        public void TearDown()
        {
            for (int i = created.Count - 1; i >= 0; i--)
            {
                if (created[i]) Object.DestroyImmediate(created[i]);
            }
            created.Clear();
        }

        private T Track<T>(T obj) where T : Object
        {
            created.Add(obj);
            return obj;
        }

        [Test]
        public void DormantMatterBindsOnFootprintSleepsWhenIdleAndReactivatesCleanly()
        {
            var island = Track(ScriptableObject.CreateInstance<IslandDefinition>());
            var catalog = Track(ScriptableObject.CreateInstance<WorldCellCatalog>());
            catalog.Configure(island, new List<WorldCellEntry>());

            var streamerGo = Track(new GameObject("ActivatorStreamer"));
            var streamer = streamerGo.AddComponent<WorldStreamer>();
            streamer.Configure(catalog, streamerGo.transform, null);

            var simProfile = Track(ScriptableObject.CreateInstance<EnvironmentalSimulationProfile>());
            var mat = Track(ScriptableObject.CreateInstance<EnvironmentalMaterialDefinition>());
            var mapping = Track(ScriptableObject.CreateInstance<TerrainMaterialBinding>());
            var mapSo = new SerializedObject(mapping);
            mapSo.FindProperty("air").objectReferenceValue = mat;
            var surfaces = mapSo.FindProperty("surfaces");
            surfaces.arraySize = 1;
            surfaces.GetArrayElementAtIndex(0).FindPropertyRelative("surfaceId").stringValue = "Meadow";
            surfaces.GetArrayElementAtIndex(0).FindPropertyRelative("material").objectReferenceValue = mat;
            mapSo.ApplyModifiedPropertiesWithoutUndo();

            var hostGo = Track(new GameObject("ActivatorHost"));
            var host = hostGo.AddComponent<EnvironmentWorldHost>();
            var hostSo = new SerializedObject(host);
            hostSo.FindProperty("simulationProfile").objectReferenceValue = simProfile;
            hostSo.FindProperty("terrainMapping").objectReferenceValue = mapping;
            hostSo.ApplyModifiedPropertiesWithoutUndo();

            var clock = new SimulationClock();
            host.Initialize(streamer, clock, true);
            Assert.That(host.Ready, Is.True, host.LastError);

            var profile = Track(ScriptableObject.CreateInstance<ReactiveMaterialProfile>());
            profile.ConfigureRuntimeDefaults(mat, burn: true, ignitionC: 80, burnDuration: 8f, consumed: false,
                burnHeat: null, freeze: true, freezeC: -2, thawC: 2, melt: false, meltC: 0, stateVisuals: null);

            var treeGo = Track(new GameObject("LazyTree"));
            treeGo.transform.position = new Vector3(12f, 0f, 12f);
            var col = treeGo.AddComponent<BoxCollider>();
            col.size = new Vector3(1f, 3f, 1f);
            col.center = new Vector3(0f, 1.5f, 0f);
            var matter = treeGo.AddComponent<ReactiveMatter>();
            matter.Configure(profile, col, treeGo.transform, treeGo.transform, permanent: false);
            Physics.SyncTransforms();

            Assert.That(host.MatterActivator.ActiveCount, Is.EqualTo(0));
            Assert.That(matter.IsBound, Is.False);

            host.ActivateMatter(new Bounds(new Vector3(12f, 1f, 12f), new Vector3(3f, 3f, 3f)));
            Assert.That(host.MatterActivator.ActiveCount, Is.EqualTo(1));
            Assert.That(matter.IsBound, Is.True);
            Assert.That(matter.RuntimeBody, Is.Not.Null);
            Assert.That(matter.RuntimeBody.enabled, Is.True);

            // Step thermal world >= 8 seconds at ambient without excitation -> dormancy sleep.
            for (int step = 0; step < 90; step++)
            {
                clock.Accumulate(6 * SimulationClock.StepSeconds);
                while (clock.TryStep()) { }
                host.Step(clock.Tick);
            }

            Assert.That(host.MatterActivator.ActiveCount, Is.EqualTo(0));
            Assert.That(matter.IsBound, Is.False);
            Assert.That(matter.RuntimeBody.enabled, Is.False);

            // Immediate reactivation must reuse the pooled components without deferred Destroy races.
            host.ActivateMatter(new Bounds(new Vector3(12f, 1f, 12f), new Vector3(3f, 3f, 3f)));
            Assert.That(host.MatterActivator.ActiveCount, Is.EqualTo(1));
            Assert.That(matter.IsBound, Is.True);
            Assert.That(matter.RuntimeBody.enabled, Is.True);
        }

        [Test]
        public void RestoringBurnedAndToppledSaveOnReactiveMatterDoesNotThrowAndCapturesOnce()
        {
            var island = Track(ScriptableObject.CreateInstance<IslandDefinition>());
            var catalog = Track(ScriptableObject.CreateInstance<WorldCellCatalog>());
            catalog.Configure(island, new List<WorldCellEntry>());

            var streamerGo = Track(new GameObject("RestoreStreamer"));
            var streamer = streamerGo.AddComponent<WorldStreamer>();
            streamer.Configure(catalog, streamerGo.transform, null);

            var simProfile = Track(ScriptableObject.CreateInstance<EnvironmentalSimulationProfile>());
            var mat = Track(ScriptableObject.CreateInstance<EnvironmentalMaterialDefinition>());
            var mapping = Track(ScriptableObject.CreateInstance<TerrainMaterialBinding>());
            var mapSo = new SerializedObject(mapping);
            mapSo.FindProperty("air").objectReferenceValue = mat;
            var surfaces = mapSo.FindProperty("surfaces");
            surfaces.arraySize = 1;
            surfaces.GetArrayElementAtIndex(0).FindPropertyRelative("surfaceId").stringValue = "Meadow";
            surfaces.GetArrayElementAtIndex(0).FindPropertyRelative("material").objectReferenceValue = mat;
            mapSo.ApplyModifiedPropertiesWithoutUndo();

            var hostGo = Track(new GameObject("RestoreHost"));
            var host = hostGo.AddComponent<EnvironmentWorldHost>();
            var hostSo = new SerializedObject(host);
            hostSo.FindProperty("simulationProfile").objectReferenceValue = simProfile;
            hostSo.FindProperty("terrainMapping").objectReferenceValue = mapping;
            hostSo.ApplyModifiedPropertiesWithoutUndo();

            var clock = new SimulationClock();
            host.Initialize(streamer, clock, true);
            Assert.That(host.Ready, Is.True, host.LastError);

            var profile = Track(ScriptableObject.CreateInstance<ReactiveMaterialProfile>());
            profile.ConfigureRuntimeDefaults(mat, burn: true, ignitionC: 78, burnDuration: 18f, consumed: false,
                burnHeat: null, freeze: true, freezeC: -1, thawC: 2, melt: false, meltC: 0, stateVisuals: null);

            var cellRoot = Track(new GameObject("Cell_0_0"));
            var treeGo = Track(new GameObject("Sapling"));
            treeGo.transform.SetParent(cellRoot.transform, false);
            treeGo.transform.position = new Vector3(10f, 0f, 10f);
            var col = treeGo.AddComponent<CapsuleCollider>();
            col.radius = 0.5f;
            col.height = 3f;
            var topple = treeGo.AddComponent<ToppleableObject>();
            var identity = treeGo.AddComponent<WorldObjectIdentity>();
            Guid objectId = Guid.NewGuid();
            string objectIdN = objectId.ToString("N");
            var idSo = new SerializedObject(identity);
            idSo.FindProperty("instanceGuid").stringValue = objectIdN;
            idSo.ApplyModifiedPropertiesWithoutUndo();

            var matter = treeGo.AddComponent<ReactiveMatter>();
            matter.Configure(profile, col, treeGo.transform, treeGo.transform, permanent: false);

            var reactiveGo = Track(new GameObject("ReactiveWorld"));
            var reactive = reactiveGo.AddComponent<ReactiveWorldObjects>();
            var reactiveSo = new SerializedObject(reactive);
            var cellsProp = reactiveSo.FindProperty("cells");
            cellsProp.arraySize = 1;
            cellsProp.GetArrayElementAtIndex(0).FindPropertyRelative("coordinate").vector2IntValue = Vector2Int.zero;
            cellsProp.GetArrayElementAtIndex(0).FindPropertyRelative("contents").objectReferenceValue = cellRoot.transform;
            reactiveSo.ApplyModifiedPropertiesWithoutUndo();

            var saved = new WorldObjectChange
            {
                id = objectIdN,
                spent = true,
                toppled = true,
                burnSecondsRemaining = 0,
                fallRotation = Quaternion.Euler(78f, 0f, 0f)
            };

            Assert.DoesNotThrow(() => reactive.Bind(streamer, host, new[] { saved }));
            Assert.That(topple.HasToppled, Is.True);

            cellRoot.SetActive(true);
            var restoreMethod = typeof(ReactiveWorldObjects).GetMethod("RestoreLandscapeChanges",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(restoreMethod, Is.Not.Null);
            restoreMethod.Invoke(reactive, new object[] { Vector2Int.zero, cellRoot.transform });

            Assert.That(matter.IsBound, Is.True);
            Assert.That(matter.CurrentState, Is.EqualTo(MatterState.Charred));

            var captured = reactive.Capture();
            Assert.That(captured.Length, Is.EqualTo(1));
            Assert.That(captured[0].id, Is.EqualTo(objectIdN));
            Assert.That(captured[0].toppled, Is.True);
            Assert.That(captured[0].spent, Is.True);
            Assert.That(captured[0].burnSecondsRemaining, Is.EqualTo(0));
        }
    }
}
