using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Trajectory
{
    public sealed class TrajectorySnapshot : IReadOnlyList<Vector3>
    {
        private readonly Vector3[] points;
        public int Count => points.Length;
        public Vector3 this[int index] => points[index];
        public float Length { get; }
        public IEnumerator<Vector3> GetEnumerator() => ((IReadOnlyList<Vector3>)points).GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => points.GetEnumerator();

        internal TrajectorySnapshot(Vector3[] source, int count, float length)
        {
            if (count < 2 || count > source.Length) throw new ArgumentOutOfRangeException(nameof(count));
            points = new Vector3[count];
            Array.Copy(source, points, count);
            Length = length;
        }
    }
}
