using MochiGrove.Environment.Integration;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MochiGrove.Environment.Tests.EditMode
{
    public sealed class EnvironmentBodyGeometryTests
    {
        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void RigidRotationPreservesCapturedDimensionsAndThermalVolume(int kind)
        {
            var parent = new GameObject("GeometryTestParent"); parent.transform.localScale = Vector3.one * 2.5f;
            var root = new GameObject("GeometryRotationProbe"); root.transform.SetParent(parent.transform, false);
            try
            {
                var body = AddBody(root, kind); var baseline = body.CaptureVolume();
                for (int i = 0; i < 720; ++i)
                {
                    root.transform.rotation = Quaternion.Euler(0, i * 0.5f, 0); var captured = body.CaptureVolume();
                    Assert.That(captured.Radius, Is.EqualTo(baseline.Radius), "Rigid yaw must not look like a radius edit at angle=" + i * 0.5f);
                    Assert.That(captured.HalfSegment, Is.EqualTo(baseline.HalfSegment));
                    Assert.That(captured.HalfSize, Is.EqualTo(baseline.HalfSize));
                    Assert.That(captured.CubicMetres, Is.EqualTo(baseline.CubicMetres));
                }
            }
            finally { Object.DestroyImmediate(parent); }
        }
        [Test]
        public void AuthoredColliderAndLocalScaleEditsRemainVisibleForMigrationValidation()
        {
            var root = new GameObject("GeometryEditProbe");
            try
            {
                var body = AddBody(root, 0); var baseline = body.CaptureVolume();
                root.GetComponent<CharacterController>().radius += 0.01f; var edited = body.CaptureVolume();
                Assert.That(edited.Radius, Is.Not.EqualTo(baseline.Radius));
                root.transform.localScale *= 1.0002f; var scaled = body.CaptureVolume();
                Assert.That(scaled.CubicMetres, Is.Not.EqualTo(edited.CubicMetres));
            }
            finally { Object.DestroyImmediate(root); }
        }
        [Test]
        public void NonUniformAncestorDistortionIsNotSilentlyCanonicalized()
        {
            var parent = new GameObject("NonUniformGeometryParent"); parent.transform.localScale = new Vector3(2, 1, 1);
            var root = new GameObject("DistortedSphere"); root.transform.SetParent(parent.transform, false);
            try
            {
                var body = AddBody(root, 2); var baseline = body.CaptureVolume();
                root.transform.localRotation = Quaternion.Euler(0, 45, 0);
                Assert.That(body.CaptureVolume().Radius, Is.Not.EqualTo(baseline.Radius));
            }
            finally { Object.DestroyImmediate(parent); }
        }
        private static EnvironmentBody AddBody(GameObject root, int kind)
        {
            Collider collider;
            if (kind == 0) { var c = root.AddComponent<CharacterController>(); c.radius = 0.35f; c.height = 1.85f; collider = c; }
            else if (kind == 1) { var c = root.AddComponent<CapsuleCollider>(); c.radius = 0.35f; c.height = 1.85f; collider = c; }
            else if (kind == 2) collider = root.AddComponent<SphereCollider>();
            else collider = root.AddComponent<BoxCollider>();
            var body = root.AddComponent<EnvironmentBody>(); var fields = new SerializedObject(body);
            fields.FindProperty("geometry").objectReferenceValue = collider; fields.ApplyModifiedPropertiesWithoutUndo(); return body;
        }
    }
}
