using System;
using UnityEngine;

namespace MochiGrove.Environment.Runtime
{
    public readonly struct SweptInfluenceInterval
    {
        public Vector3 From { get; }
        public Vector3 To { get; }
        public double Seconds { get; }
        public SweptInfluenceInterval(Vector3 from, Vector3 to, double seconds)
        {
            if (!ThermalVolume.Finite(from) || !ThermalVolume.Finite(to) || !ThermalMaterial.Positive(seconds) || seconds > 1)
                throw new ArgumentException("A swept influence needs finite geometry and a positive time interval <=1s.");
            From = from; To = to; Seconds = seconds;
        }
    }
}
