using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MochiGrove.PlayerMap.Runtime
{
    /// <summary>Geometry copied from the edition as disclosed, in the area's region-local metres.</summary>
    public sealed class KnownRouteSegment
    {
        public IReadOnlyList<Vector3> Points { get; }

        public KnownRouteSegment(IEnumerable<Vector3> points)
        {
            var snapshot = points.ToArray();
            if (snapshot.Length < 2 || Array.Exists(snapshot,
                point => !float.IsFinite(point.x) || !float.IsFinite(point.y) || !float.IsFinite(point.z)))
                throw new ArgumentException("A disclosed route segment needs at least two finite points.", nameof(points));
            Points = Array.AsReadOnly(snapshot);
        }
    }
}
