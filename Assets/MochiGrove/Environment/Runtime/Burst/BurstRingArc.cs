using UnityEngine;

namespace MochiGrove.Environment.Runtime.Burst
{
    public readonly struct BurstRingArc
    {
        public readonly int Index, Count;
        public readonly Vector3 Start, End, Centre, Up, StartRadial, EndRadial;
        public readonly float Radius, Thickness, Height;

        public BurstRingArc(int index, int count, Vector3 start, Vector3 end, Vector3 centre, Vector3 up,
            Vector3 startRadial, Vector3 endRadial, float radius, float thickness, float height)
        {
            Index = index;
            Count = count;
            Start = start;
            End = end;
            Centre = centre;
            Up = up;
            StartRadial = startRadial;
            EndRadial = endRadial;
            Radius = radius;
            Thickness = thickness;
            Height = height;
        }
    }
}
