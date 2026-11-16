using MochiGrove.Gameplay.Runtime.Trajectory;
using NUnit.Framework;
using UnityEngine;

namespace MochiGrove.Gameplay.Tests.EditMode
{
    public sealed class TrajectoryTests
    {
        private static TrajectorySettings Settings(float radius = 0.75f, float length = 40, int count = 256) =>
            new TrajectorySettings(25, length, 0.2f, radius, 256, count, 4, 24, 8);
        private static CameraSnapshot Camera(float aspect = 16f / 9) => new CameraSnapshot(Vector3.zero, Quaternion.identity, 60, aspect);

        [Test]
        public void StraightStrokePreservesAnchorsAndCommittedSnapshotDoesNotChange()
        {
            var points = new[] { new Vector2(0.4f, 0.5f), new Vector2(0.6f, 0.5f) };
            var processor = new TrajectoryProcessor();
            Vector3 origin = new Vector3(0, 0, 2), end = new Vector3(0, 0, 20);
            Assert.That(processor.Build(points, Camera(), origin, end, Settings()), Is.EqualTo(TrajectoryError.None));
            var committed = processor.Freeze();
            Assert.That(committed[0], Is.EqualTo(origin));
            Assert.That(committed[committed.Count - 1], Is.EqualTo(end));
            Assert.That(committed.Length, Is.EqualTo(18).Within(0.001));
            processor.Build(points, Camera(), origin, new Vector3(2, 0, 18), Settings());
            Assert.That(committed[committed.Count - 1], Is.EqualTo(end));
        }

        [Test]
        public void NaNAndTooShortStrokesAreRejectedWithoutACommittablePath()
        {
            var processor = new TrajectoryProcessor();
            var origin = new Vector3(0, 0, 2); var end = new Vector3(0, 0, 20);
            Assert.That(processor.Build(new[] { Vector2.one * 0.5f, new Vector2(float.NaN, 0.6f) },
                Camera(), origin, end, Settings()), Is.EqualTo(TrajectoryError.InvalidInput));
            Assert.That(processor.Build(new[] { Vector2.one * 0.5f, Vector2.one * 0.501f },
                Camera(), origin, end, Settings()), Is.EqualTo(TrajectoryError.StrokeTooShort));
            Assert.That(processor.Count, Is.Zero);
            Assert.Throws<System.InvalidOperationException>(() => processor.Freeze());
        }

        [Test]
        public void WorldLengthAndPointLimitsNeverSilentlyTruncateTheShot()
        {
            var processor = new TrajectoryProcessor();
            var points = new[] { Vector2.one * 0.4f, Vector2.one * 0.6f };
            var origin = new Vector3(0, 0, 2); var end = new Vector3(0, 0, 20);
            Assert.That(processor.Build(points, Camera(), origin, end, Settings(length: 3)), Is.EqualTo(TrajectoryError.PathTooLong));
            Assert.That(processor.Build(points, Camera(), origin, end, Settings(count: 2)), Is.EqualTo(TrajectoryError.WorldPointLimit));
            Assert.That(processor.Count, Is.Zero);
        }

        [Test]
        public void CurvaturePolicyRejectsABendInsteadOfReplacingItWithAStraightShot()
        {
            var processor = new TrajectoryProcessor();
            var points = new[] { new Vector2(0.4f, 0.5f), new Vector2(0.5f, 0.7f), new Vector2(0.6f, 0.5f) };
            Assert.That(processor.Build(points, Camera(), new Vector3(0, 0, 2), new Vector3(0, 0, 20),
                Settings(radius: 10000)), Is.EqualTo(TrajectoryError.ExcessiveCurvature));
            Assert.That(processor.Count, Is.Zero);
        }

        [Test]
        public void SpatialSamplingDoesNotDependOnRenderFramePartition()
        {
            var first = new StrokeSampler(); var second = new StrokeSampler();
            var start = new Vector2(0.5f, 0.5f); var end = new Vector2(0.731f, 0.591f);
            first.Begin(start, 16f / 9, Settings()); second.Begin(start, 16f / 9, Settings());
            for (int i = 1; i <= 30; ++i) first.Append(Vector2.LerpUnclamped(start, end, i / 30f));
            for (int i = 1; i <= 144; ++i) second.Append(Vector2.LerpUnclamped(start, end, i / 144f));
            Assert.That(first.Exceeded || second.Exceeded, Is.False);
            Assert.That(first.Count, Is.EqualTo(second.Count));
            for (int i = 0; i < first.Count; ++i) Assert.That(Vector2.Distance(first[i], second[i]), Is.LessThan(0.00001f));
        }

        [Test]
        public void StrokeOverflowRemainsInvalidEvenIfPointerReturnsToTheLastStoredPoint()
        {
            var sampler = new StrokeSampler();
            var settings = new TrajectorySettings(25, 40, 0.2f, 0.75f, 4, 256, 4, 24, 8);
            sampler.Begin(Vector2.one * 0.5f, 1, settings);
            sampler.Append(Vector2.one * 0.9f);
            Assert.That(sampler.Exceeded, Is.True);
            Assert.That(new TrajectoryProcessor().Build(sampler, Camera(), new Vector3(0, 0, 2),
                new Vector3(0, 0, 20), settings), Is.EqualTo(TrajectoryError.RawPointLimit));
        }

        [Test]
        public void EqualHeightNormalizedGesturesProjectEquallyAtDifferentAspectRatios()
        {
            var processor = new TrajectoryProcessor();
            var origin = new Vector3(0, 0, 2); var end = new Vector3(0, 0, 20);
            var reference = Project(processor, 16f / 9, origin, end);
            var other = Project(processor, 4f / 3, origin, end);
            Assert.That(reference.Count, Is.EqualTo(other.Count));
            for (int i = 0; i < reference.Count; ++i) Assert.That(Vector3.Distance(reference[i], other[i]), Is.LessThan(0.0001f));
        }

        private static TrajectorySnapshot Project(TrajectoryProcessor processor, float aspect, Vector3 origin, Vector3 end)
        {
            var points = new[] { new Vector2(0.5f, 0.5f), new Vector2(0.5f + 0.04f / aspect, 0.56f),
                new Vector2(0.5f + 0.06f / aspect, 0.54f), new Vector2(0.5f + 0.1f / aspect, 0.5f) };
            Assert.That(processor.Build(points, Camera(aspect), origin, end, Settings(radius: 0.01f)), Is.EqualTo(TrajectoryError.None));
            return processor.Freeze();
        }
    }
}
