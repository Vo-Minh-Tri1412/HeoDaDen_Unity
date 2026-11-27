using System;
using MochiGrove.Environment.Integration;
using MochiGrove.Environment.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MochiGrove.Environment.Tests.EditMode
{
    public sealed class EnvironmentalDataAuthoringTests
    {
        [Test]
        public void PhysicalOverridesUseHalfOpenWorldCoordinatesAndRejectOverlap()
        {
            var definition = ScriptableObject.CreateInstance<EnvironmentalMaterialDefinition>();
            var mapping = ScriptableObject.CreateInstance<TerrainMaterialBinding>();
            try
            {
                var material = new SerializedObject(definition); material.FindProperty("materialId").stringValue = "override-fixture"; material.ApplyModifiedPropertiesWithoutUndo();
                var authored = new SerializedObject(mapping); var entries = authored.FindProperty("localOverrides"); entries.arraySize = 2;
                for (int i = 0; i < 2; ++i)
                {
                    entries.GetArrayElementAtIndex(i).FindPropertyRelative("worldXZ").rectValue = new Rect(i * 4 - 2, -2, 4, 4);
                    entries.GetArrayElementAtIndex(i).FindPropertyRelative("material").objectReferenceValue = definition;
                }
                authored.ApplyModifiedPropertiesWithoutUndo(); var snapshot = mapping.OverrideSnapshot();
                Assert.That(snapshot[0].Contains(new Vector3(1.99f, 999, 0)), Is.True);
                Assert.That(snapshot[0].Contains(new Vector3(2, 0, 0)), Is.False);
                Assert.That(snapshot[1].Contains(new Vector3(2, -999, 0)), Is.True);
                Assert.That(snapshot[0].Material.EnergyDensity(10), Is.EqualTo(new ThermalMixture(definition.Snapshot()).EnergyDensity(10)));
                entries.GetArrayElementAtIndex(1).FindPropertyRelative("worldXZ").rectValue = new Rect(1, -2, 4, 4);
                authored.ApplyModifiedPropertiesWithoutUndo(); Assert.Throws<InvalidOperationException>(() => mapping.OverrideSnapshot());
            }
            finally { UnityEngine.Object.DestroyImmediate(mapping); UnityEngine.Object.DestroyImmediate(definition); }
        }
    }
}
