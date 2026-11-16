using System;
using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Trajectory
{
    public sealed class TrajectorySnapshot
    {
        private readonly Vector3[] points;
        public int Count => points.Length;
        public Vector3 this[int index] => points[index];
        public float Length { get; }

        internal TrajectorySnapshot(Vector3[] source, int count, float length)
        {
            if (count < 2 || count > source.Length) throw new ArgumentOutOfRangeException(nameof(count));
            points = new Vector3[count];
            Array.Copy(source, points, count);
            Length = length;
        }
    }
}
