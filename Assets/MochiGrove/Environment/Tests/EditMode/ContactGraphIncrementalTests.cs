using System;
using System.Collections.Generic;
using MochiGrove.Environment.Integration;
using MochiGrove.Environment.Runtime;
using MochiGrove.Gameplay.Runtime.Timing;
using MochiGrove.World.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MochiGrove.Environment.Tests.EditMode
{
    public sealed class ContactGraphIncrementalTests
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

        private EnvironmentWorldHost CreateHost(out SimulationClock clock, out EnvironmentalMaterialDefinition mat)
        {
            var island = Track(ScriptableObject.CreateInstance<IslandDefinition>());
            var catalog = Track(ScriptableObject.CreateInstance<WorldCellCatalog>());
            catalog.Configure(island, new List<WorldCellEntry>());

            var streamerGo = Track(new GameObject("TestStreamer"));
            var streamer = streamerGo.AddComponent<WorldStreamer>();
            streamer.Configure(catalog, streamerGo.transform, null);

            var simProfile = Track(ScriptableObject.CreateInstance<EnvironmentalSimulationProfile>());
            mat = Track(ScriptableObject.CreateInstance<EnvironmentalMaterialDefinition>());
            var matSo = new SerializedObject(mat);
            matSo.FindProperty("volumetricHeatCapacity").doubleValue = 500;
            matSo.FindProperty("conductivity").doubleValue = 25;
            matSo.ApplyModifiedPropertiesWithoutUndo();

            var mapping = Track(ScriptableObject.CreateInstance<TerrainMaterialBinding>());
            var mapSo = new SerializedObject(mapping);
            mapSo.FindProperty("air").objectReferenceValue = mat;
            var surfaces = mapSo.FindProperty("surfaces");
            surfaces.arraySize = 1;
            surfaces.GetArrayElementAtIndex(0).FindPropertyRelative("surfaceId").stringValue = "Meadow";
            surfaces.GetArrayElementAtIndex(0).FindPropertyRelative("material").objectReferenceValue = mat;
            mapSo.ApplyModifiedPropertiesWithoutUndo();

            var hostGo = Track(new GameObject("TestEnvironmentHost"));
            var host = hostGo.AddComponent<EnvironmentWorldHost>();
            var hostSo = new SerializedObject(host);
            hostSo.FindProperty("simulationProfile").objectReferenceValue = simProfile;
            hostSo.FindProperty("terrainMapping").objectReferenceValue = mapping;
            hostSo.ApplyModifiedPropertiesWithoutUndo();

            clock = new SimulationClock();
            host.Initialize(streamer, clock, true);
            Assert.That(host.Ready, Is.True, host.LastError);
            return host;
        }

        private EnvironmentBody AddBody(GameObject parent, string name, Guid id, EnvironmentalMaterialDefinition mat,
            Vector3 position, double celsius)
        {
            var go = Track(new GameObject(name));
            go.transform.SetParent(parent.transform, false);
            go.transform.position = position;
            var box = go.AddComponent<BoxCollider>();
            box.size = Vector3.one;
            var body = go.AddComponent<EnvironmentBody>();
            body.ConfigureLazy(id, mat, box, celsius, 0);
            return body;
        }

        private static void Advance(SimulationClock clock, int ticks)
        {
            clock.Accumulate(ticks * SimulationClock.StepSeconds);
            while (clock.TryStep()) { }
        }

        [Test]
        public void MovingBodyUpdatesContactsIncrementallyWithoutDisturbingStationaryPairs()
        {
            var host = CreateHost(out var clock, out var mat);
            var root = Track(new GameObject("Bodies"));

            // Register higher GUID before lower GUID as well as stationary pair to exercise canonical ordering.
            var statA = AddBody(root, "StatA", new Guid("00000000-0000-0000-0000-000000000002"), mat, new Vector3(0f, 0.5f, 0f), 80);
            var statB = AddBody(root, "StatB", new Guid("00000000-0000-0000-0000-000000000001"), mat, new Vector3(0.9f, 0.5f, 0f), 20);
            var targetA = AddBody(root, "TargetA", new Guid("00000000-0000-0000-0000-000000000003"), mat, new Vector3(20f, 0.5f, 0f), 20);
            var targetB = AddBody(root, "TargetB", new Guid("00000000-0000-0000-0000-000000000004"), mat, new Vector3(40f, 0.5f, 0f), 20);
            var mover = AddBody(root, "WarmthBody", new Guid("00000000-0000-0000-0000-000000000005"), mat, new Vector3(20.9f, 0.5f, 0f), 120);

            Physics.SyncTransforms();
            foreach (float x in new[] { 0f, 20f, 40f })
                host.Simulation.AttachRegion(host.Grid.Region(host.Grid.X(x), host.Grid.Z(0f)));
            host.BindHierarchy(root.transform, new Guid("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"));

            // Step 1: initial full solve wires StatA<->StatB and Mover<->TargetA.
            Advance(clock, 6);
            host.Step(clock.Tick);

            Assert.That(host.TryReadBody(statB, out var snapStatB1), Is.True);
            Assert.That(host.TryReadBody(targetA, out var snapTargetA1), Is.True);
            Assert.That(host.TryReadBody(targetB, out var snapTargetB1), Is.True);
            Assert.That(snapStatB1.TemperatureCelsius, Is.GreaterThan(20.0));
            Assert.That(snapTargetA1.TemperatureCelsius, Is.GreaterThan(20.0));
            Assert.That(snapTargetB1.TemperatureCelsius, Is.EqualTo(20.0).Within(1e-6));

            // Sub-deadzone micro-jitter must not mark body dirty or change GeometryRevision.
            long revBeforeJitter = host.Bodies.GeometryRevision;
            mover.transform.position += new Vector3(0.005f, 0f, 0f);
            Physics.SyncTransforms();
            Advance(clock, 6);
            host.Step(clock.Tick);
            Assert.That(host.Bodies.GeometryRevision, Is.EqualTo(revBeforeJitter));

            // Move warmthBody into another 16m spatial bucket touching TargetB.
            double targetATempAtUnlink = host.TryReadBody(targetA, out var midA) ? midA.TemperatureCelsius : 0;
            double statBTempBefore = host.TryReadBody(statB, out var midB) ? midB.TemperatureCelsius : 0;
            mover.transform.position = new Vector3(40.9f, 0.5f, 0f);
            Physics.SyncTransforms();

            Advance(clock, 12);
            host.Step(clock.Tick);

            Assert.That(host.TryReadBody(statB, out var snapStatB2), Is.True);
            Assert.That(host.TryReadBody(targetA, out var snapTargetA2), Is.True);
            Assert.That(host.TryReadBody(targetB, out var snapTargetB2), Is.True);
            Assert.That(snapStatB2.TemperatureCelsius, Is.GreaterThan(statBTempBefore), "Stationary contact pair must keep conducting.");
            Assert.That(snapTargetA2.TemperatureCelsius, Is.EqualTo(targetATempAtUnlink).Within(1e-6), "Old moved contact must be severed.");
            Assert.That(snapTargetB2.TemperatureCelsius, Is.GreaterThan(20.0), "New moved contact must conduct.");
        }
    }
}
