using UnityEngine;

namespace MochiGrove.TitanMission.Editor
{
    internal readonly struct ForestPilotVertex
    {
        internal readonly Vector3 Point, Normal;
        internal readonly float Alpha;

        internal ForestPilotVertex(Vector3 point, Vector3 normal, float alpha)
        { Point = point; Normal = normal; Alpha = alpha; }

        internal static ForestPilotVertex Lerp(ForestPilotVertex a, ForestPilotVertex b, float t) =>
            new ForestPilotVertex(Vector3.Lerp(a.Point, b.Point, t), Vector3.Lerp(a.Normal, b.Normal, t).normalized,
                Mathf.Lerp(a.Alpha, b.Alpha, t));
    }
}
